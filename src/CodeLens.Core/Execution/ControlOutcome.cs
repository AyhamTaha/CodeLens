namespace CodeLens.Core.Execution;

public enum ControlKind
{
    If,
    While,
    For,

    /// <summary>The header of a for-each loop, which takes the next element or ends the loop.</summary>
    ForEach,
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
/// <param name="ConditionValue">
/// Null when nothing was tested: break, continue and a for without a condition. For a for-each loop,
/// whether there was an element left.
/// </param>
public sealed record ControlOutcome(ControlKind Kind, bool? ConditionValue)
{
    /// <summary>The label a switch continued at or ran into, or null if no case matched.</summary>
    public string? Label { get; init; }

    /// <summary>The value a switch compared with its cases.</summary>
    public Value? Selector { get; init; }

    /// <summary>Where a for-each loop was in its array.</summary>
    public ForEachRound? Round { get; init; }
}

/// <param name="Array">The variable written in the header, or null if the array came from elsewhere.</param>
/// <param name="Object">The number of the array being gone through.</param>
/// <param name="Index">The element taken, or the length when none was left.</param>
public sealed record ForEachRound(string? Array, int Object, int Index, int Length);
