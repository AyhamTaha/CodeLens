using CodeLens.Core.Diagnostics;
using CodeLens.Core.Lexing;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Parsing;

public sealed partial class Parser
{
    private const string UseOwnTypes = "Declare variables with int, double, bool or string.";
    private const string NoWrapper = "Write the statements directly; no class or method is needed.";
    private const string NoFunctions = "There are no functions. Write the statements directly.";
    private const string NoExceptions = "There are no exceptions. Check values with if before using them.";

    /// <summary>Words from other languages, and what to do in CodeLens instead.</summary>
    private static readonly Dictionary<string, string> UnsupportedWords = new(StringComparer.Ordinal)
    {
        ["var"] = UseOwnTypes,
        ["let"] = UseOwnTypes,
        ["const"] = UseOwnTypes,
        ["char"] = "Use string for text.",
        ["float"] = "Use double for numbers with decimals.",
        ["decimal"] = "Use double for numbers with decimals.",
        ["long"] = "Use int, or double for larger numbers.",
        ["switch"] = "Use if, else if and else.",
        ["case"] = "Use if, else if and else.",
        ["do"] = "Use a while loop.",
        ["foreach"] = "Use a for loop with an index: for (int i = 0; i < a.Length; i++).",
        ["return"] = "A program simply runs to its last line. Use break to leave a loop.",
        ["class"] = NoWrapper,
        ["struct"] = NoWrapper,
        ["void"] = NoWrapper,
        ["static"] = NoWrapper,
        ["public"] = NoWrapper,
        ["private"] = NoWrapper,
        ["using"] = NoWrapper,
        ["namespace"] = NoWrapper,
        ["def"] = NoFunctions,
        ["function"] = NoFunctions,
        ["try"] = NoExceptions,
        ["throw"] = NoExceptions
    };

    /// <summary>Type names as other languages, or a capital letter, would write them.</summary>
    private static readonly Dictionary<string, string> MistypedTypes = new(StringComparer.Ordinal)
    {
        ["Int"] = "int",
        ["Integer"] = "int",
        ["integer"] = "int",
        ["Double"] = "double",
        ["Bool"] = "bool",
        ["Boolean"] = "bool",
        ["boolean"] = "bool",
        ["String"] = "string",
        ["str"] = "string"
    };

    private static readonly string[] Builtins =
        ["print", "write", "readInt", "readDouble", "readBool", "readString", "if", "while", "for"];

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
                throw Fail(DiagnosticCodes.UnexpectedToken, "'else' has no matching 'if'.",
                    suggestion: "Put else directly after the } of an if.");
            default:
                throw Fail(DiagnosticCodes.UnexpectedToken, Current.Kind == TokenKind.EndOfFile
                    ? "The program ends unexpectedly."
                    : $"'{Excerpt.Of(Current.Text)}' cannot start a statement.",
                    suggestion: Current.Kind switch
                    {
                        TokenKind.RightBrace => "There is no { for this } to close.",
                        TokenKind.Semicolon => "Remove the extra ;.",
                        _ => "A statement starts with a type, a name, or a word such as if, for or print."
                    });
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
        if (UnsupportedWords.TryGetValue(word, out var instead) &&
            Next.Kind is TokenKind.Identifier or TokenKind.LeftParen or TokenKind.LeftBrace)
        {
            throw Fail(DiagnosticCodes.NotSupported, $"'{word}' is not supported in CodeLens.",
                suggestion: instead);
        }

        // "String s" or "boolean[] b": two words, or a word and [], that can only be a declaration.
        if (MistypedTypes.TryGetValue(word, out var type) &&
            (Next.Kind == TokenKind.Identifier ||
             (Next.Kind == TokenKind.LeftBracket && Ahead(2).Kind == TokenKind.RightBracket)))
        {
            throw Fail(DiagnosticCodes.NotSupported, $"'{word}' is not a type in CodeLens.",
                suggestion: $"Write {type}, in small letters.");
        }

        if (word is "Console" or "System" && Next.Kind == TokenKind.Dot)
        {
            throw Fail(DiagnosticCodes.NotSupported, $"'{word}' is not supported in CodeLens.",
                suggestion: "Use print(value); to write, and name = readString(); to read.");
        }

