namespace CodeLens.Core.Execution;

public enum ControlKind
{
    If,
    While,
    For,
    DoWhile,
    Break,
    Continue
}

/// <summary>What a control flow step decided, for explanations.</summary>
/// <param name="ConditionValue">Null when nothing was tested: break, continue and a for without a condition.</param>
public sealed record ControlOutcome(ControlKind Kind, bool? ConditionValue);
