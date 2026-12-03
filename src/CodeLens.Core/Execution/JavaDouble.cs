using System.Globalization;

namespace CodeLens.Core.Execution;

/// <summary>
/// Writes a double the way Java's Double.toString does: plain with at least one decimal from
/// 0.001 up to ten million, otherwise in the form 1.0E10. Both languages choose the fewest digits
/// that identify the number.
/// </summary>
internal static class JavaDouble
{
    public static string ToText(double number)
    {
        if (double.IsNaN(number))
        {
            return "NaN";
        }

        if (double.IsInfinity(number))
        {
            return number > 0 ? "Infinity" : "-Infinity";
        }

        if (number == 0)
        {
            return double.IsNegative(number) ? "-0.0" : "0.0";
        }

        // The smallest double is the one common case where Java writes a second digit.
        if (Math.Abs(number) == double.Epsilon)
        {
            return number > 0 ? "4.9E-324" : "-4.9E-324";
        }

        // "R" gives the shortest digits that identify the number. Take them apart and lay them out.
        var shortest = Math.Abs(number).ToString("R", CultureInfo.InvariantCulture);
        var (digits, exponent) = Decompose(shortest);
        var sign = number < 0 ? "-" : string.Empty;

        if (exponent is >= -3 and < 7)
        {
            if (exponent < 0)
            {
                return $"{sign}0.{new string('0', -exponent - 1)}{digits}";
            }

            var padded = digits.PadRight(exponent + 2, '0');
            return $"{sign}{padded[..(exponent + 1)]}.{padded[(exponent + 1)..]}";
        }

        var fraction = digits.Length > 1 ? digits[1..] : "0";
        return string.Create(CultureInfo.InvariantCulture, $"{sign}{digits[0]}.{fraction}E{exponent}");
    }

    /// <summary>The significant digits of a positive number, and the power of ten of the first.</summary>
    private static (string Digits, int Exponent) Decompose(string text)
    {
        var exponent = 0;
        var e = text.IndexOf('E', StringComparison.Ordinal);
        if (e >= 0)
        {
            exponent = int.Parse(text.AsSpan(e + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            text = text[..e];
        }

        var dot = text.IndexOf('.', StringComparison.Ordinal);
        var whole = dot < 0 ? text.Length : dot;
        var all = dot < 0 ? text : text.Remove(dot, 1);
        var leading = all.Length - all.TrimStart('0').Length;

        return (all.Trim('0'), exponent + whole - 1 - leading);
    }
}
