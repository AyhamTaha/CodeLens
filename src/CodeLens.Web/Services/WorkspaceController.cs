using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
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
        int[] scores = { 7, 4, 9 };
        int total = 0;
        for (int i = 0; i < scores.Length; i++) {
            total += scores[i];
        }
        if (total > 10) {
            print("Total: " + total);
        } else {
            print("Small total");
        }
        """;

    private DebugSession? _session;
    private IReadOnlyList<Diagnostic> _errors = [];

    // Non-null while Run is active. Cancelling it ends that run and no other.
    private CancellationTokenSource? _run;

    /// <summary>Raised after anything shown on screen may have changed.</summary>
    public event Action? Changed;

    public string Source { get; private set; } = SampleProgram;

    public WorkspaceView View => WorkspaceViewBuilder.Build(_session?.Current, _errors, IsRunning);

    private bool IsRunning => _run is not null;

    public bool CanPause => IsRunning;

    public bool CanStepForward => !IsRunning && _errors.Count == 0 && (_session?.CanStepForward ?? true);

    public bool CanRun => CanStepForward;

    public bool CanStepBack => !IsRunning && _session is { CanStepBack: true };

    public bool CanReset => _session is { CanStepBack: true };

    /// <summary>New source text. Any run of the old text is discarded.</summary>
    public void Edit(string source)
    {
        if (source == Source)
        {
            return;
        }

        StopRun();
        Source = source;
        _session = null;
        _errors = [];
        Changed?.Invoke();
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

        _session!.StepBack();
        Changed?.Invoke();
    }

    public void Reset()
    {
        StopRun();
        _session?.Reset();
        Changed?.Invoke();
    }

    public void Pause()
    {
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
