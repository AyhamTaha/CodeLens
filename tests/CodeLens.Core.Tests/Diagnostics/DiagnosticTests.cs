using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Tests.Diagnostics;

public sealed class DiagnosticTests
{
    [Fact]
    public void ToString_WithoutSuggestion_ShowsPositionMessageAndCode()
    {
        var diagnostic = new Diagnostic("CL0001", "Unknown name.", new SourceSpan(3, 5, 4));

        Assert.Equal("Line 3, column 5: Unknown name. (CL0001)", diagnostic.ToString());
    }

    [Fact]
    public void ToString_WithSuggestion_AppendsIt()
    {
        var diagnostic = new Diagnostic("CL0001", "Unknown name.", new SourceSpan(1, 1, 4), "Declare it first.");

        Assert.EndsWith("(CL0001) Declare it first.", diagnostic.ToString());
    }

    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(1, 0, 0)]
    [InlineData(1, 1, -1)]
    public void SourceSpan_InvalidPosition_Throws(int line, int column, int length)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SourceSpan(line, column, length));
    }
}
