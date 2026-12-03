using CodeLens.Core.Diagnostics;
using CodeLens.Core.Semantics;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Semantics;

public sealed class SemanticAnalyzerTests
{
    private const string Variables =
        "int i = 1; int j = 2; double d = 1.5; boolean b = true; String s = \"a\"; int[] a = { 1, 2 }; ";

    private static IReadOnlyList<Diagnostic> Check(string source) => Wrapped.Check(source).Diagnostics;

    [Theory]
    [InlineData("int x; x = 1;")]
    [InlineData("d = i;")]
    [InlineData("d = input.nextInt();")]
    [InlineData("i = input.nextInt(); d = input.nextDouble(); b = input.nextBoolean(); s = input.nextLine();")]
    [InlineData("a[0] = input.nextInt();")]
    [InlineData("i += j; i -= 1; i *= 2; i /= 2; i %= 2;")]
    [InlineData("d += i; d %= 2.0;")]
    [InlineData("s += i; s += d; s += b; s += s;")]
    [InlineData("i++; d--; a[1]++;")]
    [InlineData("a[i] += a[0] + a.length;")]
    [InlineData("b = i == d; b = b != false; i += d;")]
    [InlineData("b = i < d && !b || j >= 2;")]
    [InlineData("s = 1 + s; s = s + true; d = i * d;")]
    [InlineData("System.out.println(i); System.out.print(s); System.out.println(b); System.out.println(d);")]
    [InlineData("int[] c = new int[i + 1];")]
    [InlineData("double[] c = { 1, 2.5, i };")]
    [InlineData("String[] c = new String[3]; c[0] = s;")]
    [InlineData("if (b) { int x = 1; } else { int x = 2; }")]
    [InlineData("if (b) { int x = 1; } int x = 2;")]
    [InlineData("for (int k = 0; k < 3; k++) { } for (int k = 0; k < 3; k++) { }")]
    [InlineData("while (b) { break; }")]
    [InlineData("for (;;) { if (b) { continue; } break; }")]
    public void Check_ValidStatements_HaveNoDiagnostics(string statements)
    {
        Assert.Empty(Check(Variables + statements));
    }

    [Theory]
    // Names and scopes
    [InlineData("x = 1;", "CL3001")]
    [InlineData("System.out.println(x);", "CL3001")]
    [InlineData("int x = x + 1;", "CL3001")]
    [InlineData("if (b) { int x = 1; } System.out.println(x);", "CL3001")]
    [InlineData("for (int k = 0; k < 3; k++) { } System.out.println(k);", "CL3001")]
    [InlineData("for (; b; i++) { int y = 1; } System.out.println(y);", "CL3001")]
    [InlineData("int i = 0;", "CL3002")]
    [InlineData("if (b) { int i = 0; }", "CL3002")]
    [InlineData("for (int i = 0; b; ) { }", "CL3002")]
    [InlineData("for (int k = 0; b; ) { int k = 1; }", "CL3002")]
    // Assignment types
    [InlineData("i = d;", "CL3003")]
    [InlineData("i = \"1\";", "CL3003")]
    [InlineData("b = 1;", "CL3003")]
    [InlineData("s = 1;", "CL3003")]
    [InlineData("int x = 1.0;", "CL3003")]
    [InlineData("i = input.nextDouble();", "CL3003")]
    [InlineData("int x = new int[2];", "CL3003")]
    [InlineData("int x = { 1 };", "CL3003")]
    [InlineData("int[] c = 5;", "CL3003")]
    [InlineData("int[] c = input.nextInt();", "CL3003")]
    [InlineData("int[] c = new double[2];", "CL3003")]
    [InlineData("int[] c = { 1, 2.5 };", "CL3003")]
    [InlineData("int[] c = new int[1.5];", "CL3003")]
    [InlineData("a[d] = 1;", "CL3003")]
    [InlineData("a[0] = s;", "CL3003")]
    // Operators
    [InlineData("i = i + b;", "CL3004")]
    [InlineData("b = b < b;", "CL3004")]
    [InlineData("b = s < s;", "CL3004")]
    [InlineData("b = i == s;", "CL3004")]
    [InlineData("b = s == s;", "CL3004")]
    [InlineData("b = i && b;", "CL3004")]
    [InlineData("s = s - s;", "CL3004")]
    [InlineData("i = -s;", "CL3004")]
    [InlineData("b = !i;", "CL3004")]
    [InlineData("b += b;", "CL3004")]
    [InlineData("s -= s;", "CL3004")]
    [InlineData("s++;", "CL3004")]
    [InlineData("b--;", "CL3004")]
    // Conditions
    [InlineData("if (i) { }", "CL3005")]
    [InlineData("while (1) { }", "CL3005")]
    [InlineData("for (; s; ) { }", "CL3005")]
    // Loop control
    [InlineData("break;", "CL3006")]
    [InlineData("if (b) { continue; }", "CL3006")]
    [InlineData("while (b) { } break;", "CL3006")]
    // Arrays
    [InlineData("int[] c;", "CL3007")]
    [InlineData("int[] c = { 1 }; c = 2;", "CL3007")]
    [InlineData("a += 1;", "CL3007")]
    [InlineData("a++;", "CL3007")]
    [InlineData("System.out.println(a);", "CL3007")]
    [InlineData("int[] c = a;", "CL3007")]
    [InlineData("b = a == i;", "CL3007")]
    [InlineData("s = s + a;", "CL3007")]
    [InlineData("i = i[0];", "CL3008")]
    [InlineData("i = s.length;", "CL3008")]
    [InlineData("s[0] = \"b\";", "CL3008")]
    public void Check_InvalidStatement_ReportsOneDiagnostic(string statement, string code)
    {
        var diagnostic = Assert.Single(Check(Variables + statement));

        Assert.Equal(code, diagnostic.Code);
    }

