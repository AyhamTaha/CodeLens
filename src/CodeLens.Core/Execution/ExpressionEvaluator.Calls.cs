using System.Globalization;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>The methods of Math and String, behaving as in Java.</summary>
public sealed partial class ExpressionEvaluator
{
    private Value MathCall(MathCallExpression call, Memory memory)
    {
        var values = call.Arguments.Select(argument => Visit(argument, memory)).ToList();
        var first = values[0];

        return call.Method switch
        {
            MathMethod.Sqrt => new DoubleValue(Math.Sqrt(ToDouble(first))),
            MathMethod.Pow => new DoubleValue(Power(ToDouble(first), ToDouble(values[1]))),
            MathMethod.Round => Round(first),
            MathMethod.Abs => Absolute(first),
            _ => Pick(call.Method == MathMethod.Max, first, values[1])
        };
    }

    /// <summary>Java gives NaN in two cases where .NET gives 1.</summary>
    private static double Power(double number, double exponent) =>
        double.IsNaN(exponent) || (Math.Abs(number) == 1 && double.IsInfinity(exponent))
            ? double.NaN
            : Math.Pow(number, exponent);

    /// <summary>Halves round up. Out of range gives the closest limit, and NaN gives 0.</summary>
    private static Value Round(Value value)
    {
        if (value is not DoubleValue { Number: var number })
        {
            // Java picks round(float) here, so a large int first loses precision.
            var single = (float)ToLong(value);
            return new IntValue(single >= int.MaxValue ? int.MaxValue
                : single <= int.MinValue ? int.MinValue
                : (int)single);
        }

        var below = Math.Floor(number);
        var rounded = number - below >= 0.5 ? below + 1 : below;
        return new DoubleValue(rounded).ConvertTo(ScalarType.Long);
    }

    private static Value Absolute(Value value) => value switch
    {
        DoubleValue number => new DoubleValue(Math.Abs(number.Number)),
        // The smallest value has no positive counterpart and stays as it is.
        LongValue number => new LongValue(number.Number < 0 ? unchecked(-number.Number) : number.Number),
        _ => new IntValue(value.AsWholeNumber() is var whole && whole < 0 ? unchecked(-whole) : whole)
    };

    private static Value Pick(bool larger, Value left, Value right)
    {
        if (left is DoubleValue || right is DoubleValue)
        {
            var (a, b) = (ToDouble(left), ToDouble(right));
            return new DoubleValue(larger ? Math.Max(a, b) : Math.Min(a, b));
        }

        var (x, y) = (ToLong(left), ToLong(right));
        var picked = new LongValue(larger ? Math.Max(x, y) : Math.Min(x, y));
        return left is LongValue || right is LongValue ? picked : picked.ConvertTo(ScalarType.Int);
    }

    private Value StringCall(StringCallExpression call, Memory memory)
    {
        var target = Visit(call.Target, memory);
        var arguments = call.Arguments.Select(argument => Visit(argument, memory)).ToList();
        if (target is not StringValue { Text: var text })
        {
            throw NullText(call, "this String is null, so no method can be called on it");
        }

        return call.Method switch
        {
            StringMethod.Length => new IntValue(text.Length),
            StringMethod.CharAt => CharAt(text, arguments[0].AsWholeNumber(), call.Span),
            StringMethod.Equals => new BoolValue(arguments[0] is StringValue other && other.Text == text),
            StringMethod.EqualsIgnoreCase =>
                new BoolValue(arguments[0] is StringValue other && SameIgnoringCase(text, other.Text)),
            StringMethod.Substring => Substring((StringValue)target, arguments, call.Span),
            StringMethod.IndexOf => IndexOf(text, arguments, call),
            // The two letters below become two characters in Java; .NET would keep one.
            StringMethod.ToUpperCase => Changed((StringValue)target, text.ToUpperInvariant().Replace("ß", "SS"), call.Span),
            _ => Changed((StringValue)target, text.Replace("İ", "i̇").ToLowerInvariant(), call.Span)
        };
    }

    /// <summary>As in Java, a method that changes nothing gives back the object it was called on.</summary>
    private StringValue Changed(StringValue original, string text, SourceSpan span) =>
        text == original.Text ? original : Bounded(text, span);

    private static CharValue CharAt(string text, int index, SourceSpan span) =>
        index >= 0 && index < text.Length
            ? new CharValue(text[index])
            : throw Fault(DiagnosticCodes.TextIndexOutOfRange,
                string.Create(CultureInfo.InvariantCulture,
                    $"StringIndexOutOfBoundsException: Index {index} is outside text of length {text.Length}."),
                span, text.Length == 0
                    ? "Empty text has no characters."
                    : string.Create(CultureInfo.InvariantCulture, $"Valid indexes are 0 to {text.Length - 1}."));

    /// <summary>The whole text is the same object, and no text is the object of "", as in Java.</summary>
    private static StringValue Substring(StringValue original, List<Value> arguments, SourceSpan span)
    {
        var text = original.Text;
        var begin = arguments[0].AsWholeNumber();
        var end = arguments.Count == 2 ? arguments[1].AsWholeNumber() : text.Length;

        return begin >= 0 && end <= text.Length && begin <= end
            ? end - begin == text.Length ? original
                : begin == end ? StringValue.Empty
                : new StringValue(text[begin..end])
            : throw Fault(DiagnosticCodes.TextIndexOutOfRange,
                string.Create(CultureInfo.InvariantCulture,
                    $"StringIndexOutOfBoundsException: begin {begin}, end {end}, length {text.Length}."), span,
                "substring(begin, end) needs 0 <= begin <= end <= length().");
    }

    private IntValue IndexOf(string text, List<Value> arguments, StringCallExpression call)
    {
        var start = arguments.Count == 2 ? Math.Clamp(arguments[1].AsWholeNumber(), 0, text.Length) : 0;
        string wanted;

        if (arguments[0] is StringValue part)
        {
            wanted = part.Text;
        }
        else if (arguments[0] is NullValue)
        {
            throw NullText(call, "indexOf cannot look for a String that is null");
        }
        else
        {
            // A number is the code of a character, which may lie beyond what one char holds.
            var code = arguments[0].AsWholeNumber();
            if (code is < 0 or > 0x10FFFF)
            {
                return new IntValue(-1);
            }

            wanted = code <= char.MaxValue ? ((char)code).ToString() : char.ConvertFromUtf32(code);
        }

        return new IntValue(wanted.Length == 0 ? start : text.IndexOf(wanted, start, StringComparison.Ordinal));
    }

    private static bool SameIgnoringCase(string left, string right) =>
        left.Length == right.Length && left.Zip(right).All(pair =>
        {
            var (a, b) = (char.ToUpperInvariant(pair.First), char.ToUpperInvariant(pair.Second));
            return a == b || char.ToLowerInvariant(a) == char.ToLowerInvariant(b);
        });

    private static RuntimeFaultException NullText(StringCallExpression call, string what) =>
        Fault(DiagnosticCodes.NullText, $"NullPointerException: {what}.", call.Span,
            "Give the element a value before you use it, for example \"\".");
}
