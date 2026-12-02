using CodeLens.Core.Diagnostics;

namespace CodeLens.Web.Models;

/// <summary>
/// Everything the workspace needs to draw one moment of a program.
/// <c>WorkspaceViewBuilder</c> builds it from the interpreter's state.
/// </summary>
public sealed record WorkspaceView
{
    public required RunStatus Status { get; init; }

    public int StepNumber { get; init; }

    /// <summary>The line about to run.</summary>
    public int? CurrentLine { get; init; }

    public int? ErrorLine { get; init; }

    public string? Explanation { get; init; }

    public IReadOnlyList<ScopeView> Scopes { get; init; } = [];

    public IReadOnlyList<ArrayView> Arrays { get; init; } = [];

    public string Output { get; init; } = string.Empty;

    public InputRequest? Input { get; init; }

    public IReadOnlyList<InputEntryView> InputHistory { get; init; } = [];

    public IReadOnlyList<Diagnostic> Diagnostics { get; init; } = [];
}
