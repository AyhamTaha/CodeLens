namespace CodeLens.Web.Models;

/// <summary>One accepted input, as listed in the input panel.</summary>
/// <param name="Target">Where the value went, or null if it was thrown away.</param>
/// <param name="FromEarlierLine">True if the Scanner took it from a line that was already typed.</param>
public sealed record InputEntryView(int Line, string? Target, string Text, bool FromEarlierLine = false)
{
    /// <summary>The one character stored, if the rest of the text was dropped.</summary>
    public string? Kept { get; init; }
}
