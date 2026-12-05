using CodeLens.Core.Diagnostics;
using CodeLens.Core.Lexing;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Parsing;

/// <summary>The shape around the statements: an optional import and one class of static methods.</summary>
public sealed partial class Parser
{
    private const string ShapeAdvice =
        "Start with: public class Main { public static void main(String[] args) { ... } }";

    private bool _importsScanner;

    private ProgramSyntax ParseProgram()
    {
        var statements = new List<Statement>();
        var methods = new List<MethodDeclaration>();
        var hasMain = false;
        try
        {
            ParseHeader();
            do
            {
                var start = Current;
                var (returnType, name) = ParseMethodStart();
                if (!hasMain && IsMain(returnType, name))
                {
                    hasMain = true;
                    ParseMainParameters();
                    ParseBody(statements, "main needs a closing }.");
                }
                else
                {
                    methods.Add(ParseMethod(start, returnType, name));
                }
            }
            while (Current.Kind is not (TokenKind.RightBrace or TokenKind.EndOfFile));

            if (!hasMain)
            {
                throw ShapeError();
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

        return new ProgramSyntax(statements) { Methods = methods };
    }

    /// <summary>"public static type name", up to the parenthesis.</summary>
    private (TypeSyntax? ReturnType, Token Name) ParseMethodStart()
    {
        // "public static" in either order.
        var isPublic = false;
        var isStatic = false;
        while (Current.Kind is TokenKind.PublicKeyword or TokenKind.StaticKeyword)
        {
            isPublic |= Current.Kind == TokenKind.PublicKeyword;
            isStatic |= Advance().Kind == TokenKind.StaticKeyword;
        }

        TypeSyntax? returnType = null;
        if (!Match(TokenKind.VoidKeyword))
        {
            returnType = IsTypeKeyword(Current.Kind) ? ParseType() : throw ShapeError();
        }

        // Java only starts a program at a main that is public and static.
        var startsProgram = returnType is null && Current.Text == "main" && Ahead(2).Text == "String";
        if (startsProgram && !(isPublic && isStatic))
        {
            throw ShapeError();
        }

        if (!isStatic)
        {

            throw Fail(DiagnosticCodes.NotSupported, "A method needs the word static.", Current.Span,
                "CodeLens has no objects yet, so write: static " + MethodShape(returnType));
        }

        var name = ExpectName();
        Expect(TokenKind.LeftParen, "(");
        return (returnType, name);
    }

    /// <summary>The method a program starts in: void main with String parameters.</summary>
    private bool IsMain(TypeSyntax? returnType, Token name) =>
        name.Text == "main" && returnType is null && Current.Text == "String";

    private static string MethodShape(TypeSyntax? returnType) =>
        (returnType is null ? "void" : new TypeSymbol(returnType.Element, returnType.IsArray).ToString()) +
        " name(...)";

    private MethodDeclaration ParseMethod(Token start, TypeSyntax? returnType, Token name)
    {
        var parameters = new List<Parameter>();
        if (Current.Kind != TokenKind.RightParen)
        {
            do
            {
                if (!IsTypeKeyword(Current.Kind))
                {
                    throw Fail(DiagnosticCodes.ExpectedToken, "Expected the type of a parameter.",
                        suggestion: "Every parameter has its own type, for example: (int a, int b)");
                }

                var type = ParseType();
                var parameter = ExpectName();
                parameters.Add(new Parameter(type, parameter.Text, parameter.Span));
            }
            while (Match(TokenKind.Comma));
        }

        Expect(TokenKind.RightParen, ")");
        var open = Expect(TokenKind.LeftBrace, "{", "A method has its statements between { and }.");

        var statements = new List<Statement>();
        var close = ParseBody(statements, "Every { needs a matching }.");
        var body = new BlockStatement(statements, open.Span.Through(close.Span));
        return new MethodDeclaration(name.Text, name.Span, returnType, parameters, body, close.Span,
            start.Span.Through(close.Span));
    }

    /// <summary>The statements of a method and its closing brace.</summary>
    private Token ParseBody(List<Statement> statements, string advice)
    {
        while (Current.Kind is not (TokenKind.RightBrace or TokenKind.EndOfFile))
        {
            ParseStatementInto(statements);
        }

        return Expect(TokenKind.RightBrace, "}", advice);
    }

    /// <summary>Everything up to the first member of the class.</summary>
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
    }

    /// <summary>"String[] args) {", the rest of the first line of main.</summary>
    private void ParseMainParameters()
    {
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

    /// <summary>The closing brace of the class.</summary>
    private void ParseFooter()
    {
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
