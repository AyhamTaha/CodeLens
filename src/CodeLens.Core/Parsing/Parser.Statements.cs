using CodeLens.Core.Diagnostics;
using CodeLens.Core.Lexing;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Parsing;

public sealed partial class Parser
{
    private const string UseSubsetTypes = "Declare variables with int, double, boolean, char or String.";
    private const string MethodExample =
        "Write methods in the class, outside main, for example: static int twice(int n) { return 2 * n; }";
    private const string NoExceptions = "There are no exceptions yet. Check values with if before using them.";

    /// <summary>Words that start something outside the subset, and what to do instead.</summary>
    private static readonly Dictionary<string, string> UnsupportedWords = new(StringComparer.Ordinal)
    {
        ["var"] = UseSubsetTypes,
        ["let"] = UseSubsetTypes,
        ["const"] = "Write final before the type, for example: final int N = 10;",

        ["float"] = "Use double for numbers with decimals.",
        ["long"] = "Use int, or double for larger numbers.",
        ["short"] = "Use int.",
        ["byte"] = "Use int.",

        ["private"] = MethodExample,
        ["protected"] = MethodExample,
        ["def"] = MethodExample,
        ["function"] = MethodExample,
        ["foreach"] = "Java writes this loop with for, for example: for (int x : numbers)",
        ["try"] = NoExceptions,
        ["throw"] = NoExceptions
    };

    /// <summary>Type names as other languages, or the wrong capital letter, would write them.</summary>
    private static readonly Dictionary<string, string> MistypedTypes = new(StringComparer.Ordinal)
    {
        ["string"] = "String",
        ["str"] = "String",
        ["bool"] = "boolean",
        ["Boolean"] = "boolean",
        ["Int"] = "int",
        ["Integer"] = "int",
        ["integer"] = "int",
        ["Double"] = "double",
        ["Char"] = "char",
        ["Character"] = "char"
    };

    private static bool IsTypeKeyword(TokenKind kind) => kind is
        TokenKind.IntKeyword or TokenKind.DoubleKeyword or TokenKind.BooleanKeyword or TokenKind.StringKeyword or
        TokenKind.CharKeyword;

    private static readonly string[] KnownWords = ["if", "while", "for"];

    private int _blockDepth;

