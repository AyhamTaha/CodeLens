namespace CodeLens.Core.Execution;

public enum ControlKind
{
    If,
    While,
    For,
    DoWhile,
    Break,
    Continue,
    Switch,

    /// <summary>A break that leaves a switch rather than a loop.</summary>
    SwitchBreak,

    /// <summary>Running on from one case into the next.</summary>
    FallThrough
}

/// <summary>What a control flow step decided, for explanations.</summary>
/// <param name="ConditionValue">Null when nothing was tested: break, continue and a for without a condition.</param>
public sealed record ControlOutcome(ControlKind Kind, bool? ConditionValue)
{
    /// <summary>The label a switch continued at or ran into, or null if no case matched.</summary>
    public string? Label { get; init; }

    /// <summary>The value a switch compared with its cases.</summary>
    public Value? Selector { get; init; }
}
