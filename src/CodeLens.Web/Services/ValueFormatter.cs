using System.Globalization;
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
        CharValue character => Quote(character.Character),
        ArrayValue array => List(array),
        _ => value.ToText()
    };

    /// <summary>A row inside an array of rows is shown by its number alone, such as #2.</summary>
    public static string FormatElement(Value element) => element is ArrayReference row
        ? string.Create(CultureInfo.InvariantCulture, $"#{row.Object}")
        : Format(element, MaxElementTextLength);

    private static string List(ArrayValue array)
    {
        var shown = string.Join(", ", array.Elements.Take(MaxListedElements).Select(FormatElement));
        var rest = array.Elements.Count > MaxListedElements ? ", ..." : string.Empty;
        return $"{{ {shown}{rest} }}";
    }

    /// <summary>A char as code writes it. One that cannot be seen is shown by its number.</summary>
    private static string Quote(char character) => character switch
    {
        '\n' => "'\\n'",
        '\t' => "'\\t'",
        '\'' => "'\\''",
        '\\' => "'\\\\'",
        _ when char.IsControl(character) || char.IsSurrogate(character) =>
            string.Create(CultureInfo.InvariantCulture, $"'\\u{(int)character:x4}'"),
        _ => $"'{character}'"
    };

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
