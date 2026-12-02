using System.Globalization;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Lexing;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Parsing;

public sealed partial class Parser
{
    private int _expressionNesting;

    private static bool IsInputKeyword(TokenKind kind) => kind is
        TokenKind.ReadIntKeyword or TokenKind.ReadDoubleKeyword or
        TokenKind.ReadBoolKeyword or TokenKind.ReadStringKeyword;

    private static bool IsBinaryOperator(TokenKind kind) =>
        kind is >= TokenKind.Plus and <= TokenKind.PipePipe && kind != TokenKind.Bang;

    private SyntaxErrorException MisplacedInput() =>
        Fail(DiagnosticCodes.MisplacedInput, "Input must be the whole right-hand side of '='.",
            suggestion: "Read into a variable first, for example: int n = readInt();");

    private ValueSource ParseInputOrExpression() =>
        IsInputKeyword(Current.Kind) ? ParseInput() : ParseExpression();

    private InputSource ParseInput()
    {
        var keyword = Advance();
        var type = keyword.Kind switch
        {
            TokenKind.ReadIntKeyword => ScalarType.Int,
            TokenKind.ReadDoubleKeyword => ScalarType.Double,
            TokenKind.ReadBoolKeyword => ScalarType.Bool,
            _ => ScalarType.String
        };

        Expect(TokenKind.LeftParen, "(");
        var close = Expect(TokenKind.RightParen, ")");

        if (IsBinaryOperator(Current.Kind))
        {
            throw MisplacedInput();
        }

        return new InputSource(type, keyword.Span.Through(close.Span));
    }

    // One method per precedence level, lowest first.
    private Expression ParseExpression() => ParseOr();

    private Expression ParseOr() => ParseLeftAssociative(ParseAnd, kind => kind switch
    {
        TokenKind.PipePipe => BinaryOperator.Or,
        _ => null
    });

    private Expression ParseAnd() => ParseLeftAssociative(ParseEquality, kind => kind switch
    {
        TokenKind.AmpersandAmpersand => BinaryOperator.And,
        _ => null
    });

    private Expression ParseEquality() => ParseLeftAssociative(ParseComparison, kind => kind switch
    {
        TokenKind.EqualsEquals => BinaryOperator.Equal,
        TokenKind.BangEquals => BinaryOperator.NotEqual,
        _ => null
    });

    private Expression ParseComparison() => ParseLeftAssociative(ParseAdditive, kind => kind switch
    {
        TokenKind.Less => BinaryOperator.Less,
        TokenKind.LessEquals => BinaryOperator.LessOrEqual,
        TokenKind.Greater => BinaryOperator.Greater,
        TokenKind.GreaterEquals => BinaryOperator.GreaterOrEqual,
        _ => null
    });

    private Expression ParseAdditive() => ParseLeftAssociative(ParseTerm, kind => kind switch
    {
        TokenKind.Plus => BinaryOperator.Add,
        TokenKind.Minus => BinaryOperator.Subtract,
        _ => null
    });

    private Expression ParseTerm() => ParseLeftAssociative(ParseUnary, kind => kind switch
    {
        TokenKind.Star => BinaryOperator.Multiply,
        TokenKind.Slash => BinaryOperator.Divide,
        TokenKind.Percent => BinaryOperator.Remainder,
        _ => null
    });

    private Expression ParseLeftAssociative(Func<Expression> operand, Func<TokenKind, BinaryOperator?> match)
    {
        var left = operand();
        while (match(Current.Kind) is { } op)
        {
            Advance();
            var right = operand();
            left = new BinaryExpression(op, left, right, left.Span.Through(right.Span));
            CheckDepth(left.Depth, left.Span);
        }

        return left;
    }

    /// <summary>Every recursive path through an expression passes here, so this bounds the C# call stack.</summary>
    private Expression ParseUnary()
    {
        CheckDepth(++_expressionNesting, Current.Span);
        try
        {
            if (Current.Kind is not (TokenKind.Minus or TokenKind.Bang))
            {
                return ParsePrimary();
            }

            var op = Advance();

            // 2147483648 only fits in an int when it is negated, so the two are read together.
            if (op.Kind == TokenKind.Minus && Current is { Kind: TokenKind.IntLiteral, Text: "2147483648" })
            {
                return new IntLiteralExpression(int.MinValue, op.Span.Through(Advance().Span));
            }

            var operand = ParseUnary();
            var unary = new UnaryExpression(
                op.Kind == TokenKind.Minus ? UnaryOperator.Negate : UnaryOperator.Not,
                operand, op.Span.Through(operand.Span));
            CheckDepth(unary.Depth, unary.Span);
            return unary;
        }
        finally
        {
            _expressionNesting--;
        }
    }

