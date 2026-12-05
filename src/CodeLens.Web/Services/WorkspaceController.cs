using System.Collections.Immutable;
using CodeLens.Core.Checking;
using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Web.Library;
using CodeLens.Web.Models;

namespace CodeLens.Web.Services;

/// <summary>
/// What the toolbar and editor can do. It owns the source text and the current
/// <see cref="DebugSession"/>; it knows nothing about HTML.
/// </summary>
public sealed class WorkspaceController(ExecutionLimits limits)
{
    private const string SampleProgram = """
        // Press "Next step" to run one line at a time.
        public class Main {
            public static void main(String[] args) {
                int[] scores = { 7, 4, 9 };
                int total = 0;
                for (int i = 0; i < scores.length; i++) {
                    total += scores[i];
                }
                if (total > 10) {
                    System.out.println("Total: " + total);
                } else {
                    System.out.println("Small total");
                }
            }
        }
        """;

    private DebugSession? _session;
    private string _suppliedSource = SampleProgram;
    private IReadOnlyList<Diagnostic> _errors = [];

    // Non-null while Run is active. Cancelling it ends that run and no other.
    private CancellationTokenSource? _run;

    // Set while a run stands at a request for input, so that answering it carries on running.
    private Func<CancellationToken, Task>? _resume;

    /// <summary>Raised after anything shown on screen may have changed.</summary>
    public event Action? Changed;

    public string Source { get; private set; } = SampleProgram;

    /// <summary>The example or exercise being worked on, or null.</summary>
    public LibraryEntry? Lesson { get; private set; }

    /// <summary>The code and lesson, as they are saved in the browser.</summary>
    public SavedWork Work => new(Source, Lesson?.Id);

    /// <summary>The last check of the exercise's answer, until the code or the lesson changes.</summary>
    public CheckReport? Report { get; private set; }

    /// <summary>The ids of the exercises and challenges whose check has passed at least once.</summary>
    public ImmutableHashSet<string> Solved { get; private set; } = [];

    /// <summary>True when the editor holds something the application did not put there.</summary>
    public bool HasOwnCode => Source != _suppliedSource;

    public WorkspaceView View =>
        WorkspaceViewBuilder.Build(_session?.Current, _errors, IsRunning, _session?.Calculations);

    private bool IsRunning => _run is not null;

    public bool CanPause => IsRunning;

    public bool CanStepForward => !IsRunning && _errors.Count == 0 && (_session?.CanStepForward ?? true);

    public bool CanRun => CanStepForward;

    public bool CanStepBack => !IsRunning && _session is { CanStepBack: true };

    // Also true after stepping back to the start: Reset forgets the recorded answers to input.
    public bool CanReset => _session is { HistoryLength: > 1 };

    public bool CanSubmitInput => _session is { CanSubmitInput: true };

    /// <summary>Answers the program's request. If a run stopped to ask, it continues.</summary>
    public Task SubmitInputAsync(string text)
    {
        if (!CanSubmitInput)
        {
            return Task.CompletedTask;
        }

        _session!.SubmitInput(text);

        if (!CanSubmitInput && _resume is { } wait && CanRun)
        {
            return RunAsync(wait);
        }

        Changed?.Invoke();
        return Task.CompletedTask;
    }

    /// <summary>New source text. Any run of the old text is discarded.</summary>
    public void Edit(string source)
    {
        if (source == Source)
        {
            return;
        }

        Replace(source);
        Changed?.Invoke();
    }

    /// <summary>Puts an example or exercise into the editor, replacing what was there.</summary>
    public void Load(LibraryEntry entry)
    {
        Lesson = entry;
        _suppliedSource = entry.Source;
        Replace(entry.Source);
        Changed?.Invoke();
    }

