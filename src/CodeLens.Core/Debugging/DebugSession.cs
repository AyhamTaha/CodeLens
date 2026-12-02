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
