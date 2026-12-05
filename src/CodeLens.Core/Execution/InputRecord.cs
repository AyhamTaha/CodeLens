namespace CodeLens.Core.Execution;

/// <summary>One accepted input.</summary>
/// <param name="Variable">Null when the text was thrown away.</param>
/// <param name="Text">What was taken from the typed line, before it was turned into a value.</param>
/// <param name="Line">The line of the program that asked for it.</param>
/// <param name="FromEarlierLine">True if it was already typed, so the program did not have to wait.</param>
public sealed record InputRecord(string? Variable, int? Index, string Text, int Line, bool FromEarlierLine = false)
{
    /// <summary>For a[i][j]: the row, and Index is the place in it.</summary>
    public int? Row { get; init; }

    /// <summary>The one character stored, when next().charAt(0) kept only the start of the text.</summary>
    public CharValue? Kept { get; init; }
}
