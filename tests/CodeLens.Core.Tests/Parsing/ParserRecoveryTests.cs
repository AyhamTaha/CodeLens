using CodeLens.Core.Parsing;

namespace CodeLens.Core.Tests.Parsing;

public sealed class ParserRecoveryTests
{
    /// <summary>A broken statement must cost one message and must not swallow the next line.</summary>
    [Theory]
    [InlineData("int x = 1 +")]
    [InlineData("print(\"a\"")]
    [InlineData("x = (1 + 2;")]
    [InlineData("a[0 = 1;")]
    [InlineData("int[] a = { 1, };")]
    [InlineData("int[] a = new int(3);")]
    [InlineData("x = \"open;")]
    [InlineData("x = 1 @ 2;")]
    [InlineData("do { x++; } while (x < 3);")]
    [InlineData("if x > 1) { y++; }")]
    [InlineData("while (true { y++; }")]
    public void Parse_BrokenFirstLine_StillParsesTheNextLine(string brokenLine)
    {
        var result = Parser.Parse($"{brokenLine}\nprint(done);");

        Assert.Single(result.Diagnostics);
        Assert.Equal("(print done)", AstPrinter.Print(result.Program));
    }
}
