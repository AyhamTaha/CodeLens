using System.Globalization;
using System.Text;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;

namespace CodeLens.Core.Lexing;

/// <summary>
/// Turns source text into tokens in a single left-to-right pass, O(n).
/// It never throws for bad input: it reports a diagnostic, emits a Bad token and carries on.
/// </summary>
public sealed class Lexer(string source, ExecutionLimits limits)
{
    private const int MaxNameLength = 64;

    private static readonly Dictionary<string, TokenKind> Keywords = new(StringComparer.Ordinal)
    {
        ["int"] = TokenKind.IntKeyword,
        ["double"] = TokenKind.DoubleKeyword,
        ["boolean"] = TokenKind.BooleanKeyword,
        ["String"] = TokenKind.StringKeyword,
        ["if"] = TokenKind.IfKeyword,
        ["else"] = TokenKind.ElseKeyword,
        ["for"] = TokenKind.ForKeyword,
        ["while"] = TokenKind.WhileKeyword,
        ["do"] = TokenKind.DoKeyword,
        ["break"] = TokenKind.BreakKeyword,
        ["continue"] = TokenKind.ContinueKeyword,
        ["true"] = TokenKind.TrueKeyword,
        ["false"] = TokenKind.FalseKeyword,
        ["new"] = TokenKind.NewKeyword,
        ["final"] = TokenKind.FinalKeyword,
        ["public"] = TokenKind.PublicKeyword,
        ["static"] = TokenKind.StaticKeyword,
        ["class"] = TokenKind.ClassKeyword,
        ["void"] = TokenKind.VoidKeyword,
        ["import"] = TokenKind.ImportKeyword
    };

    private readonly List<Token> _tokens = [];
    private readonly DiagnosticBag _diagnostics = new();
    private int _position;
    private int _line = 1;
    private int _lineStart;

    private bool AtEnd => _position >= source.Length;

    private char Current => Peek(0);

    private LexResult? _result;

    public LexResult Lex() => _result ??= Scan();

    private LexResult Scan()
    {
        if (source.Length > limits.MaxSourceLength)
        {
            var start = new SourceSpan(1, 1, 0);
            _diagnostics.Report(DiagnosticCodes.SourceTooLong,
                string.Create(CultureInfo.InvariantCulture,
                    $"The program is longer than {limits.MaxSourceLength:N0} characters."), start,
                "Shorten the program.");
            return new LexResult([new Token(TokenKind.EndOfFile, string.Empty, start)], _diagnostics.ToSortedList());
        }

        while (true)
        {
            SkipTrivia();
            if (AtEnd)
            {
                break;
            }

            ReadToken();
        }

        _tokens.Add(new Token(TokenKind.EndOfFile, string.Empty, SpanFrom(_position)));
        return new LexResult(_tokens.ToList(), _diagnostics.ToSortedList());
    }

    private char Peek(int distance) =>
        _position + distance < source.Length ? source[_position + distance] : '\0';

    private static bool IsLineBreak(char c) => c is '\n' or '\r';

    private static bool IsNameStart(char c) => char.IsAsciiLetter(c) || c == '_';

    private static bool IsNamePart(char c) => char.IsAsciiLetterOrDigit(c) || c == '_';

    /// <summary>Span from <paramref name="start"/> to the current position, on the current line.</summary>
    private SourceSpan SpanFrom(int start) =>
        new(_line, start - _lineStart + 1, _position - start, start);

    private void ConsumeLineBreak()
    {
        if (Current == '\r' && Peek(1) == '\n')
        {
            _position++;
        }

        _position++;
        _line++;
        _lineStart = _position;
    }

    private void SkipTrivia()
    {
        while (!AtEnd)
        {
            if (IsLineBreak(Current))
            {
                ConsumeLineBreak();
            }
            else if (char.IsWhiteSpace(Current))
            {
                _position++;
            }
            else if (Current == '/' && Peek(1) == '/')
            {
                while (!AtEnd && !IsLineBreak(Current))
                {
                    _position++;
                }
            }
            else if (Current == '/' && Peek(1) == '*')
            {
                SkipBlockComment();
            }
            else
            {
                return;
            }
        }
    }

