using Bunit;
using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Components;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

/// <summary>What a student is told and shown while a program uses a two-dimensional array.</summary>
public sealed class TwoDimensionalViewTests : BunitContext
{
    /// <summary>The statements of main start on line 1; the methods follow its closing brace.</summary>
    private static string Program(string main, string methods = "") =>
        "public class Main { public static void main(String[] args) { " + main + "\n}\n" + methods + "\n}";

    private const string Grid = "int[][] g = { { 1, 2 }, { 3 } };\n";

    private static WorkspaceView View(string source, int steps)
    {
        var compiled = Wrapped.Compile(source);
        Assert.Empty(compiled.Diagnostics);
        var session = new DebugSession(compiled.Program!, ExecutionLimits.Default);
        for (var i = 0; i < steps; i++)
        {
            session.StepForward();
        }

        return WorkspaceViewBuilder.Build(session.Current, [], isRunning: false, session.Calculations);
    }

    [Fact]
    public void Build_AGrid_DrawsTheArrayOfRowsAndEachRow()
    {
        var view = View(Program(Grid), 1);

        Assert.Equal(["#1", "#2", "#3"], view.Arrays.Select(array => array.Label));
        Assert.True(view.Arrays[0].HoldsRows);
        Assert.Equal(["#2", "#3"], view.Arrays[0].Cells.Select(cell => cell.Value));
        Assert.Equal(["g"], view.Arrays[0].UsedBy);
        Assert.False(view.Arrays[1].HoldsRows);
        Assert.Equal(["1", "2"], view.Arrays[1].Cells.Select(cell => cell.Value));
        Assert.Equal(["g[0]"], view.Arrays[1].UsedBy);
        Assert.Equal(["g[1]"], view.Arrays[2].UsedBy);
    }

    [Fact]
    public void Render_TheHeap_NamesTheTypesAsJavaWritesThem()
    {
        var view = View(Program(Grid), 1);

        var headings = Render<HeapPanel>(parameters => parameters.Add(panel => panel.Arrays, view.Arrays))
            .FindAll("h3 .muted").Select(heading => heading.TextContent);

        Assert.Equal(["int[2][]", "int[2]", "int[1]"], headings);
    }

    [Fact]
    public void Explain_ANewGrid_SaysThatEachRowIsAnArray()
    {
        var view = View(Program("int[][] a = new int[2][3];"), 1);

        Assert.Equal(
            "Line 1 declared int[][] a with 2 rows. Each row is an array of its own in the heap, and a refers " +
            "to them: { #2, #3 }. The program has finished.",
            view.Explanation);
    }

    [Fact]
    public void Explain_AWriteToAnElement_NamesRowAndPlace()
    {
        var view = View(Program("int[][] a = new int[2][3];\na[1][2] = 7;"), 2);

        Assert.Equal("Line 2 changed a[1][2] from 0 to 7. The program has finished.", view.Explanation);
        Assert.Equal("element [1][2] changed", Assert.Single(view.Scopes[0].Variables).ChangeNote);
        Assert.Equal("0", view.Arrays[2].Cells[2].PreviousValue);
        Assert.True(view.Arrays[0].Cells[1].WasRead);
    }

    [Fact]
    public void Explain_ARowTakenIntoAVariable_SaysItIsTheSameArray()
    {
        var view = View(Program(Grid + "int[] row = g[0];"), 2);

        Assert.StartsWith("Line 2 declared int[] row, referring to array #2, the same array as g[0].",
            view.Explanation);
    }

    [Theory]
    [InlineData("row[0] = 9;", "Line 3 changed row[0] from 1 to 9. g[0] refers to the same array.")]
    [InlineData("g[0][0] = 9;", "Line 3 changed g[0][0] from 1 to 9. row refers to the same array.")]
    public void Explain_AWriteToASharedRow_NamesTheOtherWayToIt(string write, string expected)
    {
        var view = View(Program(Grid + "int[] row = g[0];\n" + write), 3);

        Assert.StartsWith(expected, view.Explanation);
    }

    [Fact]
    public void Explain_AWriteInAMethod_NamesTheRowOfTheCaller()
    {
        var view = View(Program(Grid + "clear(g);", "static void clear(int[][] a) {\na[0][0] = 0;\n}"), 3);

        Assert.Contains("main: g[0] refers to the same array.", view.Explanation);
    }

    [Fact]
    public void Explain_ARoundOverRows_DoesNotCallTheRowACopy()
    {
        var view = View(Program(Grid + "for (int[] row : g) {\n}"), 2);

        Assert.Contains("took element 1 of 2 from g", view.Explanation);
        Assert.Contains("row refers to that row itself, so changing an element of row changes it in g too.",
            view.Explanation);
        Assert.DoesNotContain("copy", view.Explanation);
    }

    [Fact]
    public void Build_AGridOnlyALoopHolds_StillDrawsItsRows()
    {
        var view = View(Program("for (int[] row : make()) {\n}",
            "static int[][] make() {\nint[][] r = { { 5 }, { 6 } };\nreturn r;\n}"), 4);

        Assert.Equal(["#1", "#2", "#3"], view.Arrays.Select(array => array.Label));
        Assert.Equal(["#1[1]"], view.Arrays[2].UsedBy);
    }

    [Fact]
    public void Build_AReadOfAnElement_ShowsTheWayToItsValue()
    {
        var view = View(Program(Grid + "int i = 0;\nint x = g[i][1] + g[1].length;"), 3);

        var calculation = Assert.Single(view.Calculations);
        Assert.Equal("g[i][1] + g[1].length", calculation.Lines[0]);
        Assert.Equal("g[0][1] + g[1].length", calculation.Lines[1]);
        Assert.Equal("3", calculation.Lines[^1]);
    }

    [Fact]
    public void Build_AWrite_ShowsWhichRowIsMeant()
    {
        var view = View(Program(Grid + "int i = 1;\ng[i][0] = 4;"), 3);

        var row = view.Calculations[0];
        Assert.Equal("Row", row.Title);
        Assert.Equal(["g[i]", "g[1]", "array #3"], row.Lines);
    }

    [Fact]
    public void Build_AListOfRows_TitlesEachElementByRowAndPlace()
    {
        var view = View(Program("int n = 4;\ndouble[][] d = { { 1.0 }, { 2.0, n } };"), 2);

        var calculation = Assert.Single(view.Calculations);
        Assert.Equal("Row 1, element 1", calculation.Title);
        Assert.Equal(["n", "4", "4.0"], calculation.Lines);
    }

    [Fact]
    public void Build_ANewGridFromVariables_TitlesBothLengths()
    {
        var view = View(Program("int n = 2;\nint[][] a = new int[n][n + 1];"), 2);

        Assert.Equal(["Array length", "Length of each row"], view.Calculations.Select(c => c.Title));
    }

    [Fact]
    public void Build_WaitingForAnElement_AsksForItByRowAndPlace()
    {
        var view = View("import java.util.Scanner;\n" +
            Program("Scanner input = new Scanner(System.in); int[][] a = new int[2][2];\na[1][0] = input.nextInt();"),
            3);

        Assert.Equal("a[1][0]", view.Input!.VariableName);
        Assert.Contains("Type a whole number for a[1][0]", view.Explanation);
    }
}
