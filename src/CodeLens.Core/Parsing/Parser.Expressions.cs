using System.Globalization;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Lexing;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Parsing;

public sealed partial class Parser
{
    private int _expressionNesting;

    private static readonly Dictionary<string, ScannerMethod> ScannerMethods = new(StringComparer.Ordinal)
    {
        ["nextInt"] = ScannerMethod.NextInt,
        ["nextDouble"] = ScannerMethod.NextDouble,
        ["nextBoolean"] = ScannerMethod.NextBoolean,
        ["next"] = ScannerMethod.Next,
        ["nextLine"] = ScannerMethod.NextLine
    };

    private static bool IsBinaryOperator(TokenKind kind) =>
        kind is >= TokenKind.Plus and <= TokenKind.PipePipe && kind != TokenKind.Bang;

    /// <summary>True at "name.nextInt(" and its relatives.</summary>
    private bool AtScannerCall() =>
        Current.Kind == TokenKind.Identifier && Next.Kind == TokenKind.Dot &&
        ScannerMethods.ContainsKey(Ahead(2).Text) && Ahead(3).Kind == TokenKind.LeftParen;

    private SyntaxErrorException MisplacedInput() =>
        Fail(DiagnosticCodes.MisplacedInput, "Input must be the whole right-hand side of '='.",
            suggestion: "Read into a variable first, for example: int n = input.nextInt();");

    private ValueSource ParseInputOrExpression() => AtScannerCall() ? ParseInput() : ParseExpression();

    private InputSource ParseInput()
    {
        var scanner = Advance();
        Advance(); // the dot
        var method = ScannerMethods[Advance().Text];

        Expect(TokenKind.LeftParen, "(");
        var close = Expect(TokenKind.RightParen, ")");

        if (method == ScannerMethod.Next && AtCharAt())
        {
            method = ScannerMethod.NextChar;
            close = ParseFirstCharacter();
        }

        if (IsBinaryOperator(Current.Kind) || Current.Kind is TokenKind.Question or TokenKind.Dot)
        {
            throw MisplacedInput();
        }

        return new InputSource(method, scanner.Text, scanner.Span, scanner.Span.Through(close.Span));
    }

    private bool AtCharAt() =>
        Current.Kind == TokenKind.Dot && Next.Text == "charAt" && Ahead(2).Kind == TokenKind.LeftParen;

    /// <summary>Takes ".charAt(0)" after "input.next()". No other position can follow an input call.</summary>
    private Token ParseFirstCharacter()
    {
        Advance(); // the dot
        var name = Advance();
        Advance(); // (

        if (Current is not { Kind: TokenKind.IntLiteral, Text: "0" } || Next.Kind != TokenKind.RightParen)
        {
            throw Fail(DiagnosticCodes.NotSupported, "Only input.next().charAt(0) can read a character.", name.Span,
                "For another position, read the word first: String word = input.next();");
        }

        Advance(); // 0
        return Advance();
    }

    // One method per precedence level, lowest first.
    private Expression ParseExpression()
    {
        var condition = ParseOr();
        return Current.Kind == TokenKind.Question ? ParseConditional(condition) : condition;
    }

    /// <summary>?: binds loosest of all, and a chain of them groups to the right.</summary>
    private ConditionalExpression ParseConditional(Expression condition)
    {
        CheckDepth(++_expressionNesting, Current.Span);
        try
        {
            Advance(); // ?
            var whenTrue = ParseExpression();
            Expect(TokenKind.Colon, ":", "A choice is written: condition ? first : second");
            var whenFalse = ParseExpression();
            var result = new ConditionalExpression(condition, whenTrue, whenFalse,
                condition.Span.Through(whenFalse.Span));
            CheckDepth(result.Depth, result.Span);
            return result;
        }
        finally
        {
            _expressionNesting--;
        }
    }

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
            if (AtCast())
            {
                return ParseCast();
            }

