using System.Text;
using CodeLens.Core.Execution;

namespace CodeLens.Web.Services;

/// <summary>How values look in the memory panel and in explanations.</summary>
public static class ValueFormatter
{
    /// <summary>Text is quoted as it would be written in code, so "5" and 5 look different.</summary>
    /// <param name="maxTextLength">Longer text is cut and marked with "...".</param>
    public static string Format(Value value, int maxTextLength = int.MaxValue) =>
        value is StringValue text ? Quote(text.Text, maxTextLength) : value.ToText();

    public static string Quote(string text, int maxLength = int.MaxValue)
    {
        var quoted = new StringBuilder("\"");

        foreach (var character in text.AsSpan(0, Math.Min(text.Length, maxLength)))
        {
            _ = character switch
            {
                '\n' => quoted.Append("\\n"),
                '\t' => quoted.Append("\\t"),
                '"' => quoted.Append("\\\""),
                '\\' => quoted.Append("\\\\"),
                _ => quoted.Append(character)
            };
        }

        if (text.Length > maxLength)
        {
            quoted.Append("...");
        }

        return quoted.Append('"').ToString();
    }
}
