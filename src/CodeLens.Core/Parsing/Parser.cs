using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Lexing;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Parsing;

/// <summary>
/// Recursive descent parser with one method per grammar rule, for the Java subset of
/// docs/JAVA_SPECIFICATION.md. Runs in O(n).
/// This file holds token handling and error recovery.
/// </summary>
public sealed partial class Parser
{
    private readonly IReadOnlyList<Token> _tokens;
    private readonly ExecutionLimits _limits;
    private readonly DiagnosticBag _diagnostics = new();
    private int _position;

    private Parser(IReadOnlyList<Token> tokens, ExecutionLimits limits)
    {
        _tokens = tokens;
        _limits = limits;
    }

    private Token Current => _tokens[_position];

    private Token Next => _tokens[Math.Min(_position + 1, _tokens.Count - 1)];

    private Token Previous => _tokens[Math.Max(_position - 1, 0)];

    private Token Ahead(int distance) => _tokens[Math.Min(_position + distance, _tokens.Count - 1)];

    public static ParseResult Parse(string source, ExecutionLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        limits ??= ExecutionLimits.Default;

        var lexed = new Lexer(source, limits).Lex();
        var parser = new Parser(lexed.Tokens, limits);
        foreach (var diagnostic in lexed.Diagnostics)
        {
            parser._diagnostics.Add(diagnostic);
        }

        // A program that is too long was never split into tokens, and an unclosed comment swallows
        // the closing braces. Parsing either would only add messages that follow from the first.
        var unreadable = lexed.Diagnostics.Any(d =>
            d.Code is DiagnosticCodes.SourceTooLong or DiagnosticCodes.UnterminatedComment);
        var program = unreadable ? new ProgramSyntax([]) : parser.ParseProgram();
        return new ParseResult(program, parser._diagnostics.ToSortedList());
    }

    /// <summary>Parses one statement. After a mistake, skips to a safe place so later ones are still checked.</summary>
    private void ParseStatementInto(List<Statement> statements)
    {
        var start = _position;
        try
        {
            if (ParseStatement() is { } statement)
            {
                statements.Add(statement);
            }
        }
        catch (SyntaxErrorException)
        {
            Synchronize(start);
        }
    }

    private Token Advance()
    {
        var token = Current;
        if (token.Kind != TokenKind.EndOfFile)
        {
            _position++;
        }

        return token;
    }

    private bool Match(TokenKind kind)
    {
        if (Current.Kind != kind)
        {
            return false;
        }

        Advance();
        return true;
    }

    private Token Expect(TokenKind kind, string symbol, string? suggestion = null)
    {
        if (Current.Kind == kind)
        {
            return Advance();
        }

        // A missing ';' belongs to the end of the line that forgot it, not to the next token.
        var span = kind == TokenKind.Semicolon
            ? new SourceSpan(Previous.Span.Line, Previous.Span.Column + Previous.Span.Length, 0,
                Previous.Span.Offset + Previous.Span.Length)
            : Current.Span;
        throw Fail(DiagnosticCodes.ExpectedToken, $"Expected '{symbol}' here.", span,
            suggestion ?? AdviceForMissing(kind));
    }

    private string AdviceForMissing(TokenKind kind) => kind switch
    {
        TokenKind.Semicolon => "End the statement with ;.",
        TokenKind.RightParen when Current.Text == "and" => "Write && for 'and'.",
        TokenKind.RightParen when Current.Text == "or" => "Write || for 'or'.",
        TokenKind.RightParen when Previous.Text == "not" => "Write ! for not.",
        TokenKind.RightParen => "Check that every ( has a matching ).",
        TokenKind.LeftParen => "Put it in parentheses, for example: if (x > 0).",
        TokenKind.LeftBracket => "Give the length in brackets, for example: new int[5].",
        TokenKind.RightBracket => "Every [ needs a matching ].",
        _ => "Every { needs a matching }."
    };

    private SyntaxErrorException Fail(string code, string message, SourceSpan? span = null, string? suggestion = null)
    {
        // The lexer has already explained a Bad token.
        if (Current.Kind != TokenKind.Bad)
        {
            _diagnostics.Report(code, message, span ?? Current.Span, suggestion);
        }

        return new SyntaxErrorException();
    }

    private void CheckDepth(int depth, SourceSpan span)
    {
        if (depth <= _limits.MaxNestingDepth)
        {
            return;
        }

        _diagnostics.Report(DiagnosticCodes.NestingTooDeep,
            $"This is nested more than {_limits.MaxNestingDepth} levels deep.", span,
            "Split it into smaller statements.");
        throw new NestingLimitException();
    }

    private static bool CanStartStatement(TokenKind kind) => kind is
        TokenKind.Identifier or TokenKind.IntKeyword or TokenKind.CharKeyword or TokenKind.DoubleKeyword or
        TokenKind.BooleanKeyword or TokenKind.StringKeyword or TokenKind.IfKeyword or TokenKind.ForKeyword or TokenKind.WhileKeyword or
        TokenKind.DoKeyword or TokenKind.BreakKeyword or TokenKind.ContinueKeyword or TokenKind.FinalKeyword or
        TokenKind.SwitchKeyword or TokenKind.CaseKeyword or TokenKind.DefaultKeyword;

    /// <summary>
    /// Skips the rest of a broken statement: up to its ';', past a block it opened, up to the
    /// enclosing '}', or up to a new line that looks like the next statement.
    /// </summary>
    private void Synchronize(int statementStart)
    {
        var depth = 0;
        for (var i = statementStart; i < _position; i++)
        {
            depth += _tokens[i].Kind switch
            {
                TokenKind.LeftBrace => 1,
                TokenKind.RightBrace when depth > 0 => -1,
                _ => 0
            };
        }

        if (_position == statementStart)
        {
            depth = Current.Kind == TokenKind.LeftBrace ? 1 : 0;
            Advance();
        }

        while (Current.Kind != TokenKind.EndOfFile)
        {
            if (depth == 0)
            {
                var startsNewLine = Current.Span.Line > Previous.Span.Line;
                if (Current.Kind == TokenKind.RightBrace || (startsNewLine && CanStartStatement(Current.Kind)))
                {
                    return;
                }

                if (Match(TokenKind.Semicolon))
                {
                    return;
                }
            }

            var kind = Advance().Kind;
            if (kind == TokenKind.LeftBrace)
            {
                depth++;
            }
            else if (kind == TokenKind.RightBrace && --depth == 0)
            {
                Match(TokenKind.Semicolon);
                return;
            }
        }
    }

    /// <summary>Unwinds to the nearest statement. The mistake is already in the diagnostics.</summary>
    private sealed class SyntaxErrorException : Exception;

    private sealed class NestingLimitException : Exception;
}
