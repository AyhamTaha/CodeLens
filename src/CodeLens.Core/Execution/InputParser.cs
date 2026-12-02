using System.Globalization;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>
/// Turns text typed by the user into a value of the type the program asked for. Numbers are read
/// the way they are written in code: with a dot for decimals, whatever the computer's language.
/// </summary>
internal static class InputParser
{
    private const int MaxQuotedLength = 40;

    public static EvaluationResult Parse(string text, ScalarType type, ExecutionLimits limits, SourceSpan span)
    {
        if (text.Length > limits.MaxStringLength)
        {
            return Reject(span,
                string.Create(CultureInfo.InvariantCulture, $"The text has {text.Length:N0} characters."),
                string.Create(CultureInfo.InvariantCulture,
                    $"Type at most {limits.MaxStringLength:N0} characters."));
        }

        // Text is taken exactly as typed; for the other types, surrounding spaces mean nothing.
        if (type == ScalarType.String)
        {
            return Accept(new StringValue(text));
        }

        var trimmed = text.Trim();
        return type switch
        {
            ScalarType.Int => ParseInt(trimmed, span),
            ScalarType.Double => ParseDouble(trimmed, span),
            _ => ParseBool(trimmed, span)
        };
    }

    private static EvaluationResult ParseInt(string text, SourceSpan span)
    {
        if (int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number))
        {
            return Accept(new IntValue(number));
        }

        var digits = text.StartsWith('-') || text.StartsWith('+') ? text[1..] : text;
        return digits.Length > 0 && digits.All(char.IsAsciiDigit)
            ? Reject(span, $"{Shorten(text)} is too large or too small for an int.",
                string.Create(CultureInfo.InvariantCulture, $"An int is from {int.MinValue} to {int.MaxValue}."))
            : Reject(span, NotA(text, "a whole number"), "Type a whole number such as 42 or -7.");
    }

    private static EvaluationResult ParseDouble(string text, SourceSpan span)
    {
        const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

        // The framework also accepts "NaN" and "Infinity", which the language does not have.
        return double.TryParse(text, style, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number)
            ? Accept(new DoubleValue(number))
            : Reject(span, NotA(text, "a number"), "Type a number such as 2.5 or -3, with a dot for decimals.");
    }

    private static EvaluationResult ParseBool(string text, SourceSpan span) => text switch
    {
        "true" => Accept(new BoolValue(true)),
        "false" => Accept(new BoolValue(false)),
        _ => Reject(span, NotA(text, "true or false"), "Type true or false, in small letters.")
    };

    private static string NotA(string text, string expected) =>
        text.Length == 0 ? $"Nothing was typed, but {expected} is needed." : $"\"{Shorten(text)}\" is not {expected}.";

    private static string Shorten(string text) =>
        text.Length <= MaxQuotedLength ? text : text[..MaxQuotedLength] + "...";

    private static EvaluationResult Accept(Value value) => new(value, null);

    private static EvaluationResult Reject(SourceSpan span, string message, string suggestion) =>
        new(null, new Diagnostic(DiagnosticCodes.BadInput, message, span, suggestion));
}