        if (Next.Kind == TokenKind.LeftParen)
        {
            throw FunctionsNotSupported(Current);
        }
    }

    /// <summary>Explains a call, guessing what the student was reaching for from its name.</summary>
    private SyntaxErrorException FunctionsNotSupported(Token name)
    {
        var text = name.Text;
        if (text is "elif" or "elsif" or "elseif")
        {
            return Fail(DiagnosticCodes.NotSupported, $"'{text}' is not supported in CodeLens.",
                suggestion: "Write else if, with a space.");
        }

        var suggestion = text switch
        {
            "println" or "printf" or "puts" or "echo" or "WriteLine" => "Use print(value); to write a line.",
            "ReadLine" or "readLine" or "input" or "scanf" => "Read into a variable, for example: int n = readInt();",
            _ => Builtins.FirstOrDefault(known => known.Equals(text, StringComparison.OrdinalIgnoreCase)) is { } meant
                ? $"Did you mean {meant}? Capital letters matter."
                : NoFunctions
        };

        return Fail(DiagnosticCodes.NotSupported, "Functions are not supported in CodeLens.", suggestion: suggestion);
    }

    /// <summary>Reports do-while once and skips all of it, so its "while" is not reported again.</summary>
    private void SkipDoLoop()
    {
        _diagnostics.Report(DiagnosticCodes.NotSupported, "'do' loops are not supported in CodeLens.",
            Current.Span, UnsupportedWords["do"]);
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
            throw FunctionsNotSupported(name);
        }

        if (Current.Kind == TokenKind.LeftBracket)
        {
            throw Fail(DiagnosticCodes.NotSupported, "The brackets go after the type, not after the name.",
                suggestion: "For example: int[] a = new int[5];");
        }

        var initializer = Match(TokenKind.Equals) ? ParseInitializer() : null;

        if (Current.Kind == TokenKind.Comma)
        {
            throw Fail(DiagnosticCodes.NotSupported, "Declare one variable per statement.",
                suggestion: "Give each variable its own statement. The parts of a for header are separated by ;.");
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
            throw Fail(DiagnosticCodes.NotSupported, "Only one-dimensional arrays are supported.",
                suggestion: "Use one pair of brackets, for example: int[] a");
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

        throw Fail(DiagnosticCodes.ExpectedToken, "Expected a variable name here.",
            suggestion: "A name starts with a letter or _.");
    }

    private ValueSource ParseInitializer() => Current.Kind switch
    {
        TokenKind.NewKeyword => ParseNewArray(),
        TokenKind.LeftBrace => ParseArrayList(),
        TokenKind.LeftBracket => throw Fail(DiagnosticCodes.ExpectedExpression, "Expected a value here.",
            suggestion: "List the elements between { and }, for example { 1, 2 }."),
        _ => ParseInputOrExpression()
    };

    private NewArraySource ParseNewArray()
    {
        var keyword = Advance();
        if (Current.Kind is not (TokenKind.IntKeyword or TokenKind.DoubleKeyword or
            TokenKind.BoolKeyword or TokenKind.StringKeyword))
        {
            throw Fail(DiagnosticCodes.ExpectedToken, "Expected int, double, bool or string after 'new'.",
                suggestion: "For example: new int[5]");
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
        if (Current.Kind == TokenKind.Semicolon && Next.Kind == TokenKind.LeftBrace)
        {
            // The block is plainly there, so report the stray ';' and carry on with it.
            _diagnostics.Report(DiagnosticCodes.BracesRequired, "Braces are required here.", Current.Span,
                "Remove the ; before the {.");
            Advance();
        }

        if (Current.Kind != TokenKind.LeftBrace)
        {
            throw Fail(DiagnosticCodes.BracesRequired, "Braces are required here.",
                suggestion: AdviceForMissingBlock());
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

    private string AdviceForMissingBlock()
    {
        if (Current.Text == "then")
        {
            return "There is no 'then'. Write { directly after the ).";
        }

        return Current.Kind == TokenKind.LeftParen && Previous.Kind == TokenKind.ElseKeyword
            ? "To test another condition, write else if (...)."
            : "Put the body between { and }.";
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
