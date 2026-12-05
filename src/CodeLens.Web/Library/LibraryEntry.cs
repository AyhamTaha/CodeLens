using System.Collections.Immutable;
using CodeLens.Core.Checking;

namespace CodeLens.Web.Library;

/// <summary>A program the application offers.</summary>
/// <param name="Source">The code put into the editor.</param>
/// <param name="SampleInputs">What to type when it asks, to get the expected output.</param>
/// <param name="ExpectedOutput">The output of the finished example, or of a correct solution.</param>
public abstract record LibraryEntry(
    string Id, string Topic, string Title, string Source, ImmutableArray<string> SampleInputs, string ExpectedOutput);

/// <param name="Concept">What to understand and what to watch while stepping.</param>
/// <param name="ExpectedError">Set when the example fails on purpose.</param>
public sealed record CodeExample(
    string Id, string Topic, string Title, string Concept, string Source, ImmutableArray<string> SampleInputs,
    string ExpectedOutput, string? ExpectedError = null)
    : LibraryEntry(Id, Topic, Title, Source, SampleInputs, ExpectedOutput);

/// <summary>How hard a challenge is.</summary>
public enum ChallengeLevel
{
    Easy,
    Medium,
    Hard
}

/// <summary>A task for the student, checked by running their program with several inputs.</summary>
/// <param name="MoreCases">Further runs, besides the sample one that is shown with the task.</param>
public sealed record Exercise(
    string Id, string Topic, string Title, string Task, string Hint, string Source, string Solution,
    ImmutableArray<string> SampleInputs, string ExpectedOutput, ImmutableArray<TestCase> MoreCases)
    : LibraryEntry(Id, Topic, Title, Source, SampleInputs, ExpectedOutput)
{
    /// <summary>Set for a challenge, whose solution is not shown. Null for an exercise.</summary>
    public ChallengeLevel? Level { get; init; }

    /// <summary>Every run a solution has to get right, the sample first.</summary>
    public ImmutableArray<TestCase> Cases => [new(SampleInputs, ExpectedOutput), .. MoreCases];
}
