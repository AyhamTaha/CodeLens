using CodeLens.Core.Parsing;
using CodeLens.Core.Syntax;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Parsing;

public sealed class ParserTests
{
    private static string Parse(string source)
    {
        var result = Wrapped.Parse(source);
        Assert.Empty(result.Diagnostics);
        return AstPrinter.Print(result.Program);
    }

    [Theory]
    [InlineData("int x;", "(decl int x)")]
    [InlineData("int x = 10;", "(decl int x 10)")]
    [InlineData("double d = 2.5;", "(decl double d 2.5d)")]
    [InlineData("boolean ok = true;", "(decl boolean ok true)")]
    [InlineData("String s = \"hi\";", "(decl String s \"hi\")")]
    [InlineData("int[] a = new int[5];", "(decl int[] a (new int 5))")]
    [InlineData("int[] b = { 3, 1, 4 };", "(decl int[] b (list 3 1 4))")]
    [InlineData("int n = input.nextInt();", "(decl int n (read int))")]
    [InlineData("x = input.nextDouble();", "(= x (read double))")]
    [InlineData("x = input.nextBoolean();", "(= x (read boolean))")]
    [InlineData("a[i] = input.nextLine();", "(= (index a i) (read String))")]
    [InlineData("x = y + 1;", "(= x (+ y 1))")]
    [InlineData("x += 2;", "(+= x 2)")]
    [InlineData("x -= 1;", "(-= x 1)")]
    [InlineData("x *= 3;", "(*= x 3)")]
    [InlineData("x /= 2;", "(/= x 2)")]
    [InlineData("x %= 5;", "(%= x 5)")]
    [InlineData("x++;", "(++ x)")]
    [InlineData("a[2]--;", "(-- (index a 2))")]
    [InlineData("System.out.println(x);", "(print x)")]
    [InlineData("System.out.print(\"x = \");", "(write \"x = \")")]
    public void Parse_SimpleStatement_BuildsTree(string source, string expected)
    {
        Assert.Equal(expected, Parse(source));
    }

    [Theory]
    [InlineData("1 + 2 * 3", "(+ 1 (* 2 3))")]
    [InlineData("(1 + 2) * 3", "(* (+ 1 2) 3)")]
    [InlineData("10 - 4 - 3", "(- (- 10 4) 3)")]
    [InlineData("8 / 4 % 3", "(% (/ 8 4) 3)")]
    [InlineData("a || b && c", "(|| a (&& b c))")]
    [InlineData("a == b != c", "(!= (== a b) c)")]
    [InlineData("a < b == c >= d", "(== (< a b) (>= c d))")]
    [InlineData("a + 1 <= b - 2", "(<= (+ a 1) (- b 2))")]
    [InlineData("!a && -b > 0", "(&& (not a) (> (neg b) 0))")]
    [InlineData("- -1", "(neg (neg 1))")]
    [InlineData("a[i + 1] * a.length", "(* (index a (+ i 1)) (length a))")]
    [InlineData("-2147483648", "-2147483648")]
    [InlineData("2147483647", "2147483647")]
    public void Parse_Expression_RespectsPrecedence(string expression, string expected)
    {
        Assert.Equal($"(= r {expected})", Parse($"r = {expression};"));
    }

    [Theory]
    [InlineData("if (a) { }", "(if a {})")]
    [InlineData("if (a) { x++; } else { x--; }", "(if a {(++ x)} {(-- x)})")]
    [InlineData("if (a) { } else if (b) { } else { }", "(if a {} (if b {} {}))")]
    [InlineData("while (i < 3) { i++; }", "(while (< i 3) {(++ i)})")]
    [InlineData("for (int i = 0; i < 3; i++) { System.out.println(i); }", "(for (decl int i 0) (< i 3) (++ i) {(print i)})")]
    [InlineData("for (i = 0; ; i += 2) { }", "(for (= i 0) _ (+= i 2) {})")]
    [InlineData("for (;;) { break; continue; }", "(for _ _ _ {(break) (continue)})")]
    public void Parse_ControlFlow_BuildsTree(string source, string expected)
    {
        Assert.Equal(expected, Parse(source));
    }

    [Fact]
    public void Parse_CompleteProgram_BuildsAllStatements()
    {
        var tree = Parse("""
            // Add up the scores
            int[] scores = { 7, 4, 9 };
            int total = 0;
            for (int i = 0; i < scores.length; i++) {
                total += scores[i];
            }
            System.out.println("Total: " + total);
            """);

        Assert.Equal("""
            (decl int[] scores (list 7 4 9))
            (decl int total 0)
            (for (decl int i 0) (< i (length scores)) (++ i) {(+= total (index scores i))})
            (print (+ "Total: " total))
            """.ReplaceLineEndings("\n"), tree);
    }

    [Fact]
    public void Parse_Nodes_RecordTheirSourcePosition()
    {
        var program = Wrapped.Parse("int x = 1;\n  while (x < 3) {\n    x++;\n  }").Program;

        var loop = Assert.IsType<WhileStatement>(program.Statements[1]);
        Assert.Equal((2, 3), (loop.Span.Line, loop.Span.Column));
        Assert.Equal((2, 10, 5), (loop.Condition.Span.Line, loop.Condition.Span.Column, loop.Condition.Span.Length));
        var increment = Assert.Single(loop.Body.Statements);
        Assert.Equal((3, 5, 4), (increment.Span.Line, increment.Span.Column, increment.Span.Length));
    }
}