    private Statement? ParseStatement()
    {
        switch (Current.Kind)
        {
            case var kind when IsTypeKeyword(kind):
                return EndWithSemicolon(ParseDeclaration());
            case TokenKind.FinalKeyword:
                return EndWithSemicolon(ParseFinalDeclaration());
            case TokenKind.IfKeyword:
                return ParseIf();
            case TokenKind.WhileKeyword:
                return ParseWhile();
            case TokenKind.DoKeyword:
                return ParseDoWhile();
            case TokenKind.ForKeyword:
                return ParseFor();
            case TokenKind.SwitchKeyword:
                return ParseSwitch();
            case TokenKind.CaseKeyword or TokenKind.DefaultKeyword:
                throw Fail(DiagnosticCodes.UnexpectedToken, $"'{Current.Text}' only belongs inside a switch.",
                    suggestion: "Put it between the braces of a switch.");
            case TokenKind.BreakKeyword:
                return EndWithSemicolon(new BreakStatement(Advance().Span));
            case TokenKind.ContinueKeyword:
                return EndWithSemicolon(new ContinueStatement(Advance().Span));
            case TokenKind.Identifier when Current.Text == "return":
                return EndWithSemicolon(ParseReturn());
            case TokenKind.Identifier when Current.Text == "System" && Next.Kind == TokenKind.Dot:
                return EndWithSemicolon(ParseOutput());
            case TokenKind.Identifier when Current.Text == "Scanner" && Next.Kind == TokenKind.Identifier:
                return EndWithSemicolon(ParseScanner());
            case TokenKind.Identifier when AtScannerStatement():
                return EndWithSemicolon(ParseScannerStatement());
            case TokenKind.Identifier:
                RejectUnsupportedStart();
                return EndWithSemicolon(Next.Kind == TokenKind.LeftParen ? ParseCallStatement() : ParseSimple());
            case TokenKind.PlusPlus or TokenKind.MinusMinus:
                return EndWithSemicolon(ParseSimple());
            case TokenKind.PublicKeyword or TokenKind.StaticKeyword or TokenKind.VoidKeyword:
                throw Fail(DiagnosticCodes.NotSupported, "A method cannot be declared inside another method.",
                    suggestion: MethodExample);
            case TokenKind.ClassKeyword or TokenKind.ImportKeyword:
                throw Fail(DiagnosticCodes.NotSupported, $"'{Current.Text}' cannot be used inside main.",
                    suggestion: Current.Kind == TokenKind.ImportKeyword
                        ? "Imports go above the class."
                        : "Your own classes are not supported.");
            case TokenKind.LeftBrace:
                throw Fail(DiagnosticCodes.NotSupported, "A block on its own is not supported.",
                    suggestion: "Blocks belong to if, else, while, do or for.");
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
                        _ => "A statement starts with a type, a name, or a word such as if, for or System."
                    });
        }
    }

    /// <summary>True at "name.nextLine(" and "name.close(", the two calls that may stand on their own.</summary>
    private bool AtScannerStatement() =>
        Next.Kind == TokenKind.Dot && Ahead(2).Text is "nextLine" or "close" && Ahead(3).Kind == TokenKind.LeftParen;

    private Statement ParseScannerStatement()
    {
        if (Ahead(2).Text == "nextLine")
        {
            var read = ParseInput();
            return new DiscardInputStatement(read, read.Span);
        }

        var scanner = Advance();
        Advance(); // the dot
        Advance(); // close
        Expect(TokenKind.LeftParen, "(");
        var close = Expect(TokenKind.RightParen, ")");
        return new CloseScannerStatement(scanner.Text, scanner.Span, scanner.Span.Through(close.Span));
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
            Next.Kind is TokenKind.Identifier or TokenKind.LeftParen or TokenKind.LeftBrace or
                TokenKind.IntKeyword or TokenKind.StringKeyword)
        {
            throw Fail(DiagnosticCodes.NotSupported, $"'{word}' is not supported in CodeLens.",
                suggestion: instead);
        }

        // "string s" or "bool[] b": two words, or a word and [], that can only be a declaration.
        if (MistypedTypes.TryGetValue(word, out var type) &&
            (Next.Kind == TokenKind.Identifier ||
             (Next.Kind == TokenKind.LeftBracket && Ahead(2).Kind == TokenKind.RightBracket)))
        {
            throw Fail(DiagnosticCodes.NotSupported, $"'{word}' is not a type in CodeLens.",
                suggestion: $"Write {type}.");
        }

        if (word == "Math" && Next.Kind == TokenKind.Dot)
        {
            throw Fail(DiagnosticCodes.NotAStatement, "This line works out a value and then throws it away.",
                suggestion: "Store the result, for example: double r = Math.sqrt(x);");
        }

        if (word == "Console" && Next.Kind == TokenKind.Dot)
        {
            throw Fail(DiagnosticCodes.NotSupported, "'Console' is C#, not Java.",
                suggestion: "Use System.out.println(value); to write.");
        }

    }

    private CallStatement ParseCallStatement()
    {
        var name = Current;
        var call = ParseCall();

        // "iff (x) {" or "elif (x) {" is a misspelled word, not a call.
        if (Current.Kind == TokenKind.LeftBrace)
        {
            throw MisspelledWord(name);
        }

        return new CallStatement(call, call.Span);
    }

    private SyntaxErrorException MisspelledWord(Token name)
    {
        var text = name.Text;
        if (text is "elif" or "elsif" or "elseif")
        {
            return Fail(DiagnosticCodes.NotSupported, $"'{text}' is not a Java word.", name.Span,
                "Write else if, with a space.");
        }

        var meant = KnownWords.FirstOrDefault(known => known.Equals(text, StringComparison.OrdinalIgnoreCase));
        return Fail(DiagnosticCodes.NotSupported, $"'{Excerpt.Of(text)}' cannot be followed by a block.", name.Span,
            meant is null ? MethodExample : $"Did you mean {meant}? Capital letters matter.");
    }

    private ReturnStatement ParseReturn()
    {
        var keyword = Advance();
        var value = Current.Kind == TokenKind.Semicolon ? null : ParseExpression();
        return new ReturnStatement(value, keyword.Span.Through(Previous.Span));
    }

    private DeclarationStatement ParseFinalDeclaration()
    {
        var keyword = Advance();
        if (!IsTypeKeyword(Current.Kind))
        {
            throw Fail(DiagnosticCodes.ExpectedToken, "Expected a type after 'final'.",
                suggestion: "For example: final int N = 10;");
        }

        var declaration = ParseDeclaration();
        if (declaration.Initializer is null)
        {
            throw Fail(DiagnosticCodes.NotSupported, "A final variable needs its value where it is declared.",
                declaration.NameSpan, $"For example: final {declaration.Type.Element.ToString().ToLowerInvariant()} " +
                    $"{declaration.Name} = ...;");
        }

        return declaration with { IsFinal = true, Span = keyword.Span.Through(declaration.Span) };
    }

    private DeclarationStatement ParseDeclaration()
    {
        var type = ParseType();
        var name = ExpectName();

        if (Current.Kind == TokenKind.LeftParen)
        {
            throw Fail(DiagnosticCodes.NotSupported, "A method cannot be declared inside another method.", name.Span,
                MethodExample);
        }

        if (Current.Kind == TokenKind.LeftBracket)
        {
            throw Fail(DiagnosticCodes.NotSupported, "Put the brackets after the type.",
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

    /// <summary>Scanner name = new Scanner(System.in)</summary>
    private ScannerStatement ParseScanner()
    {
        var keyword = Advance();
        var name = ExpectName();

        if (!_importsScanner)
        {
            _diagnostics.Report(DiagnosticCodes.ScannerMisuse, "Scanner has not been imported.", keyword.Span,
                "Add this line above the class: import java.util.Scanner;");
        }

        const string Example = "Write it exactly like this: Scanner input = new Scanner(System.in);";
        Expect(TokenKind.Equals, "=", Example);
        Expect(TokenKind.NewKeyword, "new", Example);
        ExpectWord("Scanner", Example);
        Expect(TokenKind.LeftParen, "(", Example);
        ExpectWord("System", Example);
        Expect(TokenKind.Dot, ".", Example);
        ExpectWord("in", Example);
        var close = Expect(TokenKind.RightParen, ")", Example);
        return new ScannerStatement(name.Text, name.Span, keyword.Span.Through(close.Span));
    }

    private Token ExpectWord(string word, string? suggestion = null)
    {
        if (Current.Kind is TokenKind.Identifier or TokenKind.StringKeyword && Current.Text == word)
        {
            return Advance();
        }

        throw Fail(DiagnosticCodes.ExpectedToken, $"Expected '{word}' here.", suggestion: suggestion);
    }

    private TypeSyntax ParseType()
    {
        var keyword = Advance();
        var element = ToScalarType(keyword.Kind);

        var rank = 0;
        var end = keyword.Span;
        while (Match(TokenKind.LeftBracket))
        {
            end = Expect(TokenKind.RightBracket, "]").Span;
            if (++rank == 2 && Current.Kind == TokenKind.LeftBracket)
            {
                throw TooManyDimensions();
            }
        }

        return new TypeSyntax(element, rank, keyword.Span.Through(end));
    }

    private SyntaxErrorException TooManyDimensions() => Fail(DiagnosticCodes.NotSupported,
        "Arrays with more than two dimensions are not supported.",
        suggestion: "Use at most two pairs of brackets, for example: int[][] grid");

    private static ScalarType ToScalarType(TokenKind kind) => kind switch
    {
        TokenKind.IntKeyword => ScalarType.Int,
        TokenKind.DoubleKeyword => ScalarType.Double,
        TokenKind.BooleanKeyword => ScalarType.Bool,
        TokenKind.CharKeyword => ScalarType.Char,
        _ => ScalarType.String
    };

    /// <summary>Java's other reserved words, and the class names the subset relies on.</summary>
    private static readonly HashSet<string> ReservedWords = new(StringComparer.Ordinal)
    {
        "abstract", "assert", "byte", "catch", "const", "enum", "extends", "finally",
        "float", "goto", "implements", "instanceof", "interface", "long", "native", "null", "package", "private",
        "protected", "return", "short", "strictfp", "super", "synchronized", "this", "throw", "throws",
        "transient", "try", "volatile", "Math", "Scanner", "System"
    };

    private Token ExpectName()
    {
        if (Current.Kind == TokenKind.Identifier && !ReservedWords.Contains(Current.Text))
        {
            return Advance();
        }

        if (Current.Kind == TokenKind.Identifier || Current.Kind is >= TokenKind.IntKeyword and <= TokenKind.ImportKeyword)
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
        if (!IsTypeKeyword(Current.Kind))
        {
            throw Fail(DiagnosticCodes.ExpectedToken, "Expected int, double, boolean, char or String after 'new'.",
                suggestion: "For example: new int[5]");
        }

        var element = ToScalarType(Advance().Kind);
        Expect(TokenKind.LeftBracket, "[");
        if (Current.Kind == TokenKind.RightBracket)
        {
            throw Fail(DiagnosticCodes.NotSupported, "Give the length inside the brackets.",
                suggestion: "To list the elements, write only { ... }, for example: int[] a = { 1, 2 };");
        }

        var length = ParseExpression();
        var close = Expect(TokenKind.RightBracket, "]");
        if (!Match(TokenKind.LeftBracket))
        {
            return new NewArraySource(element, length, keyword.Span.Through(close.Span));
        }

        if (Current.Kind == TokenKind.RightBracket)
        {
            throw Fail(DiagnosticCodes.NotSupported, "Give the length of the rows too.",
                suggestion: "For example: new int[3][4]. Rows of different lengths are written between braces.");
        }

        var rowLength = ParseExpression();
        close = Expect(TokenKind.RightBracket, "]");
        if (Current.Kind == TokenKind.LeftBracket)
        {
            throw TooManyDimensions();
        }

        return new NewArraySource(element, length, keyword.Span.Through(close.Span), rowLength);
    }

    /// <param name="isRow">True for a list inside a list, which may not contain another.</param>
    private ArrayListSource ParseArrayList(bool isRow = false)
    {
        var open = Advance();
        var elements = new List<ValueSource>();
        while (Current.Kind != TokenKind.RightBrace)
        {
            if (Current.Kind == TokenKind.LeftBrace)
            {
                elements.Add(isRow ? throw TooManyDimensions() : ParseArrayList(isRow: true));
            }
            else
            {
                elements.Add(ParseExpression());
            }

            // Java allows a comma after the last element.
            if (!Match(TokenKind.Comma))
            {
                break;
            }
        }

        var close = Expect(TokenKind.RightBrace, "}");
        return new ArrayListSource(elements, open.Span.Through(close.Span));
    }

    /// <summary>An assignment or ++/--, without the ';' so that for headers can use it too.</summary>
    private Statement ParseSimple()
    {
        if (Current.Kind is TokenKind.PlusPlus or TokenKind.MinusMinus)
        {
            // On a line of its own, ++x does the same as x++.
            var before = Advance();
            var counted = ParseTarget();
            return new IncrementStatement(counted, before.Kind == TokenKind.MinusMinus,
                before.Span.Through(counted.Span));
        }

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

        if (Current.Kind == TokenKind.Colon && Next.Kind == TokenKind.Equals)
        {
            throw Fail(DiagnosticCodes.NotSupported, "':=' is not a Java operator.", suggestion: "Use = to assign.");
        }

        if (op is null)
        {
            throw Fail(DiagnosticCodes.NotAStatement, "This line does not change or print anything.", target.Span,
                "Assign the result to a variable, or print it.");
        }

        Advance();
        var value = op != AssignmentOperator.Assign ? ParseExpression()
            : Current.Kind == TokenKind.NewKeyword ? ParseNewArray()
            : ParseInputOrExpression();
        return new AssignmentStatement(target, op.Value, value, target.Span.Through(Previous.Span));
    }

    private AssignmentTarget ParseTarget()
    {
        var name = ExpectName();
        if (Current.Kind == TokenKind.Dot)
        {
            throw MemberNotSupported(name);
        }

        if (!Match(TokenKind.LeftBracket))
        {
            return new AssignmentTarget(name.Text, null, name.Span);
        }

        var index = ParseExpression();
        var close = Expect(TokenKind.RightBracket, "]");
        var span = name.Span.Through(close.Span);
        if (!Match(TokenKind.LeftBracket))
        {
            return new AssignmentTarget(name.Text, index, span);
        }

        var row = new IndexExpression(name.Text, index, span);
        var place = ParseExpression();
        close = Expect(TokenKind.RightBracket, "]");
        if (Current.Kind == TokenKind.LeftBracket)
        {
            throw TooManyDimensions();
        }

        return new AssignmentTarget(name.Text, place, name.Span.Through(close.Span)) { Row = row };
    }

    /// <summary>A line such as input.nextLine(); or list.add(x); that only calls something.</summary>
    private SyntaxErrorException MemberNotSupported(Token name)
    {
        var member = Next.Text;
        var suggestion = member switch
        {
            "nextLine" or "close" => "Put it on a line of its own.",
            _ when StringMethods.ContainsKey(member) =>
                $"A String never changes. Keep the result, for example: String result = {name.Text}.{member}();",
            _ when member.StartsWith("next", StringComparison.Ordinal) =>
                $"Store what is read in a variable, or write {name.Text}.nextLine(); to skip the rest of the line.",
            _ => "Objects have no methods you can call here yet."
        };

        return Fail(DiagnosticCodes.NotSupported, $"A call to '{Excerpt.Of(member)}' on its own is not supported.",
            Next.Span, suggestion);
    }

    private OutputStatement ParseOutput()
    {
        const string Example = "To write, use System.out.println(value); or System.out.print(value);";
        var keyword = Advance();
        Expect(TokenKind.Dot, ".", Example);
        ExpectWord("out", Example);
        Expect(TokenKind.Dot, ".", Example);

        if (Current.Text is not ("println" or "print"))
        {
            throw Fail(DiagnosticCodes.NotSupported, $"'System.out.{Excerpt.Of(Current.Text)}' is not supported.",
                suggestion: Example);
        }

        var appendsNewLine = Advance().Text == "println";
        Expect(TokenKind.LeftParen, "(");
        var value = appendsNewLine && Current.Kind == TokenKind.RightParen ? null : ParseExpression();
        var close = Expect(TokenKind.RightParen, ")");
        return new OutputStatement(value, appendsNewLine, keyword.Span.Through(close.Span));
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

    private DoWhileStatement ParseDoWhile()
    {
        var keyword = Advance();
        var body = ParseBlock();
        Expect(TokenKind.WhileKeyword, "while", "A do loop ends with while (condition);");
        var condition = ParseCondition();
        var semicolon = Expect(TokenKind.Semicolon, ";", "Put ; after the while (...) of a do loop.");
        return new DoWhileStatement(body, condition, keyword.Span.Through(semicolon.Span));
    }

    private Statement ParseFor()
    {
        var keyword = Advance();
        Expect(TokenKind.LeftParen, "(");

        if (AtForEachVariable())
        {
            return ParseForEach(keyword);
        }

        if (Current.Kind == TokenKind.Identifier && Next.Kind == TokenKind.Identifier &&
            Ahead(2).Kind == TokenKind.Colon && UnsupportedWords.TryGetValue(Current.Text, out var instead))
        {
            throw Fail(DiagnosticCodes.NotSupported, $"'{Current.Text}' is not supported in CodeLens.",
                suggestion: instead);
        }

        if (Current.Kind == TokenKind.Identifier && Next.Kind == TokenKind.Colon)
        {
            throw ForEachShapeError();
        }

        Statement? initializer = Current.Kind switch
        {
            TokenKind.Semicolon => null,
            var kind when IsTypeKeyword(kind) => ParseDeclaration(),
            _ => ParseSimple()
        };
        if (Current.Kind == TokenKind.Colon)
        {
            throw ForEachShapeError();
        }

        Expect(TokenKind.Semicolon, ";");

        var condition = Current.Kind == TokenKind.Semicolon ? null : ParseExpression();
        Expect(TokenKind.Semicolon, ";");

        var update = Current.Kind == TokenKind.RightParen ? null : ParseSimple();
        Expect(TokenKind.RightParen, ")");

        var body = ParseBlock();
        return new ForStatement(initializer, condition, update, body, keyword.Span.Through(body.Span));
    }

    /// <summary>True at "int x :" and its variations, which only a for-each loop starts with.</summary>
    private bool AtForEachVariable()
    {
        var start = Current.Kind == TokenKind.FinalKeyword ? 1 : 0;
        if (!IsTypeKeyword(Ahead(start).Kind))
        {
            return false;
        }

        var name = start + 1;
        if (Ahead(name).Kind == TokenKind.LeftBracket && Ahead(name + 1).Kind == TokenKind.RightBracket)
        {
            name += 2;
        }

        return Ahead(name).Kind == TokenKind.Identifier && Ahead(name + 1).Kind == TokenKind.Colon;
    }

    private ForEachStatement ParseForEach(Token keyword)
    {
        var isFinal = Match(TokenKind.FinalKeyword);
        var type = ParseType();
        var name = ExpectName();
        Expect(TokenKind.Colon, ":");
        var source = ParseExpression();
        var close = Expect(TokenKind.RightParen, ")");
        var body = ParseBlock();
        return new ForEachStatement(type, name.Text, name.Span, source, body, keyword.Span.Through(close.Span),
            keyword.Span.Through(body.Span), isFinal);
    }

    private SyntaxErrorException ForEachShapeError() => Fail(DiagnosticCodes.ExpectedToken,
        "A for-each loop declares a new variable and gives it no value.",
        suggestion: "For example: for (int x : numbers)");
}