    private void SkipBlockComment()
    {
        var openingSpan = new SourceSpan(_line, _position - _lineStart + 1, 2, _position);
        _position += 2;

        while (!AtEnd)
        {
            if (Current == '*' && Peek(1) == '/')
            {
                _position += 2;
                return;
            }

            if (IsLineBreak(Current))
            {
                ConsumeLineBreak();
            }
            else
            {
                _position++;
            }
        }

        _diagnostics.Report(DiagnosticCodes.UnterminatedComment, "This comment is never closed.", openingSpan,
            "Add */ where the comment ends.");
    }

    private void ReadToken()
    {
        if (IsNameStart(Current))
        {
            ReadWord();
        }
        else if (char.IsAsciiDigit(Current) || (Current == '.' && char.IsAsciiDigit(Peek(1))))
        {
            ReadNumber();
        }
        else if (Current == '"')
        {
            ReadString();
        }
        else if (Current == '\'')
        {
            ReadCharacterLiteral();
        }
        else
        {
            ReadSymbol();
        }
    }

    private void Add(TokenKind kind, int start) =>
        _tokens.Add(new Token(kind, source[start.._position], SpanFrom(start)));

    private void AddBad(int start, string code, string message, string? suggestion = null)
    {
        _diagnostics.Report(code, message, SpanFrom(start), suggestion);
        Add(TokenKind.Bad, start);
    }

    private void ReadWord()
    {
        var start = _position;
        while (IsNamePart(Current))
        {
            _position++;
        }

        var word = source[start.._position];
        if (word.Length > MaxNameLength)
        {
            _diagnostics.Report(DiagnosticCodes.NameTooLong,
                $"Names can be at most {MaxNameLength} characters long.", SpanFrom(start), "Use a shorter name.");
        }

        Add(Keywords.GetValueOrDefault(word, TokenKind.Identifier), start);
    }

    private void ReadNumber()
    {
        var start = _position;
        var startsWithDot = Current == '.';
        var isDouble = false;

        if (startsWithDot)
        {
            _position++;
        }

        SkipDigits();

        var endsWithDot = false;
        if (!startsWithDot && Current == '.')
        {
            _position++;
            if (char.IsAsciiDigit(Current))
            {
                isDouble = true;
                SkipDigits();
            }
            else
            {
                endsWithDot = true;
            }
        }

        var hasLetters = IsNamePart(Current);
        while (IsNamePart(Current))
        {
            _position++;
        }

        var text = source[start.._position];

        // In Java a leading 0 makes a whole number octal: 010 is eight. Refused rather than misread.
        if (!isDouble && !startsWithDot && !endsWithDot && !hasLetters && text.Length > 1 && text[0] == '0')
        {
            AddBad(start, DiagnosticCodes.InvalidNumber, $"'{Excerpt.Of(text)}' starts with 0.",
                "Remove the leading 0. In Java it would mean a number written in base 8.");
        }
        else if (startsWithDot || endsWithDot)
        {
            AddBad(start, DiagnosticCodes.InvalidNumber, $"'{Excerpt.Of(text)}' is not a valid number.",
                "Write digits on both sides of the dot, for example 0.5 or 3.0.");
        }
        else if (hasLetters)
        {
            AddBad(start, DiagnosticCodes.InvalidNumber, $"'{Excerpt.Of(text)}' is not a valid number or name.",
                "Names cannot start with a digit.");
        }
        else if (!FitsNumberRange(text, isDouble))
        {
            AddBad(start, DiagnosticCodes.InvalidNumber, "This number is too large.", "Use a smaller number.");
        }
        else
        {
            Add(isDouble ? TokenKind.DoubleLiteral : TokenKind.IntLiteral, start);
        }
    }

    private static bool FitsNumberRange(string text, bool isDouble) => isDouble
        ? double.TryParse(text, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number)
        : long.TryParse(text, CultureInfo.InvariantCulture, out _);

    private void SkipDigits()
    {
        while (char.IsAsciiDigit(Current))
        {
            _position++;
        }
    }

