using CodeLens.Core.Compilation;
using CodeLens.Core.Execution;

namespace CodeLens.Core.Debugging;

/// <summary>
/// One run of a program with its history. Every state reached so far is kept; a cursor says
/// which one is shown. Going back moves the cursor, so an earlier moment is restored exactly.
/// The history cannot grow past <see cref="ExecutionLimits.MaxSteps"/> + 2 states.
/// </summary>
public sealed class DebugSession
{
    private readonly CompiledProgram _program;
    private readonly Interpreter _interpreter;
    private readonly List<ExecutionState> _history = [];
    private int _cursor;

    public DebugSession(CompiledProgram program, ExecutionLimits limits)
    {
        _program = program;
        _interpreter = new Interpreter(limits);
        Reset();
    }

    public ExecutionState Current => _history[_cursor];

    public bool CanStepBack => _cursor > 0;

    public bool CanStepForward =>
        _cursor < _history.Count - 1 ||
        Current.Status is ExecutionStatus.Ready or ExecutionStatus.Paused;

    public int HistoryLength => _history.Count;

    /// <summary>
    /// How the expressions of the step that led to <see cref="Current"/> were worked out. Nothing is
    /// stored for this: the step is repeated from the state before it, which gives the same result.
    /// </summary>
    public IReadOnlyList<Calculation> Calculations
    {
        get
        {
            var calculations = new List<Calculation>();
            if (_cursor > 0)
            {
                _interpreter.Step(_program, _history[_cursor - 1], calculations);
            }

            return calculations;
        }
    }

    /// <summary>True while the newest state is waiting for the user.</summary>
    public bool CanSubmitInput =>
        _cursor == _history.Count - 1 && Current.Status == ExecutionStatus.WaitingForInput;

    /// <summary>
    /// Answers the request. The waiting state is replaced rather than kept, so one reading line
    /// is one step in the history, and replaying it does not ask again.
    /// </summary>
    public void SubmitInput(string text)
    {
        if (CanSubmitInput)
        {
            _history[_cursor] = _interpreter.ProvideInput(_program, Current, text);
        }
    }

    public void StepForward()
    {
        if (!CanStepForward)
        {
            return;
        }

        // Replay a recorded state when there is one; only compute at the end of the history.
        if (_cursor == _history.Count - 1)
        {
            _history.Add(_interpreter.Step(_program, Current));
        }

        _cursor++;
    }

    public void StepBack()
    {
        if (CanStepBack)
        {
            _cursor--;
        }
    }

    public void Reset()
    {
        _history.Clear();
        _history.Add(_interpreter.Start(_program));
        _cursor = 0;
    }
}
