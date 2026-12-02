namespace CodeLens.Core.Diagnostics;

/// <summary>Quotes a piece of the student's text inside a message without letting it take over.</summary>
internal static class Excerpt
{
    private const int MaxLength = 40;

    public static string Of(string text) => text.Length <= MaxLength ? text : text[..MaxLength] + "...";
}
