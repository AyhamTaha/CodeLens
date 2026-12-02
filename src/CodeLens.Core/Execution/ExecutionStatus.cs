namespace CodeLens.Core.Execution;

public enum ExecutionStatus
{
    /// <summary>Nothing has run yet.</summary>
    Ready,

    /// <summary>Between two statements.</summary>
    Paused,

    /// <summary>In the middle of a reading line, until the user sends a value.</summary>
    WaitingForInput,

    Completed,

    /// <summary>Stopped by a runtime error.</summary>
    Faulted
}