    private Expression ParsePrimary()
    {
        var token = Current;
        switch (token.Kind)
        {
            case TokenKind.IntLiteral:
                if (!int.TryParse(token.Text, CultureInfo.InvariantCulture, out var number))
                {
                    throw Fail(DiagnosticCodes.NumberOutOfRange,
                        $"{token.Text} is too large for an int (the largest is {int.MaxValue}).",
                        suggestion: "Use a smaller number or a double.");
                }

                Advance();
                return new IntLiteralExpression(number, token.Span);

            case TokenKind.DoubleLiteral:
                Advance();
                return new DoubleLiteralExpression(
                    double.Parse(token.Text, CultureInfo.InvariantCulture), token.Span);

            case TokenKind.StringLiteral:
                Advance();
                return new StringLiteralExpression(token.Text, token.Span);

            case TokenKind.TrueKeyword or TokenKind.FalseKeyword:
                Advance();
                return new BoolLiteralExpression(token.Kind == TokenKind.TrueKeyword, token.Span);

            case TokenKind.Identifier:
                return ParseNameExpression();

            case TokenKind.LeftParen:
                return ParseParenthesized();

            case TokenKind.NewKeyword or TokenKind.LeftBrace:
                throw Fail(DiagnosticCodes.NotSupported, "Arrays can only be created where they are declared.",
                    suggestion: "For example: int[] a = new int[5];");

            default:
                if (IsInputKeyword(token.Kind))
                {
                    throw MisplacedInput();
                }

                throw Fail(DiagnosticCodes.ExpectedExpression, "Expected a value here.",
                    suggestion: AdviceForMissingValue());
        }
    }

    private string AdviceForMissingValue() => (Previous.Kind, Current.Kind) switch
    {
        (TokenKind.Equals, TokenKind.Plus or TokenKind.Star or TokenKind.Slash or TokenKind.Percent) =>
            "To add to a variable, write +=. The = comes second.",
        (TokenKind.Equals, TokenKind.Greater or TokenKind.Less) => "Write >= or <=, with the = second.",
        _ => "Write a number, some text, true, false or a variable name."
    };

    private Expression ParseParenthesized()
    {
        var open = Advance();
        if (Current.Kind is TokenKind.IntKeyword or TokenKind.DoubleKeyword or
            TokenKind.BoolKeyword or TokenKind.StringKeyword)
        {
            throw Fail(DiagnosticCodes.NotSupported, "Casts are not supported in CodeLens.",
                suggestion: "There are no casts. An int can be stored in a double directly.");
        }

        var inner = ParseExpression();
        var close = Expect(TokenKind.RightParen, ")");

        // An operator's span grows to include its parentheses. Names keep theirs, so that
        // "is not declared" and similar messages point exactly at the name.
        return inner is BinaryExpression or UnaryExpression
            ? inner with { Span = open.Span.Through(close.Span) }
            : inner;
    }

    private Expression ParseNameExpression()
    {
        if (Next.Kind == TokenKind.LeftParen)
        {
            throw FunctionsNotSupported(Current);
        }

        var name = Advance();
        Expression result;

        if (Match(TokenKind.LeftBracket))
        {
            var index = ParseExpression();
            var close = Expect(TokenKind.RightBracket, "]");
            result = new IndexExpression(name.Text, index, name.Span.Through(close.Span));
            CheckDepth(result.Depth, result.Span);
        }
        else if (Match(TokenKind.Dot))
        {
            if (Current is not { Kind: TokenKind.Identifier, Text: "Length" })
            {
                throw Fail(DiagnosticCodes.NotSupported, "Only '.Length' is supported after a name.",
                    suggestion: Current.Text switch
                    {
                        var member when member.Equals("length", StringComparison.OrdinalIgnoreCase) =>
                            "Write Length with a capital L.",
                        "ToString" => $"To turn a value into text, join it to text: \"\" + {name.Text}",
                        _ => "Names have no methods. Only arrays have .Length."
                    });
            }

            result = new LengthExpression(name.Text, name.Span.Through(Advance().Span));
            if (Current.Kind == TokenKind.LeftParen)
            {
                throw Fail(DiagnosticCodes.NotSupported, "'.Length' is not a function.",
                    suggestion: $"Write {name.Text}.Length without parentheses.");
            }
        }
        else
        {
            result = new NameExpression(name.Text, name.Span);
        }

        if (Current.Kind is TokenKind.PlusPlus or TokenKind.MinusMinus)
        {
            throw Fail(DiagnosticCodes.NotSupported, $"'{Current.Text}' cannot be used inside an expression.",
                suggestion: "Put it on its own line.");
        }

        return result;
    }
}
