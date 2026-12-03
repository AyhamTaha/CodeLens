using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Parsing;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Parsing;

public sealed class ParserErrorTests
{
    [Theory]
    // Missing pieces
    [InlineData("int x = 1", "CL2001")]
    [InlineData("System.out.println(1;", "CL2001")]
    [InlineData("int = 1;", "CL2001")]
    [InlineData("x = ;", "CL2002")]
    [InlineData("x = 1 + ;", "CL2002")]
    [InlineData("}", "CL2011")]
    [InlineData("else { }", "CL2003")]
    [InlineData("while (a) { ", "CL2001")]
    // Braces are required
    [InlineData("if (a) x++;", "CL2004")]
    [InlineData("while (a) x++;", "CL2004")]
    [InlineData("for (;;) x++;", "CL2004")]
    [InlineData("if (a) { } else x++;", "CL2004")]
    // Input must be the whole right-hand side
    [InlineData("int s = input.nextInt() + 1;", "CL2005")]
    [InlineData("s = 1 + input.nextInt();", "CL2005")]
    [InlineData("s += input.nextInt();", "CL2005")]
    [InlineData("System.out.println(input.nextLine());", "CL2005")]
    [InlineData("input.nextInt();", "CL2006")]
    // Unsupported language features
    [InlineData("var x = 1;", "CL2006")]
    [InlineData("char c = 1;", "CL2006")]
    [InlineData("switch (x) { }", "CL2006")]
    [InlineData("foreach (x in a) { }", "CL2006")]
    [InlineData("class A { }", "CL2006")]
    [InlineData("void f() { }", "CL2006")]
    [InlineData("int f() { }", "CL2006")]
    [InlineData("Console.WriteLine(1);", "CL2006")]
    [InlineData("foo();", "CL2006")]
    [InlineData("x = foo(1);", "CL2006")]
    [InlineData("x = (int)y;", "CL2006")]
    [InlineData("int a[5];", "CL2006")]
    [InlineData("int[][] a;", "CL2006")]
    [InlineData("int x, y;", "CL2006")]
    [InlineData("x = ++y;", "CL2006")]
    [InlineData("x = y++;", "CL2006")]
    [InlineData("x = new int[3];", "CL2006")]
    [InlineData("x = { 1, 2 };", "CL2006")]
    [InlineData("int[] a = new int[] { };", "CL2006")]
    [InlineData("x = a.size;", "CL2006")]
    [InlineData("x = s.ToUpper();", "CL2006")]
    [InlineData("{ x++; }", "CL2006")]
    [InlineData("final int x;", "CL2006")]
    // Other mistakes
    [InlineData("x + 1;", "CL2007")]
    [InlineData("x;", "CL2007")]
    [InlineData("if (x = 1) { }", "CL2001")]
    [InlineData("int Math = 1;", "CL2008")]
    [InlineData("int if = 1;", "CL2008")]
    [InlineData("x = 2147483648;", "CL2009")]
    [InlineData("x = -2147483649;", "CL2009")]
    [InlineData("x = -(2147483648);", "CL2009")]
    public void Parse_InvalidStatement_ReportsOneDiagnostic(string source, string code)
    {
        var result = Wrapped.Parse(source);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(code, diagnostic.Code);
        Assert.True(result.HasErrors);
    }

    [Fact]
    public void Parse_MissingSemicolon_PointsAfterThePreviousToken()
    {
        var diagnostic = Assert.Single(Wrapped.Parse("int x = 15\nint y = 2;").Diagnostics);

        var column = JavaSource.Program("#").IndexOf('#') + 11;
        Assert.Equal((1, column), (diagnostic.Span.Line, diagnostic.Span.Column));
    }

    [Fact]
    public void Parse_AssignmentInCondition_SuggestsComparison()
    {
        var diagnostic = Assert.Single(Wrapped.Parse("if (x = 1) { }").Diagnostics);

        Assert.Contains("==", diagnostic.Suggestion);
    }

    [Fact]
    public void Parse_SeveralBadStatements_ReportsEachAndKeepsGoodOnes()
    {
        var result = Wrapped.Parse("""
            int a = ;
            int b = 2;
            System.out.println(b)
            var c = 3;
            for (int i = 0; i < 3 i++) {
                System.out.println(i);
            }
            System.out.println(a);
            """);

        Assert.Equal([1, 3, 4, 5], result.Diagnostics.Select(d => d.Span.Line));
        Assert.Equal("(decl int b 2)\n(print a)", AstPrinter.Print(result.Program));
    }

    [Fact]
    public void Parse_ErrorInsideBlock_KeepsTheRestOfTheBlock()
    {
        var result = Wrapped.Parse("while (a) {\n  x = ;\n  x++;\n}\nSystem.out.println(x);");

        Assert.Single(result.Diagnostics);
        Assert.Equal("(while a {(++ x)})\n(print x)", AstPrinter.Print(result.Program));
    }

    [Fact]
    public void Parse_LexerError_IsNotReportedTwice()
    {
        var diagnostic = Assert.Single(Wrapped.Parse("int x = @;\nx++;").Diagnostics);

        Assert.Equal(DiagnosticCodes.UnexpectedCharacter, diagnostic.Code);
    }

    [Fact]
    public void Parse_SourceTooLong_ReturnsEmptyProgram()
    {
        var result = Wrapped.Parse("int x = 1;", new ExecutionLimits { MaxSourceLength = 3 });

        Assert.Equal(DiagnosticCodes.SourceTooLong, Assert.Single(result.Diagnostics).Code);
        Assert.Empty(result.Program.Statements);
    }
}
