using CodeLens.Core.Diagnostics;
using CodeLens.Core.Lexing;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Parsing;

public sealed partial class Parser
{
    private static readonly HashSet<string> UnsupportedWords = new(StringComparer.Ordinal)
    {
        "var", "char", "float", "decimal", "long", "const", "switch", "case", "do", "foreach", "return",
        "class", "struct", "void", "static", "public", "private", "using", "namespace", "try", "throw"
    };

    private int _blockDepth;

    private Statement? ParseStatement()
    {
        switch (Current.Kind)
        {
            case TokenKind.IntKeyword or TokenKind.DoubleKeyword or TokenKind.BoolKeyword or TokenKind.StringKeyword:
                return EndWithSemicolon(ParseDeclaration());
            case TokenKind.PrintKeyword or TokenKind.WriteKeyword:
                return EndWithSemicolon(ParseOutput());
            case TokenKind.IfKeyword:
                return ParseIf();
            case TokenKind.WhileKeyword:
                return ParseWhile();
            case TokenKind.ForKeyword:
                return ParseFor();
            case TokenKind.BreakKeyword:
                return EndWithSemicolon(new BreakStatement(Advance().Span));
            case TokenKind.ContinueKeyword:
                return EndWithSemicolon(new ContinueStatement(Advance().Span));
            case TokenKind.Identifier when Current.Text == "do" && Next.Kind == TokenKind.LeftBrace:
                SkipDoLoop();
                return null;
            case TokenKind.Identifier:
                RejectUnsupportedStart();
                return EndWithSemicolon(ParseSimple());
            case TokenKind.ReadIntKeyword or TokenKind.ReadDoubleKeyword or
                 TokenKind.ReadBoolKeyword or TokenKind.ReadStringKeyword:
                throw MisplacedInput();
            case TokenKind.PlusPlus or TokenKind.MinusMinus:
                throw Fail(DiagnosticCodes.NotSupported, $"'{Current.Text}' must come after the name.",
                    suggestion: $"Write x{Current.Text}; instead.");
            case TokenKind.LeftBrace:
                throw Fail(DiagnosticCodes.NotSupported, "A block on its own is not supported.",
                    suggestion: "Blocks belong to if, else, while or for.");
            case TokenKind.ElseKeyword:
                throw Fail(DiagnosticCodes.UnexpectedToken, "'else' has no matching 'if'.");
            default:
                throw Fail(DiagnosticCodes.UnexpectedToken, Current.Kind == TokenKind.EndOfFile
                    ? "The program ends unexpectedly."
                    : $"'{Current.Text}' cannot start a statement.");
        }
    }

    private Statement EndWithSemicolon(Statement statement)
    {
        var semicolon = Expect(TokenKind.Semicolon, ";");
        return statement with { Span = statement.Span.Through(semicolon.Span) };
    }

    private void RejectUnsupportedStart()
    {
        var word = Current.Text;
        if (UnsupportedWords.Contains(word) &&
            Next.Kind is TokenKind.Identifier or TokenKind.LeftParen or TokenKind.LeftBrace)
        {
            throw Fail(DiagnosticCodes.NotSupported, $"'{word}' is not supported in CodeLens.",
                suggestion: "Declare variables with int, double, bool or string.");
        }

        if (word == "Console" && Next.Kind == TokenKind.Dot)
        {
            throw Fail(DiagnosticCodes.NotSupported, "'Console' is not supported in CodeLens.",
                suggestion: "Use print(value); or write(value);");
        }

        if (Next.Kind == TokenKind.LeftParen)
        {
            throw FunctionsNotSupported();
        }
    }

    private SyntaxErrorException FunctionsNotSupported() =>
        Fail(DiagnosticCodes.NotSupported, "Functions are not supported in CodeLens.");

    /// <summary>Reports do-while once and skips all of it, so its "while" is not reported again.</summary>
    private void SkipDoLoop()
    {
        _diagnostics.Report(DiagnosticCodes.NotSupported, "'do' loops are not supported in CodeLens.",
            Current.Span, "Use a while loop.");
        Advance();

        var depth = 0;
        do
        {
            var kind = Advance().Kind;
            depth += kind == TokenKind.LeftBrace ? 1 : kind == TokenKind.RightBrace ? -1 : 0;
        }
        while (depth > 0 && Current.Kind != TokenKind.EndOfFile);

        if (Current.Kind == TokenKind.WhileKeyword)
        {
            while (Current.Kind != TokenKind.EndOfFile && Advance().Kind != TokenKind.Semicolon)
            {
            }
        }
    }

