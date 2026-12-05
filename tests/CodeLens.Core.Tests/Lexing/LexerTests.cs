using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Lexing;

namespace CodeLens.Core.Tests.Lexing;

public sealed class LexerTests
{
    private static LexResult Lex(string source, ExecutionLimits? limits = null) =>
        new Lexer(source, limits ?? ExecutionLimits.Default).Lex();

    private static TokenKind[] Kinds(string source) =>
        Lex(source).Tokens.Select(token => token.Kind).ToArray();

    [Fact]
    public void Lex_EmptySource_ReturnsOnlyEndOfFile()
    {
        var result = Lex(string.Empty);

        Assert.Equal(TokenKind.EndOfFile, Assert.Single(result.Tokens).Kind);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Lex_CalledTwice_ReturnsTheSameResult()
    {
        var lexer = new Lexer("x @", ExecutionLimits.Default);

        Assert.Same(lexer.Lex(), lexer.Lex());
    }

    [Fact]
    public void Lex_Declaration_ProducesExpectedKinds()
    {
        Assert.Equal(
            [TokenKind.IntKeyword, TokenKind.Identifier, TokenKind.Equals, TokenKind.IntLiteral,
             TokenKind.Semicolon, TokenKind.EndOfFile],
            Kinds("int total = 42;"));
    }

    [Theory]
    [InlineData("int", TokenKind.IntKeyword)]
    [InlineData("double", TokenKind.DoubleKeyword)]
    [InlineData("boolean", TokenKind.BooleanKeyword)]
    [InlineData("String", TokenKind.StringKeyword)]
    [InlineData("if", TokenKind.IfKeyword)]
    [InlineData("else", TokenKind.ElseKeyword)]
    [InlineData("for", TokenKind.ForKeyword)]
    [InlineData("while", TokenKind.WhileKeyword)]
    [InlineData("break", TokenKind.BreakKeyword)]
    [InlineData("continue", TokenKind.ContinueKeyword)]
    [InlineData("true", TokenKind.TrueKeyword)]
    [InlineData("false", TokenKind.FalseKeyword)]
    [InlineData("new", TokenKind.NewKeyword)]
    [InlineData("do", TokenKind.DoKeyword)]
    [InlineData("final", TokenKind.FinalKeyword)]
    [InlineData("public", TokenKind.PublicKeyword)]
    [InlineData("static", TokenKind.StaticKeyword)]
    [InlineData("class", TokenKind.ClassKeyword)]
    [InlineData("void", TokenKind.VoidKeyword)]
    [InlineData("import", TokenKind.ImportKeyword)]
    [InlineData("System", TokenKind.Identifier)]
    [InlineData("Scanner", TokenKind.Identifier)]
    [InlineData("bool", TokenKind.Identifier)]
    [InlineData("string", TokenKind.Identifier)]
    [InlineData("Int", TokenKind.Identifier)]
    [InlineData("iff", TokenKind.Identifier)]
    [InlineData("_x1", TokenKind.Identifier)]
    public void Lex_Word_IsClassified(string word, TokenKind expected)
    {
        Assert.Equal([expected, TokenKind.EndOfFile], Kinds(word));
    }

    [Theory]
    [InlineData("(", TokenKind.LeftParen)]
    [InlineData(")", TokenKind.RightParen)]
    [InlineData("{", TokenKind.LeftBrace)]
    [InlineData("}", TokenKind.RightBrace)]
    [InlineData("[", TokenKind.LeftBracket)]
    [InlineData("]", TokenKind.RightBracket)]
    [InlineData(";", TokenKind.Semicolon)]
    [InlineData(",", TokenKind.Comma)]
    [InlineData(".", TokenKind.Dot)]
    [InlineData("=", TokenKind.Equals)]
    [InlineData("+=", TokenKind.PlusEquals)]
    [InlineData("-=", TokenKind.MinusEquals)]
    [InlineData("*=", TokenKind.StarEquals)]
    [InlineData("/=", TokenKind.SlashEquals)]
    [InlineData("%=", TokenKind.PercentEquals)]
    [InlineData("++", TokenKind.PlusPlus)]
    [InlineData("--", TokenKind.MinusMinus)]
    [InlineData("+", TokenKind.Plus)]
    [InlineData("-", TokenKind.Minus)]
    [InlineData("*", TokenKind.Star)]
    [InlineData("/", TokenKind.Slash)]
    [InlineData("%", TokenKind.Percent)]
    [InlineData("!", TokenKind.Bang)]
    [InlineData("==", TokenKind.EqualsEquals)]
    [InlineData("!=", TokenKind.BangEquals)]
    [InlineData("<", TokenKind.Less)]
    [InlineData("<=", TokenKind.LessEquals)]
    [InlineData(">", TokenKind.Greater)]
    [InlineData(">=", TokenKind.GreaterEquals)]
    [InlineData("&&", TokenKind.AmpersandAmpersand)]
    [InlineData("||", TokenKind.PipePipe)]
    public void Lex_Symbol_IsClassified(string symbol, TokenKind expected)
    {
        Assert.Equal([expected, TokenKind.EndOfFile], Kinds(symbol));
    }

    [Fact]
    public void Lex_Comments_AreSkipped()
    {
        Assert.Equal(
            [TokenKind.Identifier, TokenKind.Identifier, TokenKind.EndOfFile],
            Kinds("a // one ; {\n/* two\n lines */ b // end"));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("\r")]
    public void Lex_LineEndings_TrackPositions(string newline)
    {
        var token = Lex($"a;{newline}  bc").Tokens[2];

        Assert.Equal((2, 3, 2), (token.Span.Line, token.Span.Column, token.Span.Length));
    }

    [Fact]
    public void Lex_NumberLiterals_KeepTheirText()
    {
        var tokens = Lex("7 3.25").Tokens;

        Assert.Equal((TokenKind.IntLiteral, "7"), (tokens[0].Kind, tokens[0].Text));
        Assert.Equal((TokenKind.DoubleLiteral, "3.25"), (tokens[1].Kind, tokens[1].Text));
    }

    [Fact]
    public void Lex_StringWithEscapes_ProducesUnescapedText()
    {
        var token = Lex("""
            "a\n\t\"b\\"
            """).Tokens[0];

        Assert.Equal(TokenKind.StringLiteral, token.Kind);
        Assert.Equal("a\n\t\"b\\", token.Text);
        Assert.Equal(12, token.Span.Length);
    }

    [Theory]
    [InlineData("\"abc", "CL1002")]
    [InlineData("\"abc\nint", "CL1002")]
    [InlineData("\"abc\\", "CL1002")]
    [InlineData("\"a\\qb\"", "CL1003")]
    [InlineData("/* never closed", "CL1004")]
    [InlineData("@", "CL1001")]
    [InlineData("é", "CL1001")]

    [InlineData("a & b", "CL1001")]
    [InlineData("a | b", "CL1001")]
    [InlineData("'xy'", "CL1007")]
    [InlineData("1e999", "CL1005")]
    [InlineData("1e-999", "CL1005")]
    [InlineData("1e+", "CL1005")]
    [InlineData("3.", "CL1005")]
    [InlineData(".5", "CL1005")]
    [InlineData("12abc", "CL1005")]
    [InlineData("99999999999999999999", "CL1005") ]
    public void Lex_InvalidInput_ReportsDiagnostic(string source, string code)
    {
        var diagnostic = Assert.Single(Lex(source).Diagnostics);

        Assert.Equal(code, diagnostic.Code);
    }

    [Fact]
    public void Lex_BadCharacter_ContinuesWithTheRestOfTheLine()
    {
        Assert.Equal(
            [TokenKind.Identifier, TokenKind.Bad, TokenKind.Identifier, TokenKind.EndOfFile],
            Kinds("a @ b"));
    }

    [Fact]
    public void Lex_IdentifierLongerThanLimit_ReportsDiagnostic()
    {
        Assert.Empty(Lex(new string('a', 64)).Diagnostics);
        Assert.Equal(DiagnosticCodes.NameTooLong, Assert.Single(Lex(new string('a', 65)).Diagnostics).Code);
    }

    [Fact]
    public void Lex_SourceLongerThanLimit_StopsImmediately()
    {
        var result = Lex("int x = 1;", new ExecutionLimits { MaxSourceLength = 5 });

        Assert.Equal(DiagnosticCodes.SourceTooLong, Assert.Single(result.Diagnostics).Code);
        Assert.Equal(TokenKind.EndOfFile, Assert.Single(result.Tokens).Kind);
    }

    [Fact]
    public void Lex_StringLongerThanLimit_ReportsDiagnostic()
    {
        var result = Lex("\"abcd\"", new ExecutionLimits { MaxStringLength = 3 });

        Assert.Equal(DiagnosticCodes.StringTooLong, Assert.Single(result.Diagnostics).Code);
    }

    [Fact]
    public void Lex_ManyBadCharacters_CapsTheDiagnostics()
    {
        Assert.Equal(DiagnosticBag.Capacity, Lex(new string('@', 500)).Diagnostics.Count);
    }
}
