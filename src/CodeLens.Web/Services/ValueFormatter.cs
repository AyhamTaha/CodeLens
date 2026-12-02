using System.Text;
using CodeLens.Core.Execution;

namespace CodeLens.Web.Services;

/// <summary>How values look in the memory panel and in explanations.</summary>
public static class ValueFormatter
{
    /// <summary>A whole array is shown with at most this many elements; the array panel has them all.</summary>
    private const int MaxListedElements = 8;

    /// <summary>The longest text shown inside one array element.</summary>
    private const int MaxElementTextLength = 24;

    /// <summary>Text is quoted as it would be written in code, so "5" and 5 look different.</summary>
    /// <param name="maxTextLength">Longer text is cut and marked with "...".</param>
    public static string Format(Value value, int maxTextLength = int.MaxValue) => value switch
    {
        StringValue text => Quote(text.Text, maxTextLength),
        ArrayValue array => List(array),
        _ => value.ToText()
    };

    public static string FormatElement(Value element) => Format(element, MaxElementTextLength);

    private static string List(ArrayValue array)
    {
        var shown = string.Join(", ", array.Elements.Take(MaxListedElements).Select(FormatElement));
        var rest = array.Elements.Count > MaxListedElements ? ", ..." : string.Empty;
        return $"{{ {shown}{rest} }}";
    }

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
