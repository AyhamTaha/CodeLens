using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>What a waiting program asks for.</summary>
/// <param name="Variable">Null when the text will be thrown away.</param>
/// <param name="Index">Set when the value goes into one array element.</param>
/// <param name="Rejection">Why the last text sent was not accepted, or null.</param>
public sealed record PendingInput(string? Variable, ScannerMethod Method, int? Index, Diagnostic? Rejection = null)
{
    /// <summary>Set when the value goes into a[i][j]: the row, which was found before waiting.</summary>
    public RowPlace? Row { get; init; }
}
