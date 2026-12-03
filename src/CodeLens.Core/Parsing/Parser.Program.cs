using CodeLens.Core.Diagnostics;
using CodeLens.Core.Lexing;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Parsing;

/// <summary>The shape around the statements: an optional import, one class, and its main method.</summary>
public sealed partial class Parser
{
    private const string ShapeAdvice =
        "Start with: public class Main { public static void main(String[] args) { ... } }";

    private bool _importsScanner;

    private ProgramSyntax ParseProgram()
    {
        var statements = new List<Statement>();
        try
        {
            ParseHeader();
            while (Current.Kind is not (TokenKind.RightBrace or TokenKind.EndOfFile))
            {
                ParseStatementInto(statements);
            }

            ParseFooter();
        }
        catch (SyntaxErrorException)
        {
            // The shape is wrong, and the mistake is reported. Statements cannot be placed.
        }
        catch (NestingLimitException)
        {
            // Already reported. Going on would only produce follow-up errors.
        }

        return new ProgramSyntax(statements);
    }

    /// <summary>Everything up to the first statement of main.</summary>
    private void ParseHeader()
    {
        while (Current.Kind == TokenKind.ImportKeyword)
        {
            ParseImport();
        }

        Match(TokenKind.PublicKeyword);
        ExpectShape(TokenKind.ClassKeyword);
        ExpectShapeName();
        ExpectShape(TokenKind.LeftBrace);

        // "public static" in either order.
        var isPublic = false;
        var isStatic = false;
        while (Current.Kind is TokenKind.PublicKeyword or TokenKind.StaticKeyword)
        {
            isPublic |= Current.Kind == TokenKind.PublicKeyword;
            isStatic |= Advance().Kind == TokenKind.StaticKeyword;
        }

        if (!isPublic || !isStatic)
        {
            throw ShapeError();
        }

        ExpectShape(TokenKind.VoidKeyword);
        if (Current.Text != "main")
        {
            throw Fail(DiagnosticCodes.NotSupported, "Only the main method is supported for now.",
                suggestion: LaterMethods);
        }

        Advance();
        ExpectShape(TokenKind.LeftParen);
        if (Current.Text != "String")
        {
            throw ShapeError();
        }

        Advance();
        var bracketsAfterType = Match(TokenKind.LeftBracket);
        if (bracketsAfterType)
        {
            ExpectShape(TokenKind.RightBracket);
        }

        ExpectShapeName();
        if (!bracketsAfterType)
        {
            ExpectShape(TokenKind.LeftBracket);
            ExpectShape(TokenKind.RightBracket);
        }

        ExpectShape(TokenKind.RightParen);
        ExpectShape(TokenKind.LeftBrace);
    }

    private void ParseImport()
    {
        var keyword = Advance();
        var path = new List<string>();
        while (Current.Kind is not (TokenKind.Semicolon or TokenKind.EndOfFile) &&
               Current.Span.Line == keyword.Span.Line)
        {
            path.Add(Advance().Text);
        }

        if (string.Concat(path) is "java.util.Scanner" or "java.util.*")
        {
            _importsScanner = true;
        }
        else
        {
            _diagnostics.Report(DiagnosticCodes.NotSupported, "Only Scanner can be imported.", keyword.Span,
                "Write: import java.util.Scanner;");
        }

        Expect(TokenKind.Semicolon, ";");
    }

    /// <summary>The closing braces of main and of the class.</summary>
    private void ParseFooter()
    {
        Expect(TokenKind.RightBrace, "}", "main needs a closing }.");

        if (Current.Kind is TokenKind.PublicKeyword or TokenKind.StaticKeyword or TokenKind.VoidKeyword)
        {
            throw Fail(DiagnosticCodes.NotSupported, "Only the main method is supported for now.",
                suggestion: LaterMethods);
        }

        Expect(TokenKind.RightBrace, "}", "The class needs a closing }.");

        if (Current.Kind != TokenKind.EndOfFile)
        {
            throw Fail(DiagnosticCodes.ProgramShape, "Nothing can follow the end of the class.",
                suggestion: "Check for a } too many, which would end main early.");
        }
    }

    private void ExpectShape(TokenKind kind)
    {
        if (!Match(kind))
        {
            throw ShapeError();
        }
    }

    private void ExpectShapeName()
    {
        if (!Match(TokenKind.Identifier))
        {
            throw ShapeError();
        }
    }

    private SyntaxErrorException ShapeError() =>
        Fail(DiagnosticCodes.ProgramShape, "A Java program needs a class with a main method.", suggestion: ShapeAdvice);
}