    private void ReadString()
    {
        var start = _position;
        var value = new StringBuilder();
        var valid = true;
        _position++;

        while (!AtEnd && !IsLineBreak(Current) && Current != '"')
        {
            if (Current != '\\')
            {
                value.Append(Current);
                _position++;
                continue;
            }

            var escape = Peek(1);
            if (_position + 1 >= source.Length || IsLineBreak(escape))
            {
                _position++;
                break;
            }

            char? replacement = escape switch
            {
                'n' => '\n',
                't' => '\t',
                '"' => '"',
                '\'' => '\'',
                '\\' => '\\',
                _ => null
            };

            if (replacement is null)
            {
                valid = false;
                var span = new SourceSpan(_line, _position - _lineStart + 1, 2, _position);
                _diagnostics.Report(DiagnosticCodes.UnknownEscape, $"'\\{escape}' is not a known escape.", span,
                    "Use \\n, \\t, \\\" or \\\\.");
            }
            else
            {
                value.Append(replacement.Value);
            }

            _position += 2;
        }

        if (Current != '"')
        {
            AddBad(start, DiagnosticCodes.UnterminatedString, "This text is missing its closing quote.",
                "Add \" before the end of the line.");
            return;
        }

        _position++;

        if (value.Length > limits.MaxStringLength)
        {
            _diagnostics.Report(DiagnosticCodes.StringTooLong,
                string.Create(CultureInfo.InvariantCulture,
                    $"Text can be at most {limits.MaxStringLength:N0} characters long."), SpanFrom(start),
                "Use shorter text.");
        }

        _tokens.Add(new Token(valid ? TokenKind.StringLiteral : TokenKind.Bad, value.ToString(), SpanFrom(start)));
    }

    private void ReadCharacterLiteral()
    {
        var start = _position;
        _position++;
        while (!AtEnd && !IsLineBreak(Current) && Current != '\'')
        {
            _position++;
        }

        if (Current == '\'')
        {
            _position++;
        }

        AddBad(start, DiagnosticCodes.CharacterLiteral, "Single characters (char) are not supported yet.",
            "Use double quotes to write text.");
    }

    private void ReadSymbol()
    {
        var start = _position;
        var (kind, length) = (Current, Peek(1)) switch
        {
            ('+', '=') => (TokenKind.PlusEquals, 2),
            ('+', '+') => (TokenKind.PlusPlus, 2),
            ('-', '=') => (TokenKind.MinusEquals, 2),
            ('-', '-') => (TokenKind.MinusMinus, 2),
            ('*', '=') => (TokenKind.StarEquals, 2),
            ('/', '=') => (TokenKind.SlashEquals, 2),
            ('%', '=') => (TokenKind.PercentEquals, 2),
            ('=', '=') => (TokenKind.EqualsEquals, 2),
            ('!', '=') => (TokenKind.BangEquals, 2),
            ('<', '=') => (TokenKind.LessEquals, 2),
            ('>', '=') => (TokenKind.GreaterEquals, 2),
            ('&', '&') => (TokenKind.AmpersandAmpersand, 2),
            ('|', '|') => (TokenKind.PipePipe, 2),
            ('(', _) => (TokenKind.LeftParen, 1),
            (')', _) => (TokenKind.RightParen, 1),
            ('{', _) => (TokenKind.LeftBrace, 1),
            ('}', _) => (TokenKind.RightBrace, 1),
            ('[', _) => (TokenKind.LeftBracket, 1),
            (']', _) => (TokenKind.RightBracket, 1),
            (';', _) => (TokenKind.Semicolon, 1),
            (',', _) => (TokenKind.Comma, 1),
            ('.', _) => (TokenKind.Dot, 1),
            ('=', _) => (TokenKind.Equals, 1),
            ('+', _) => (TokenKind.Plus, 1),
            ('-', _) => (TokenKind.Minus, 1),
            ('*', _) => (TokenKind.Star, 1),
            ('/', _) => (TokenKind.Slash, 1),
            ('%', _) => (TokenKind.Percent, 1),
            ('!', _) => (TokenKind.Bang, 1),
            ('<', _) => (TokenKind.Less, 1),
            ('>', _) => (TokenKind.Greater, 1),
            _ => (TokenKind.Bad, char.IsSurrogatePair(Current, Peek(1)) ? 2 : 1)
        };

        _position += length;

        if (kind != TokenKind.Bad)
        {
            Add(kind, start);
            return;
        }

        var text = source[start.._position];
        var suggestion = text switch
        {
            "&" => "Use && for 'and'.",
            "|" => "Use || for 'or'.",
            "?" => "The ?: operator is not supported yet. Use if and else.",
            "^" => "There is no power operator. Multiply instead, for example x * x.",
            ":" when Current == '=' => "Use = to assign.",
            ":" => "A for-each loop is not supported yet. Count with an index: for (int i = 0; i < a.length; i++).",
            _ => "Remove this character."
        };
        AddBad(start, DiagnosticCodes.UnexpectedCharacter, $"'{text}' cannot be used here.", suggestion);
    }
}
