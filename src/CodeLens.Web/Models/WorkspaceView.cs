using CodeLens.Core.Diagnostics;

namespace CodeLens.Web.Models;

/// <summary>
/// Everything the workspace needs to draw one moment of a program.
/// In Milestone 2 it is filled with hand-written preview data; from Milestone 6
/// it will be built from the interpreter's execution state.
/// </summary>
public sealed record WorkspaceView
{
    public required string Source { get; init; }

    public required RunStatus Status { get; init; }

    public int StepNumber { get; init; }

    public int? CurrentLine { get; init; }

    public string? Explanation { get; init; }

    public IReadOnlyList<ScopeView> Scopes { get; init; } = [];

    public IReadOnlyList<ArrayView> Arrays { get; init; } = [];

    public string Output { get; init; } = string.Empty;

    public InputRequest? Input { get; init; }

    public IReadOnlyList<Diagnostic> Diagnostics { get; init; } = [];
}
