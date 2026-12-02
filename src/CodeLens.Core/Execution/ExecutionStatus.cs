namespace CodeLens.Core.Execution;

public enum ExecutionStatus
{
    /// <summary>Nothing has run yet.</summary>
    Ready,

    /// <summary>Between two statements.</summary>
    Paused,

    Completed,

    /// <summary>Stopped by a runtime error.</summary>
    Faulted
}
