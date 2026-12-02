namespace CodeLens.Web.Models;

public enum RunStatus
{
    NotStarted,
    Ready,
    Running,
    Paused,
    WaitingForInput,
    Completed,
    RuntimeError,
    HasErrors
}