    [Fact]
    public void Check_MisspelledName_SuggestsTheCloseOne()
    {
        var diagnostic = Assert.Single(Check("int total = 0;\ntotl = total + 1;\nSystem.out.println(total);"));

        Assert.Equal("'totl' is not declared.", diagnostic.Message);
        Assert.Equal("Did you mean 'total'?", diagnostic.Suggestion);
        Assert.Equal((2, 1, 4), (diagnostic.Span.Line, diagnostic.Span.Column, diagnostic.Span.Length));
    }

    [Theory]
    [InlineData("System.out.println((totl));")]
    [InlineData("System.out.println(((totl[0])));")]
    public void Check_UnknownNameInParentheses_PointsAtTheName(string source)
    {
        var span = Assert.Single(Check(source)).Span;

        var column = Wrapped.Source(source).IndexOf("totl", StringComparison.Ordinal) + 1;
        Assert.Equal((column, 4), (span.Column, span.Length));
    }

    [Fact]
    public void Check_UnrelatedName_DoesNotGuess()
    {
        var diagnostic = Assert.Single(Check("int total = 0; System.out.println(z);"));

        Assert.Equal("Declare it before using it.", diagnostic.Suggestion);
    }

    [Fact]
    public void Check_SameUnknownNameTwice_ReportsItOnce()
    {
        Assert.Single(Check("System.out.println(x); System.out.println(x);"));
    }

    [Fact]
    public void Check_SeveralMistakes_ReportsAllInOrder()
    {
        var diagnostics = Check("int x = true;\nbreak;\nSystem.out.println(y);");

        Assert.Equal(["CL3003", "CL3006", "CL3001"], diagnostics.Select(d => d.Code));
    }

    [Fact]
    public void Check_SyntaxError_SkipsSemanticChecks()
    {
        var diagnostic = Assert.Single(Check("int x = ;\nSystem.out.println(x);"));

        Assert.Equal(DiagnosticCodes.ExpectedExpression, diagnostic.Code);
    }

    [Fact]
    public void Check_ExampleFromTheDesignDocument_IsValid()
    {
        Assert.Empty(Check("""
            int total = 0;
            for (int i = 1; i <= 2; i++) {
                total += i;
            }
            System.out.println("Total: " + total);
            """));
    }
}
