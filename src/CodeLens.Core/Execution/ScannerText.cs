using System.Globalization;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>
/// The rules of Java's Scanner for the text of one line: what a call takes from it, and what value
/// that text is.
/// </summary>
internal static class ScannerText
{
    /// <summary>
    /// nextLine takes everything left, even nothing. The others skip spaces and take one word.
    /// </summary>
    /// <param name="line">What is left of the current line, or null if there is no current line.</param>
    /// <returns>The text taken, null if another line is needed, and what is left afterwards.</returns>
    public static (string? Token, string? Remaining) Take(string? line, ScannerMethod method)
    {
        if (line is null || method == ScannerMethod.NextLine)
        {
            return (line, null);
        }

        var start = 0;
        while (start < line.Length && char.IsWhiteSpace(line[start]))
        {
            start++;
        }

        var end = start;
        while (end < line.Length && !char.IsWhiteSpace(line[end]))
        {
            end++;
        }

        return start == end ? (null, null) : (line[start..end], line[end..]);
    }

    public static EvaluationResult Parse(string token, ScannerMethod method, SourceSpan span) => method switch
    {
        ScannerMethod.NextInt => int.TryParse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
                out var number)
            ? Accept(new IntValue(number))
            : Mismatch(token, "a whole number that fits in an int", span),
        ScannerMethod.NextDouble => TryParseDouble(token, out var real)
            ? Accept(new DoubleValue(real))
            : Mismatch(token, "a number", span),
        ScannerMethod.NextBoolean => token.ToLowerInvariant() is "true" or "false"
            ? Accept(new BoolValue(token.Equals("true", StringComparison.OrdinalIgnoreCase)))
            : Mismatch(token, "true or false", span),
        ScannerMethod.NextChar => Accept(new CharValue(token[0])),
        _ => Accept(token.Length == 0 ? StringValue.Empty : new StringValue(token))
    };

    public static Diagnostic Nothing(SourceSpan span) =>
        new(DiagnosticCodes.InputNotAccepted, "The line is empty, so Java keeps waiting.", span,
            "Type a value, then send it.");

    public static Diagnostic TooLong(string line, ExecutionLimits limits, SourceSpan span) =>
        new(DiagnosticCodes.InputNotAccepted,
            string.Create(CultureInfo.InvariantCulture, $"The line has {line.Length:N0} characters."), span,
            string.Create(CultureInfo.InvariantCulture, $"Type at most {limits.MaxStringLength:N0} characters."));

    private static bool TryParseDouble(string token, out double number)
    {
        // The framework is more lenient about words than Java, so they are matched exactly.
        if (token is "NaN" or "Infinity" or "+Infinity" or "-Infinity")
        {
            number = token == "NaN" ? double.NaN
                : token[0] == '-' ? double.NegativeInfinity
                : double.PositiveInfinity;
            return true;
        }

        const NumberStyles Style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint |
            NumberStyles.AllowExponent;
        number = 0;
        return token.All(c => char.IsAsciiDigit(c) || c is '.' or '+' or '-' or 'e' or 'E') &&
            double.TryParse(token, Style, CultureInfo.InvariantCulture, out number);
    }

    private static EvaluationResult Accept(Value value) => new(value, null);

    private static EvaluationResult Mismatch(string token, string expected, SourceSpan span) =>
        new(null, new Diagnostic(DiagnosticCodes.InputMismatch,
            $"InputMismatchException: \"{Excerpt.Of(token)}\" is not {expected}.", span,
            "In Java the program stops here. Press Reset to run it again with another value."));
}
