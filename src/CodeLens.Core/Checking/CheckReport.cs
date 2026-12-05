using System.Collections.Immutable;
using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Checking;

/// <summary>One run to try a program with.</summary>
/// <param name="Inputs">The lines typed, in order, each time the program asks.</param>
public sealed record TestCase(ImmutableArray<string> Inputs, string ExpectedOutput);

public enum CaseOutcome
{
    Passed,
    WrongOutput,

    /// <summary>A runtime error, or one of the limits.</summary>
    Stopped,

    /// <summary>The program asked for input after the last line of the case.</summary>
    NeededMoreInput
}

/// <param name="Output">What the program printed, also when it did not finish.</param>
/// <param name="Error">Set when the run was stopped.</param>
public sealed record CaseResult(TestCase Case, CaseOutcome Outcome, string Output, Diagnostic? Error);

/// <param name="CompileErrors">When there are any, no case was run.</param>
public sealed record CheckReport(ImmutableArray<Diagnostic> CompileErrors, ImmutableArray<CaseResult> Cases)
{
    public bool Passed => !Cases.IsEmpty && Cases.All(result => result.Outcome == CaseOutcome.Passed);
}