    private DeclarationStatement ParseDeclaration()
    {
        var type = ParseType();
        var name = ExpectName();

        if (Current.Kind == TokenKind.LeftParen)
        {
            throw FunctionsNotSupported();
        }

        if (Current.Kind == TokenKind.LeftBracket)
        {
            throw Fail(DiagnosticCodes.NotSupported, "The brackets go after the type, not after the name.",
                suggestion: "For example: int[] a = new int[5];");
        }

        var initializer = Match(TokenKind.Equals) ? ParseInitializer() : null;

        if (Current.Kind == TokenKind.Comma)
        {
            throw Fail(DiagnosticCodes.NotSupported, "Declare one variable per statement.");
        }

        return new DeclarationStatement(type, name.Text, name.Span, initializer, type.Span.Through(Previous.Span));
    }

    private TypeSyntax ParseType()
    {
        var keyword = Advance();
        var element = ToScalarType(keyword.Kind);

        if (!Match(TokenKind.LeftBracket))
        {
            return new TypeSyntax(element, false, keyword.Span);
        }

        var close = Expect(TokenKind.RightBracket, "]");
        if (Current.Kind == TokenKind.LeftBracket)
        {
            throw Fail(DiagnosticCodes.NotSupported, "Only one-dimensional arrays are supported.");
        }

        return new TypeSyntax(element, true, keyword.Span.Through(close.Span));
    }

    private static ScalarType ToScalarType(TokenKind kind) => kind switch
    {
        TokenKind.IntKeyword => ScalarType.Int,
        TokenKind.DoubleKeyword => ScalarType.Double,
        TokenKind.BoolKeyword => ScalarType.Bool,
        _ => ScalarType.String
    };

    private Token ExpectName()
    {
        if (Current.Kind == TokenKind.Identifier)
        {
            return Advance();
        }

        if (Current.Kind is >= TokenKind.IntKeyword and <= TokenKind.ReadStringKeyword)
        {
            throw Fail(DiagnosticCodes.ReservedName,
                $"'{Current.Text}' is a reserved word and cannot be used as a name.",
                suggestion: "Choose a different name.");
        }

        throw Fail(DiagnosticCodes.ExpectedToken, "Expected a variable name here.");
    }

    private ValueSource ParseInitializer() => Current.Kind switch
    {
        TokenKind.NewKeyword => ParseNewArray(),
        TokenKind.LeftBrace => ParseArrayList(),
        _ => ParseInputOrExpression()
    };

    private NewArraySource ParseNewArray()
    {
        var keyword = Advance();
        if (Current.Kind is not (TokenKind.IntKeyword or TokenKind.DoubleKeyword or
            TokenKind.BoolKeyword or TokenKind.StringKeyword))
        {
            throw Fail(DiagnosticCodes.ExpectedToken, "Expected int, double, bool or string after 'new'.");
        }

        var element = ToScalarType(Advance().Kind);
        Expect(TokenKind.LeftBracket, "[");
        var length = ParseExpression();
        var close = Expect(TokenKind.RightBracket, "]");
        return new NewArraySource(element, length, keyword.Span.Through(close.Span));
    }

    private ArrayListSource ParseArrayList()
    {
        var open = Advance();
        if (Current.Kind == TokenKind.RightBrace)
        {
            throw Fail(DiagnosticCodes.NotSupported, "An array needs at least one element.",
                suggestion: "For example: int[] a = { 1, 2 };");
        }

        var elements = new List<Expression>();
        do
        {
            elements.Add(ParseExpression());
        }
        while (Match(TokenKind.Comma));

        var close = Expect(TokenKind.RightBrace, "}");
        return new ArrayListSource(elements, open.Span.Through(close.Span));
    }

