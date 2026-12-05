using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

/// <summary>The lines that show a student how an expression was worked out.</summary>
public sealed class CalculationDescriberTests
{
    private static IReadOnlyList<CalculationView> After(string source, int steps)
    {
        var controller = new WorkspaceController(ExecutionLimits.Default);
        controller.Edit(Wrapped.Source(source));
        for (var i = 0; i <= steps; i++)
        {
            controller.Next();
        }

        Assert.DoesNotContain(controller.View.Diagnostics, d => !d.Code.StartsWith("CL4", StringComparison.Ordinal));
        return controller.View.Calculations;
    }

    [Theory]
    [InlineData("int i = 0;\nboolean b = i < 5;", 2, new[] { "i < 5", "0 < 5", "true" })]
    [InlineData("int[] s = { 7, 4 };\nint total = 1;\nint i = 1;\ntotal += s[i] * 2;", 4,
        new[] { "total + s[i] * 2", "1 + s[1] * 2", "1 + 4 * 2", "1 + 8", "9" })]
    [InlineData("int a = 2;\nint b = (a + 1) * (a - (1 - a));", 2,
        new[] { "(a + 1) * (a - (1 - a))", "(2 + 1) * (2 - (1 - 2))", "3 * (2 - (1 - 2))", "3 * (2 - (-1))",
            "3 * 3", "9" })]
    [InlineData("int a = -2;\nint b = 5 - a;", 2, new[] { "5 - a", "5 - (-2)", "7" })]
    [InlineData("int a = 2;\nint b = -(-a);", 2, new[] { "-(-a)", "-(-2)", "2" })]
    public void Lines_ShowEachStageOfTheCalculation(string source, int steps, string[] lines) =>
        Assert.Equal(lines, Assert.Single(After(source, steps)).Lines);

    [Theory]
    [InlineData("int t = 11;\nSystem.out.println(\"Total: \" + t);", 2,
        new[] { "\"Total: \" + t", "\"Total: \" + 11", "\"Total: 11\"" })]
    [InlineData("int x = 7;\ndouble d = x > 0 ? (double) x / 2 : 0;", 2,
        new[] { "x > 0 ? (double) x / 2 : 0", "7 > 0 ? (double) 7 / 2 : 0", "true ? (double) 7 / 2 : 0",
            "true ? 7.0 / 2 : 0", "true ? 3.5 : 0", "3.5" })]
    [InlineData("String s = \"abc\";\nint n = Math.max(s.substring(1).length(), 1);", 2,
        new[] { "Math.max(s.substring(1).length(), 1)", "Math.max(\"abc\".substring(1).length(), 1)",
            "Math.max(\"bc\".length(), 1)", "Math.max(2, 1)", "2" })]
    [InlineData("int[] a = { 1 };\nboolean b = !(a.length > 0);", 2,
        new[] { "!(a.length > 0)", "!(1 > 0)", "!true", "false" })]
    public void Lines_AreWrittenAsJava(string source, int steps, string[] lines) =>
        Assert.Equal(lines, Assert.Single(After(source, steps)).Lines);

    [Theory]
    [InlineData("double d = 7 / 2;", 1, new[] { "7 / 2", "3", "3.0" }, new[]
    {
        "7 / 2 gives 3: both are whole numbers, so Java drops the part after the point.",
        "It is stored in a double, so 3 becomes 3.0."
    })]
    [InlineData("int i = 5;\ni += 2.9;", 2, new[] { "i + 2.9", "5 + 2.9", "7.9", "7" },
        new[] { "It is stored in an int, so 7.9 becomes 7." })]
    [InlineData("char c = 'a';\nint n = c + 1;", 2, new[] { "c + 1", "'a' + 1", "98" },
        new[] { "In arithmetic a char counts as its number: 'a' is 97." })]
    [InlineData("int x = 2147483647;\nint y = x + 1;", 2, new[] { "x + 1", "2147483647 + 1", "-2147483648" },
        new[] { "The exact answer, 2147483648, does not fit in an int, so it wraps around to -2147483648." })]
    [InlineData("int x = 0;\nboolean b = x > 0 && 10 / x > 1;", 2,
        new[] { "x > 0 && 10 / x > 1", "0 > 0 && 10 / x > 1", "false && 10 / x > 1", "false" },
        new[] { "The left side of && is false, so Java does not work out the right side." })]
    [InlineData("boolean on = true;\nboolean b = on || false;", 2, new[] { "on || false", "true || false", "true" },
        new[] { "The left side of || is true, so Java does not work out the right side." })]
    [InlineData("int z = 0;\nint y = 8 / z;", 2, new[] { "8 / z", "8 / 0" },
        new[] { "The calculation stopped here." })]
    public void Notes_SayWhatABeginnerMightMiss(string source, int steps, string[] lines, string[] notes)
    {
        var calculation = Assert.Single(After(source, steps));

        Assert.Equal(lines, calculation.Lines);
        Assert.Equal(notes, calculation.Notes);
    }

    [Theory]
    [InlineData("if (1 > 2) { }", 1, "Condition")]
    [InlineData("System.out.println(1 + 2);", 1, "Text to print")]
    [InlineData("switch (1 + 1) { }", 1, "Switch value")]
    [InlineData("int[] a = new int[1 + 1];", 1, "Array length")]
    [InlineData("int[] a = { 0, 1 + 1 };", 1, "Element 1")]
    [InlineData("int[] a = new int[2];\na[0 + 1] = 5;", 2, "Index")]
    [InlineData("int a = 1 + 1;", 1, "Value")]
    public void Titles_SayWhatWasBeingWorkedOut(string source, int steps, string title) =>
        Assert.Equal(title, Assert.Single(After(source, steps)).Title);

    [Fact]
    public void AStepWithNothingToWorkOut_ShowsNothing() =>
        Assert.Empty(After("System.out.println(\"hi\");", 1));

    [Fact]
    public void ALongCalculation_KeepsItsStartAndItsEnd()
    {
        var sum = string.Join(" + ", Enumerable.Repeat("a", 30));

        var lines = Assert.Single(After($"int a = 1;\nint s = {sum};", 2)).Lines;

        Assert.Equal(12, lines.Count);
        Assert.Equal(sum, lines[0]);
        Assert.Equal("...", lines[9]);
        Assert.Equal("30", lines[^1]);
    }

    [Fact]
    public void ManyCalculationsInOneStep_AreCutShort()
    {
        var list = string.Join(", ", Enumerable.Repeat("1 + 1", 10));

        var calculations = After($"int[] a = {{ {list} }};", 1);

        Assert.Equal(7, calculations.Count);
        Assert.Equal("4 more calculations are not shown.", calculations[^1].Title);
        Assert.Empty(calculations[^1].Lines);
    }
}
