namespace CodeLens.Web.Services;

/// <param name="StepDelay">Pause between two steps while Run is active.</param>
public sealed record RunSettings(TimeSpan StepDelay)
{
    public static RunSettings Default { get; } = new(TimeSpan.FromMilliseconds(600));
}
