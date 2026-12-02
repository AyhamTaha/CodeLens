using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

public sealed class StepExplainerTests
{
    private static string Explain(string source, int steps) => StepExplainer.Explain(TestRuns.After(source, steps));

    [Theory]
    [InlineData("int a = 1;", 0, "The program was checked and is ready. Line 1 runs next.")]
    [InlineData("", 0, "The program has no statements to run.")]
    [InlineData("int a = 1;", 1, "Line 1 declared int a with the value 1. The program has finished.")]
    [InlineData("double d;\nprint(1);", 1, "Line 1 declared double d. It has no value yet. Line 2 runs next.")]
    [InlineData("int a = 1;\na += 4;", 2, "Line 2 changed a from 1 to 5. The program has finished.")]
    [InlineData("int a;\na = 4;", 2, "Line 2 gave a its first value, 4. The program has finished.")]
    [InlineData("int a = 4;\na = 4;", 2, "Line 2 assigned a the value it already had, 4. The program has finished.")]
    [InlineData("print(\"hi\");", 1, "Line 1 printed \"hi\" and ended the output line. The program has finished.")]
    [InlineData("write(7);", 1, "Line 1 wrote \"7\" to the output. The program has finished.")]
    [InlineData("print(\"\");", 1, "Line 1 ended the output line. The program has finished.")]
    [InlineData("write(\"\");", 1, "Line 1 wrote nothing, because the text was empty. The program has finished.")]
    public void Explain_State_DescribesWhatHappened(string source, int steps, string expected)
    {
        Assert.Equal(expected, Explain(source, steps));
    }

    [Theory]
    [InlineData("if (true) {\n print(1);\n}", 1, "Line 1 checked the if condition: it is true, so its block runs. Line 2 runs next.")]
    [InlineData("if (false) {\n print(1);\n}", 1, "Line 1 checked the if condition: it is false, so its block is skipped. The program has finished.")]
    [InlineData("while (true) {\n print(1);\n}", 1, "Line 1 checked the while condition: it is true, so the loop body runs. Line 2 runs next.")]
    [InlineData("while (false) { }", 1, "Line 1 checked the while condition: it is false, so the loop ends. The program has finished.")]
    [InlineData("for (int i = 0; i < 1; i++) {\n print(i);\n}", 2, "Line 1 checked the for condition: it is true, so the loop body runs. Line 2 runs next.")]
    [InlineData("for (int i = 0; i < 0; i++) { }", 2, "Line 1 checked the for condition: it is false, so the loop ends. The program has finished.")]
    [InlineData("for (;;) {\n print(1);\n}", 1, "Line 1 started a round of a for loop that has no condition. Line 2 runs next.")]
    [InlineData("while (true) {\n break;\n}", 2, "Line 2 used break to leave the loop. The program has finished.")]
    [InlineData("for (;;) {\n continue;\n}", 2, "Line 2 used continue to skip the rest of this round. Line 1 runs next.")]
    public void Explain_ControlFlow_SaysWhatWasDecided(string source, int steps, string expected)
    {
        Assert.Equal(expected, Explain(source, steps));
    }

    [Theory]
    [InlineData("int[] a = { 7, 4 };", 1, "Line 1 declared int[] a with 2 elements: { 7, 4 }. The program has finished.")]
    [InlineData("string[] s = new string[1];", 1, "Line 1 declared string[] s with 1 element: { \"\" }. The program has finished.")]
    [InlineData("int[] a = new int[100];", 1, "Line 1 declared int[] a with 100 elements: { 0, 0, 0, 0, 0, 0, 0, 0, ... }. The program has finished.")]
    [InlineData("int[] a = { 7, 4 };\na[1] += 1;", 2, "Line 2 changed a[1] from 4 to 5. The program has finished.")]
    [InlineData("int[] a = { 7, 4 };\na[0] = 7;", 2, "Line 2 assigned a[0] the value it already had, 7. The program has finished.")]
    public void Explain_ArraySteps_NameTheElement(string source, int steps, string expected)
    {
        Assert.Equal(expected, Explain(source, steps));
    }

    [Fact]
    public void Explain_DeclarationAtTheEndOfABlock_NamesItsType()
    {
        Assert.Equal("Line 2 declared int a with the value 1. The program has finished.",
            Explain("if (true) {\n int a = 1;\n}", 2));
    }

    [Fact]
    public void Explain_LongOutput_IsShortened()
    {
        var explanation = Explain($"write(\"{new string('x', 200)}\");", 1);

        Assert.Contains(new string('x', 60) + "...", explanation);
        Assert.DoesNotContain(new string('x', 61), explanation);
    }

    [Fact]
    public void Explain_RuntimeError_SaysMemoryIsFromBefore()
    {
        var explanation = Explain("int a = 0;\na = 1 / a;", 2);

        Assert.StartsWith("Line 2 stopped the program: ", explanation);
        Assert.EndsWith("Memory and output show the moment before it. Use Previous to look back.", explanation);
    }
}