    /// <summary>
    /// Brings back saved work when the page opens. It never replaces anything the student has done
    /// since, and an empty editor is not worth bringing back.
    /// </summary>
    public void Restore(SavedWork saved)
    {
        if (Lesson is not null || Source != SampleProgram || string.IsNullOrWhiteSpace(saved.Source))
        {
            return;
        }

        Lesson = CodeExamples.All.Cast<LibraryEntry>()
            .Concat(Tasks)
            .FirstOrDefault(entry => entry.Id == saved.LessonId);
        _suppliedSource = Lesson?.Source ?? SampleProgram;
        Replace(saved.Source);
        Changed?.Invoke();
    }

    /// <summary>
    /// Runs the code in the editor against every case of the exercise. The steps being shown are
    /// a separate run and are left as they are.
    /// </summary>
    public void CheckSolution()
    {
        if (Lesson is not Exercise exercise)
        {
            return;
        }

        Report = SolutionChecker.Check(Source, exercise.Cases, limits);
        if (Report.Passed)
        {
            Solved = Solved.Add(exercise.Id);
        }

        Changed?.Invoke();
    }

    /// <summary>Adds saved marks to the ones earned since the page opened. Unknown ids are dropped.</summary>
    public void RestoreSolved(IEnumerable<string> ids)
    {
        var restored = Solved.Union(ids.Intersect(Tasks.Select(task => task.Id)));
        if (restored.Count != Solved.Count)
        {
            Solved = restored;
            Changed?.Invoke();
        }
    }

    public void ClearSolved()
    {
        Solved = [];
        Changed?.Invoke();
    }

    /// <summary>Hides the lesson text. The code stays.</summary>
    public void CloseLesson()
    {
        Lesson = null;
        Report = null;
        Changed?.Invoke();
    }

    /// <summary>Everything that can be checked, and so solved.</summary>
    private static IEnumerable<Exercise> Tasks => Exercises.All.Concat(Challenges.All);

    private void Replace(string source)
    {
        StopRun();
        Source = source;
        _session = null;
        _errors = [];
        _resume = null;
        Report = null;
    }

    /// <summary>The first call checks and prepares the program; later calls execute one step.</summary>
    public void Next()
    {
        if (!CanStepForward)
        {
            return;
        }

        if (_session is null)
        {
            Prepare();
        }
        else
        {
            _session.StepForward();
        }

        Changed?.Invoke();
    }

    public void Previous()
    {
        if (!CanStepBack)
        {
            return;
        }

        _resume = null;
        _session!.StepBack();
        Changed?.Invoke();
    }

    public void Reset()
    {
        StopRun();
        _resume = null;
        _session?.Reset();
        Changed?.Invoke();
    }

    public void Pause()
    {
        _resume = null;
        StopRun();
        Changed?.Invoke();
    }

    /// <summary>Steps repeatedly, waiting before each step, until the program ends or the run is stopped.</summary>
    /// <param name="wait">The pause between steps. It should end early when its token is cancelled.</param>
    public async Task RunAsync(Func<CancellationToken, Task> wait)
    {
        if (!CanRun || (_session is null && !Prepare()))
        {
            Changed?.Invoke();
            return;
        }

        using var run = new CancellationTokenSource();
        var token = run.Token;
        _run = run;
        _resume = null;
        Changed?.Invoke();

        try
        {
            while (!token.IsCancellationRequested && _session is { CanStepForward: true })
            {
                await wait(token);

                // Pause, Reset or an edit may have happened while waiting.
                if (!token.IsCancellationRequested)
                {
                    _session!.StepForward();
                    Changed?.Invoke();
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Stopping a run cancels its wait.
        }
        finally
        {
            if (_run == run)
            {
                _run = null;
                _resume = CanSubmitInput ? wait : null;
                Changed?.Invoke();
            }
        }
    }

    private bool Prepare()
    {
        var result = Compiler.Compile(Source, limits);
        _errors = result.Diagnostics;
        _session = result.Program is null ? null : new DebugSession(result.Program, limits);
        return _session is not null;
    }

    private void StopRun()
    {
        var run = _run;
        _run = null;
        run?.Cancel();
    }
}
