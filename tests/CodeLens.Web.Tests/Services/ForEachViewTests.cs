using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

/// <summary>What a student is told and shown while a for-each loop runs.</summary>
public sealed class ForEachViewTests
{
    /// <summary>The statements of main start on line 1; the methods follow its closing brace.</summary>
    private static string Program(string main, string methods = "") =>
        "public class Main { public static void main(String[] args) { " + main + "\n}\n" + methods + "\n}";

    private const string Two = "int[] numbers = { 3, 9 };\nfor (int x : numbers) {\nSystem.out.println(x);\n}";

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
    public void Explain_TheFirstRound_SaysWhichElementWasTaken()
    {
        var view = View(Program(Two), 2);

        Assert.Equal(
            "Line 2 took element 1 of 2 from numbers, the one at index 0, and declared int x with the value 3. " +
            "x holds a copy: changing x leaves the array as it is. Line 3 runs next.",
            view.Explanation);
    }

    [Fact]
    public void Explain_ALaterRound_IsShorter()
    {
        var view = View(Program(Two), 4);

        Assert.Equal(
            "Line 2 took element 2 of 2 from numbers, the one at index 1, and declared int x with the value 9. " +
            "Line 3 runs next.",
            view.Explanation);
    }

    [Fact]
    public void Explain_AfterTheLastElement_SaysTheLoopEnds()
    {
        var view = View(Program(Two), 6);

        Assert.Equal(
            "Line 2 found no element left in numbers (all 2 were taken), so the loop ends. The program has finished.",
            view.Explanation);
    }

    [Fact]
    public void Explain_AnEmptyArray_SaysTheBodyNeverRuns()
    {
        var view = View(Program("int[] none = new int[0];\nfor (int x : none) {\n}"), 2);

        Assert.Equal("Line 2 found that none has no elements, so the loop body never runs. The program has finished.",
            view.Explanation);
    }

    [Fact]
    public void Explain_AfterTheVariableWasPointedElsewhere_NamesTheArrayByItsNumber()
    {
        var view = View(Program(
            "int[] a = { 1, 2 };\nfor (int x : a) {\na = new int[1];\n}"), 4);

        Assert.StartsWith("Line 2 took element 2 of 2 from array #1, the one at index 1,", view.Explanation);
    }

    [Fact]
    public void Build_ARound_MarksTheElementReadInTheHeap()
    {
        var view = View(Program(Two), 4);

        var array = Assert.Single(view.Arrays);
        Assert.False(array.Cells[0].WasRead);
        Assert.True(array.Cells[1].WasRead);
        Assert.Equal(["numbers"], array.UsedBy);
        // The loop holds it too, but the variable is what the panel names.
        Assert.True(array.HeldByLoop);
    }

    [Fact]
    public void Build_ARound_ShowsTheLoopVariableInTheForBody()
    {
        var view = View(Program(Two), 2);

        Assert.Equal(["main", "for body"], view.Scopes.Select(scope => scope.Name));
        Assert.Equal("x", Assert.Single(view.Scopes[^1].Variables).Name);
    }

    [Fact]
    public void Build_TheFirstRound_ShowsWhichArrayIsGoneThrough()
    {
        var view = View(Program(Two), 2);

        var calculation = Assert.Single(view.Calculations);
        Assert.Equal("Array to go through", calculation.Title);
        Assert.Equal("numbers", calculation.Lines[0]);
    }

    [Fact]
    public void Build_AnArrayOnlyTheLoopStillHolds_IsDrawnAndSaysSo()
    {
        var view = View(Program(
            "for (int x : make()) {\nSystem.out.println(x);\n}",
            "static int[] make() {\nint[] r = { 5 };\nreturn r;\n}"), 4);

        var array = Assert.Single(view.Arrays);
        Assert.Empty(array.UsedBy);
        Assert.True(array.HeldByLoop);
        Assert.StartsWith("Line 1 took element 1 of 1 from array #1,", view.Explanation);
    }

    [Fact]
    public void Build_AfterTheLoopEnds_NoLongerDrawsAnArrayOnlyItHeld()
    {
        var view = View(Program(
            "for (int x : make()) {\n}", "static int[] make() {\nint[] r = { 5 };\nreturn r;\n}"), 5);

        Assert.Empty(view.Arrays);
    }

    [Fact]
    public void Build_InAMethodCalledFromTheLoop_StillDrawsTheArray()
    {
        var view = View(Program(
            "for (int x : make()) {\nshow(x);\n}",
            "static int[] make() {\nint[] r = { 5 };\nreturn r;\n}\nstatic void show(int n) {\nSystem.out.println(n);\n}"),
            5);

        Assert.Equal("show", view.RunningMethod);
        Assert.True(Assert.Single(view.Arrays).HeldByLoop);
    }
}
