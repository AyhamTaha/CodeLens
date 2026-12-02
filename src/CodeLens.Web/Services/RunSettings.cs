using CodeLens.Web.Models;

namespace CodeLens.Web.Services;

/// <param name="StepDelay">Pause between two steps while Run is active at normal speed.</param>
public sealed record RunSettings(TimeSpan StepDelay)
{
    public static RunSettings Default { get; } = new(TimeSpan.FromMilliseconds(600));

    public TimeSpan DelayFor(RunSpeed speed) => speed switch
    {
        RunSpeed.Slow => StepDelay * 2,
        RunSpeed.Fast => StepDelay / 3,
        _ => StepDelay
    };
}
