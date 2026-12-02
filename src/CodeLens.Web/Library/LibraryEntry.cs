using System.Collections.Immutable;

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

/// <summary>A task for the student. Nothing checks the answer; the expected output is shown to compare.</summary>
public sealed record Exercise(
    string Id, string Topic, string Title, string Task, string Hint, string Source, string Solution,
    ImmutableArray<string> SampleInputs, string ExpectedOutput)
    : LibraryEntry(Id, Topic, Title, Source, SampleInputs, ExpectedOutput);
