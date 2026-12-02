using CodeLens.Core.Compilation;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Tests.Compilation;

public sealed class CompilerTests
{
    [Fact]
    public void Compile_SimpleStatements_ProducesOneInstructionEach()
    {
        var result = Compiler.Compile("int x = 1;\nx = 2;\nprint(x);");

        Assert.Empty(result.Diagnostics);
        Assert.Collection(result.Program!.Instructions,
            i => Assert.IsType<DeclareInstruction>(i),
            i => Assert.IsType<AssignInstruction>(i),
            i => Assert.IsType<OutputInstruction>(i));
        Assert.Equal([1, 2, 3], result.Program.Instructions.Select(i => i.Span.Line));
    }

    [Theory]
    [InlineData("x += 3;", BinaryOperator.Add)]
    [InlineData("x -= 3;", BinaryOperator.Subtract)]
    [InlineData("x *= 3;", BinaryOperator.Multiply)]
    [InlineData("x /= 3;", BinaryOperator.Divide)]
    [InlineData("x %= 3;", BinaryOperator.Remainder)]
    [InlineData("x++;", BinaryOperator.Add)]
    [InlineData("x--;", BinaryOperator.Subtract)]
    public void Compile_ShorthandAssignment_IsLoweredToPlainAssignment(string statement, BinaryOperator expected)
    {
        var program = Compiler.Compile($"int x = 9; {statement}").Program!;

        var assign = Assert.IsType<AssignInstruction>(program.Instructions[1]);
        var binary = Assert.IsType<BinaryExpression>(assign.Value);
        Assert.Equal(expected, binary.Operator);
        Assert.Equal("x", Assert.IsType<NameExpression>(binary.Left).Name);
    }

    [Theory]
    [InlineData("int x = ;", "CL2002")]
    [InlineData("print(y);", "CL3001")]
    public void Compile_ProgramWithMistakes_ProducesNoProgram(string source, string code)
    {
        var result = Compiler.Compile(source);

        Assert.Null(result.Program);
        Assert.Equal(code, Assert.Single(result.Diagnostics).Code);
    }

    [Theory]
    [InlineData("if (true) { }")]
    [InlineData("while (false) { }")]
    [InlineData("for (;;) { break; }")]
    [InlineData("int[] a = new int[2];")]
    [InlineData("int n = readInt();")]
    [InlineData("int n; n = readInt();")]
    public void Compile_FeatureFromALaterMilestone_IsRejectedClearly(string source)
    {
        var result = Compiler.Compile(source);

        Assert.Null(result.Program);
        Assert.Equal(DiagnosticCodes.NotExecutableYet, Assert.Single(result.Diagnostics).Code);
    }
}
