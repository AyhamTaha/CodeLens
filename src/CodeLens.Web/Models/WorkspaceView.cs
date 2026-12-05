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

    /// <summary>How the expressions of the last step were worked out.</summary>
    public IReadOnlyList<CalculationView> Calculations { get; init; } = [];

    public IReadOnlyList<ScopeView> Scopes { get; init; } = [];

    /// <summary>The method <see cref="Scopes"/> belong to, or null while no call is being run.</summary>
    public string? RunningMethod { get; init; }

    /// <summary>The methods waiting for a call to return, the nearest caller first.</summary>
    public IReadOnlyList<FrameView> Waiting { get; init; } = [];

    public IReadOnlyList<ArrayView> Arrays { get; init; } = [];

    /// <summary>Arrays in use that are not in <see cref="Arrays"/> because there are too many to draw.</summary>
    public int HiddenArrays { get; init; }

    /// <summary>The String objects in use.</summary>
    public IReadOnlyList<TextObjectView> Texts { get; init; } = [];

    public string Output { get; init; } = string.Empty;

    public InputRequest? Input { get; init; }

    public IReadOnlyList<InputEntryView> InputHistory { get; init; } = [];

    /// <summary>
    /// What the Scanner has not yet taken from the last typed line, quoted, or null if no line is
    /// being read. Empty quotes mean that only the end of the line is left.
    /// </summary>
    public string? LeftOnLine { get; init; }

    public IReadOnlyList<Diagnostic> Diagnostics { get; init; } = [];
}
