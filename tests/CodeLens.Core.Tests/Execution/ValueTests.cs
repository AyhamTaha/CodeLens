using System.Collections.Immutable;
using CodeLens.Core.Execution;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Tests.Execution;

public sealed class ValueTests
{
    private static ArrayValue Array(params int[] items) =>
        new(ScalarType.Int, items.Select(item => (Value)new IntValue(item)).ToImmutableList());

    [Fact]
    public void ArrayValue_SameElements_AreEqual()
    {
        Assert.Equal(Array(1, 2), Array(1, 2));
        Assert.Equal(Array(1, 2).GetHashCode(), Array(1, 2).GetHashCode());
        Assert.NotEqual(Array(1, 2), Array(2, 1));
    }

    [Fact]
    public void ArrayValue_ToText_ListsElements()
    {
        Assert.Equal("{ 1, 2 }", Array(1, 2).ToText());
        Assert.Equal("int[]", Array(1).Type.ToString());
    }

    [Theory]
    [InlineData(ScalarType.Int, "0")]
    [InlineData(ScalarType.Double, "0.0")]
    [InlineData(ScalarType.Bool, "false")]
    [InlineData(ScalarType.String, "null")]
    public void Default_ForEachType_MatchesTheSpecification(ScalarType type, string text)
    {
        Assert.Equal(text, Value.DefaultOf(type).ToText());
    }

    [Fact]
    public void ConvertTo_IntAndDouble_ConvertAsJava()
    {
        Assert.Equal(new DoubleValue(3), new IntValue(3).ConvertTo(ScalarType.Double));
        Assert.Equal(new IntValue(3), new IntValue(3).ConvertTo(ScalarType.Int));
        Assert.Equal(new IntValue(-3), new DoubleValue(-3.9).ConvertTo(ScalarType.Int));
    }
}
