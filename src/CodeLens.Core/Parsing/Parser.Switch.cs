using CodeLens.Core.Diagnostics;
using CodeLens.Core.Lexing;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Parsing;

/// <summary>switch with case, default and break. Newer forms, such as "case 1 -&gt;", are refused.</summary>
public sealed partial class Parser
{
    private const string ArrowAdvice = "Write case 1: and end the case with break;";

    private SwitchStatement ParseSwitch()
    {
        var keyword = Advance();
        Expect(TokenKind.LeftParen, "(");
        var selector = ParseExpression();
        Expect(TokenKind.RightParen, ")");

        var open = Expect(TokenKind.LeftBrace, "{", "Put the cases between { and }.");
        CheckDepth(++_blockDepth, open.Span);
        try
        {
            var sections = new List<SwitchSection>();
            while (Current.Kind is not (TokenKind.RightBrace or TokenKind.EndOfFile))
            {
                sections.Add(ParseSwitchSection());
            }

            var close = Expect(TokenKind.RightBrace, "}", "Every { needs a matching }.");
            return new SwitchStatement(selector, sections, keyword.Span.Through(close.Span));
        }
        finally
        {
            _blockDepth--;
        }
    }

    private bool AtSwitchLabel() => Current.Kind is TokenKind.CaseKeyword or TokenKind.DefaultKeyword;

    /// <summary>One or more labels, and the statements up to the next label.</summary>
    private SwitchSection ParseSwitchSection()
    {
        if (!AtSwitchLabel())
        {
            throw Fail(DiagnosticCodes.ExpectedToken, "Expected 'case' or 'default' here.",
                suggestion: "Every statement in a switch comes after a label, for example case 1:");
        }

        var labels = new List<SwitchLabel>();
        while (AtSwitchLabel())
        {
            labels.Add(ParseSwitchLabel());
        }

        var statements = new List<Statement>();
        while (!AtSwitchLabel() && Current.Kind is not (TokenKind.RightBrace or TokenKind.EndOfFile))
        {
            ParseStatementInto(statements);
        }

        return new SwitchSection(labels, statements);
    }

    private SwitchLabel ParseSwitchLabel()
    {
        var keyword = Advance();
        var value = keyword.Kind == TokenKind.CaseKeyword ? ParseExpression() : null;

        if (Current.Kind == TokenKind.Arrow)
        {
            throw Fail(DiagnosticCodes.NotSupported, "The arrow form of switch is not supported.",
                suggestion: ArrowAdvice);
        }

        if (Current.Kind == TokenKind.Comma)
        {
            throw Fail(DiagnosticCodes.NotSupported, "Give each case one value.",
                suggestion: "Write the labels one after the other: case 1: case 2:");
        }

        var colon = Expect(TokenKind.Colon, ":", "A label ends with :");
        return new SwitchLabel(value, keyword.Span.Through(colon.Span));
    }
}
