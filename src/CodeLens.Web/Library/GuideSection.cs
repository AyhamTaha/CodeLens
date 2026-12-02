using System.Collections.Immutable;

namespace CodeLens.Web.Library;

/// <param name="Code">A complete program showing the section, or null. LibraryTests runs it.</param>
public sealed record GuideSection(
    string Id, string Title, ImmutableArray<string> Points, string? Code, ImmutableArray<string> SampleInputs);