            if (Current.Kind is not (TokenKind.Minus or TokenKind.Bang))
            {
                var value = ParseMembers(ParsePrimary());
                if (Current.Kind is TokenKind.PlusPlus or TokenKind.MinusMinus)
                {
                    throw Fail(DiagnosticCodes.NotSupported, $"'{Current.Text}' cannot be used inside an expression.",
                        suggestion: "Put it on its own line.");
                }

                return value;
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

    /// <summary>True at "(int)" and its relatives. A type keyword cannot start any other value.</summary>
    private bool AtCast() => Current.Kind == TokenKind.LeftParen && IsTypeKeyword(Next.Kind);

    /// <summary>A cast binds tighter than arithmetic: (double) a / b converts a, then divides.</summary>
    private CastExpression ParseCast()
    {
        var open = Advance();
        if (Current.Kind is not (TokenKind.IntKeyword or TokenKind.DoubleKeyword or TokenKind.CharKeyword) ||
            Next.Kind != TokenKind.RightParen)
        {
            throw Fail(DiagnosticCodes.NotSupported, "Only (int), (double) and (char) casts are supported.",
                suggestion: "To turn a value into text, join it to text: \"\" + value");
        }

        var target = ToScalarType(Advance().Kind);
        Advance(); // )

        var operand = ParseUnary();
        var cast = new CastExpression(target, operand, open.Span.Through(operand.Span));
        CheckDepth(cast.Depth, cast.Span);
        return cast;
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

            case TokenKind.CharLiteral:
                Advance();
                return new CharLiteralExpression(token.Text[0], token.Span);

            case TokenKind.TrueKeyword or TokenKind.FalseKeyword:
                Advance();
                return new BoolLiteralExpression(token.Kind == TokenKind.TrueKeyword, token.Span);

            case TokenKind.Identifier when token.Text == "Math" && Next.Kind == TokenKind.Dot:
                return ParseMathCall();

            case TokenKind.Identifier:
                return ParseNameExpression();

            case TokenKind.StringKeyword when Next.Kind == TokenKind.Dot:
                throw Fail(DiagnosticCodes.NotSupported, "Methods of the String class are not supported.",
                    suggestion: "To turn a value into text, join it to text: \"\" + value");

            case TokenKind.LeftParen:
                return ParseParenthesized();

            case TokenKind.NewKeyword or TokenKind.LeftBrace:
                throw Fail(DiagnosticCodes.NotSupported, "A new array must be stored in a variable first.",
                    suggestion: "For example: int[] a = new int[5]; and then use a.");

            case TokenKind.PlusPlus or TokenKind.MinusMinus:
                throw Fail(DiagnosticCodes.NotSupported, $"'{token.Text}' cannot be used inside an expression.",
                    suggestion: "Put it on its own line.");

            default:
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

    /// <summary>name(arguments). Whether such a method exists is checked once all are known.</summary>
    private CallExpression ParseCall()
    {
        var name = ExpectName();
        var (arguments, close) = ParseArguments();
        var call = new CallExpression(name.Text, name.Span, arguments, name.Span.Through(close.Span));
        CheckDepth(call.Depth, call.Span);
        return call;
    }

    private Expression ParseParenthesized()
    {
        var open = Advance();
        var inner = ParseExpression();
        var close = Expect(TokenKind.RightParen, ")");

        // An operator's span grows to include its parentheses. Names keep theirs, so that
        // "is not declared" and similar messages point exactly at the name.
        return inner is BinaryExpression or UnaryExpression or CastExpression or ConditionalExpression
            ? inner with { Span = open.Span.Through(close.Span) }
            : inner;
    }

    private Expression ParseNameExpression()
    {
        if (AtScannerCall())
        {
            throw MisplacedInput();
        }

        if (Next.Kind == TokenKind.LeftParen)
        {
            return ParseCall();
        }

        if (Current.Text == "null")
        {
            throw Fail(DiagnosticCodes.NotSupported, "'null' is not supported yet.",
                suggestion: "Use empty text \"\" instead.");
        }

        if (Current.Text is "Math" or "System" or "Integer")
        {
            throw Fail(DiagnosticCodes.NotSupported, $"'{Current.Text}' cannot be used in a value.",
                suggestion: Current.Text == "Math" ? "Call a method, for example Math.abs(x)." : "Remove it.");
        }

        var name = Advance();
        if (!Match(TokenKind.LeftBracket))
        {
            return new NameExpression(name.Text, name.Span);
        }

        var index = ParseExpression();
        var close = Expect(TokenKind.RightBracket, "]");
        var element = new IndexExpression(name.Text, index, name.Span.Through(close.Span));
        CheckDepth(element.Depth, element.Span);
        if (!Match(TokenKind.LeftBracket))
        {
            return element;
        }

        var place = ParseExpression();
        close = Expect(TokenKind.RightBracket, "]");
        if (Current.Kind == TokenKind.LeftBracket)
        {
            throw TooManyDimensions();
        }

        var inRow = new RowElementExpression(element, place, name.Span.Through(close.Span));
        CheckDepth(inRow.Depth, inRow.Span);
        return inRow;
    }
}
