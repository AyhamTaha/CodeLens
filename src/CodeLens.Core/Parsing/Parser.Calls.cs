using CodeLens.Core.Diagnostics;
using CodeLens.Core.Lexing;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Parsing;

/// <summary>The methods of the subset: those of Math, and those called on a String.</summary>
public sealed partial class Parser
{
    private const string MathList = "Only Math.abs, max, min, pow, sqrt and round are supported.";

    private const string StringList =
        "Text has length, charAt, equals, equalsIgnoreCase, substring, indexOf, toUpperCase and toLowerCase.";

    private static readonly Dictionary<string, MathMethod> MathMethods = new(StringComparer.Ordinal)
    {
        ["abs"] = MathMethod.Abs,
        ["max"] = MathMethod.Max,
        ["min"] = MathMethod.Min,
        ["pow"] = MathMethod.Pow,
        ["sqrt"] = MathMethod.Sqrt,
        ["round"] = MathMethod.Round
    };

    private static readonly Dictionary<string, StringMethod> StringMethods = new(StringComparer.Ordinal)
    {
        ["length"] = StringMethod.Length,
        ["charAt"] = StringMethod.CharAt,
        ["equals"] = StringMethod.Equals,
        ["equalsIgnoreCase"] = StringMethod.EqualsIgnoreCase,
        ["substring"] = StringMethod.Substring,
        ["indexOf"] = StringMethod.IndexOf,
        ["toUpperCase"] = StringMethod.ToUpperCase,
        ["toLowerCase"] = StringMethod.ToLowerCase
    };

    /// <summary>Whatever follows a value with a dot: a method call, or the length of an array.</summary>
    private Expression ParseMembers(Expression value)
    {
        while (Match(TokenKind.Dot))
        {
            var member = Current;
            if (Next.Kind == TokenKind.LeftParen)
            {
                if (!StringMethods.TryGetValue(member.Text, out var method))
                {
                    throw Fail(DiagnosticCodes.NotSupported, $"The method '{Excerpt.Of(member.Text)}' is not supported.",
                        suggestion: AdviceForUnknownMethod(member.Text, value));
                }

                Advance();
                var (arguments, close) = ParseArguments();
                value = new StringCallExpression(value, method, arguments, member.Span, value.Span.Through(close.Span));
            }
            else if (member is { Kind: TokenKind.Identifier, Text: "length" } && value is NameExpression array)
            {
                value = new LengthExpression(array.Name, array.Span.Through(Advance().Span));
            }
            else if (member is { Kind: TokenKind.Identifier, Text: "length" } && value is IndexExpression row)
            {
                value = new RowLengthExpression(row, row.Span.Through(Advance().Span));
            }
            else
            {
                throw Fail(DiagnosticCodes.NotSupported, "Only '.length' of an array can be written without ().",
                    suggestion: member.Text switch
                    {
                        "length" => "The length of a String is a method: write length().",
                        var name when name.Equals("length", StringComparison.OrdinalIgnoreCase) =>
                            "Write length in small letters.",
                        _ => "A method call needs parentheses."
                    });
            }

            CheckDepth(value.Depth, value.Span);
        }

        return value;
    }

    private static string AdviceForUnknownMethod(string name, Expression target)
    {
        var written = target is NameExpression variable ? variable.Name : "value";
        return name switch
        {
            _ when name.Equals("toString", StringComparison.OrdinalIgnoreCase) =>
                $"To turn a value into text, join it to text: \"\" + {written}",
            "nextChar" => "Java has no nextChar(). Read a word and keep its first letter: " +
                "char c = input.next().charAt(0);",
            _ => StringMethods.Keys.FirstOrDefault(known => known.Equals(name, StringComparison.OrdinalIgnoreCase))
                is { } meant ? $"Did you mean {meant}? Capital letters matter." : StringList
        };
    }

    private MathCallExpression ParseMathCall()
    {
        var math = Advance();
        Advance(); // the dot
        var member = Current;
        if (!MathMethods.TryGetValue(member.Text, out var method) || Next.Kind != TokenKind.LeftParen)
        {
            throw Fail(DiagnosticCodes.NotSupported, $"'Math.{Excerpt.Of(member.Text)}' is not supported.",
                suggestion: member.Text == "PI" ? "Write the number yourself: final double PI = 3.14159265358979;"
                    : MathList);
        }

        Advance();
        var (arguments, close) = ParseArguments();
        var call = new MathCallExpression(method, arguments, member.Span, math.Span.Through(close.Span));
        CheckDepth(call.Depth, call.Span);
        return call;
    }

    private (IReadOnlyList<Expression> Arguments, Token Close) ParseArguments()
    {
        Expect(TokenKind.LeftParen, "(");
        var arguments = new List<Expression>();
        if (Current.Kind != TokenKind.RightParen)
        {
            do
            {
                arguments.Add(ParseExpression());
            }
            while (Match(TokenKind.Comma));
        }

        return (arguments, Expect(TokenKind.RightParen, ")"));
    }
}
