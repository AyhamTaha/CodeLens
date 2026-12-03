using CodeLens.Core.Parsing;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Parsing;

public sealed class ParserRecoveryTests
{
    /// <summary>A broken statement must cost one message and must not swallow the next line.</summary>
    [Theory]
    [InlineData("int x = 1 +")]
    [InlineData("System.out.println(\"a\"")]
    [InlineData("x = (1 + 2;")]
    [InlineData("a[0 = 1;")]
    [InlineData("int[] a = { 1,, };")]
    [InlineData("int[] a = new int(3);")]
    [InlineData("x = \"open;")]
    [InlineData("x = 1 @ 2;")]
    [InlineData("x = a.size();")]
    [InlineData("if x > 1) { y++; }")]
    [InlineData("while (true { y++; }")]
    public void Parse_BrokenFirstLine_StillParsesTheNextLine(string brokenLine)
    {
        var result = Wrapped.Parse($"{brokenLine}\nSystem.out.println(done);");

        Assert.Single(result.Diagnostics);
        Assert.Equal("(print done)", AstPrinter.Print(result.Program));
    }
}