    /// <summary>An assignment or ++/--, without the ';' so that for headers can use it too.</summary>
    private Statement ParseSimple()
    {
        var target = ParseTarget();

        if (Current.Kind is TokenKind.PlusPlus or TokenKind.MinusMinus)
        {
            var step = Advance();
            return new IncrementStatement(target, step.Kind == TokenKind.MinusMinus, target.Span.Through(step.Span));
        }

        AssignmentOperator? op = Current.Kind switch
        {
            TokenKind.Equals => AssignmentOperator.Assign,
            TokenKind.PlusEquals => AssignmentOperator.Add,
            TokenKind.MinusEquals => AssignmentOperator.Subtract,
            TokenKind.StarEquals => AssignmentOperator.Multiply,
            TokenKind.SlashEquals => AssignmentOperator.Divide,
            TokenKind.PercentEquals => AssignmentOperator.Remainder,
            _ => null
        };

        if (op is null)
        {
            throw Fail(DiagnosticCodes.NotAStatement, "This line does not change or print anything.", target.Span,
                "Assign the result to a variable, or print it.");
        }

        Advance();
        var value = op == AssignmentOperator.Assign ? ParseInputOrExpression() : ParseExpression();
        return new AssignmentStatement(target, op.Value, value, target.Span.Through(Previous.Span));
    }

    private AssignmentTarget ParseTarget()
    {
        var name = ExpectName();
        if (!Match(TokenKind.LeftBracket))
        {
            return new AssignmentTarget(name.Text, null, name.Span);
        }

        var index = ParseExpression();
        var close = Expect(TokenKind.RightBracket, "]");
        return new AssignmentTarget(name.Text, index, name.Span.Through(close.Span));
    }

    private OutputStatement ParseOutput()
    {
        var keyword = Advance();
        Expect(TokenKind.LeftParen, "(");
        var value = ParseExpression();
        var close = Expect(TokenKind.RightParen, ")");
        return new OutputStatement(value, keyword.Kind == TokenKind.PrintKeyword, keyword.Span.Through(close.Span));
    }

    private Expression ParseCondition()
    {
        Expect(TokenKind.LeftParen, "(");
        var condition = ParseExpression();
        Expect(TokenKind.RightParen, ")",
            Current.Kind == TokenKind.Equals ? "Use == to compare two values." : null);
        return condition;
    }

    private BlockStatement ParseBlock()
    {
        if (Current.Kind != TokenKind.LeftBrace)
        {
            throw Fail(DiagnosticCodes.BracesRequired, "Braces are required here.",
                suggestion: "Put the body between { and }.");
        }

        var open = Advance();
        CheckDepth(++_blockDepth, open.Span);
        try
        {
            var statements = new List<Statement>();
            while (Current.Kind is not (TokenKind.RightBrace or TokenKind.EndOfFile))
            {
                ParseStatementInto(statements);
            }

            var close = Expect(TokenKind.RightBrace, "}", "Every { needs a matching }.");
            return new BlockStatement(statements, open.Span.Through(close.Span));
        }
        finally
        {
            _blockDepth--;
        }
    }

    private IfStatement ParseIf()
    {
        var keyword = Advance();
        var condition = ParseCondition();
        var then = ParseBlock();
        Statement? otherwise = null;

        if (Match(TokenKind.ElseKeyword))
        {
            if (Current.Kind == TokenKind.IfKeyword)
            {
                // Each "else if" is one level deeper in the tree, so it counts towards the limit.
                CheckDepth(++_blockDepth, Current.Span);
                try
                {
                    otherwise = ParseIf();
                }
                finally
                {
                    _blockDepth--;
                }
            }
            else
            {
                otherwise = ParseBlock();
            }
        }

        return new IfStatement(condition, then, otherwise, keyword.Span.Through(Previous.Span));
    }

    private WhileStatement ParseWhile()
    {
        var keyword = Advance();
        var condition = ParseCondition();
        var body = ParseBlock();
        return new WhileStatement(condition, body, keyword.Span.Through(body.Span));
    }

    private ForStatement ParseFor()
    {
        var keyword = Advance();
        Expect(TokenKind.LeftParen, "(");

        Statement? initializer = Current.Kind switch
        {
            TokenKind.Semicolon => null,
            TokenKind.IntKeyword or TokenKind.DoubleKeyword or TokenKind.BoolKeyword or TokenKind.StringKeyword =>
                ParseDeclaration(),
            _ => ParseSimple()
        };
        Expect(TokenKind.Semicolon, ";");

        var condition = Current.Kind == TokenKind.Semicolon ? null : ParseExpression();
        Expect(TokenKind.Semicolon, ";");

        var update = Current.Kind == TokenKind.RightParen ? null : ParseSimple();
        Expect(TokenKind.RightParen, ")");

        var body = ParseBlock();
        return new ForStatement(initializer, condition, update, body, keyword.Span.Through(body.Span));
    }
}
