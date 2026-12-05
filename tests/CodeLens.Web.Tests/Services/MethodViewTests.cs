using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

/// <summary>The call stack, the heap, and the words for calls and references.</summary>
public sealed class MethodViewTests
{
    /// <summary>The statements of main start on line 1; the methods follow its closing brace.</summary>
    private static string Program(string main, string methods) =>
        "public class Main { public static void main(String[] args) { " + main + "\n}\n" + methods + "\n}";

    private const string Square = "static int square(int x) {\nreturn x * x;\n}";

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
    public void Build_WithoutACall_HasNoCallStack()
    {
        var view = View("int a = 1;", 1);

        Assert.Null(view.RunningMethod);
        Assert.Empty(view.Waiting);
    }

    [Fact]
    public void Build_InsideACall_ShowsTheMethodAboveTheWaitingMain()
    {
        var view = View(Program("int a = 3;\nint b = square(a);", Square), 2);

        Assert.Equal("square", view.RunningMethod);
        // The frame is already headed by the method's name, so its table does not repeat it.
        Assert.Equal("variables", Assert.Single(view.Scopes).Name);
        Assert.Equal("x", Assert.Single(view.Scopes[0].Variables).Name);
        var main = Assert.Single(view.Waiting);
        Assert.Equal(("main", 2), (main.Method, main.Line));
        Assert.Equal("variables", Assert.Single(main.Scopes).Name);
        Assert.Equal("a", Assert.Single(main.Scopes[0].Variables).Name);
    }

    [Fact]
    public void Explain_ACallAndItsReturn()
    {
        var source = Program("int a = 3;\nint b = square(a);", Square);

        Assert.Equal(
            "Line 2 called square(x = 3). square gets its own variables on top of the call stack, " +
            "and line 2 waits. Line 5 runs next.",
            View(source, 2).Explanation);
        Assert.Equal(
            "Line 5 returned 9 from square, whose variables are removed. Line 2 runs next.",
            View(source, 3).Explanation);
        Assert.Equal("Line 2 declared int b with the value 9. The program has finished.", View(source, 4).Explanation);
    }

    [Fact]
    public void Explain_AVoidMethodReachingItsEnd()
    {
        var source = Program("hello();", "static void hello() {\n}");

        Assert.Equal(
            "Line 1 called hello(). hello gets its own variables on top of the call stack, " +
            "and line 1 waits. Line 4 runs next.",
            View(source, 1).Explanation);
        Assert.Equal("Line 4 reached the end of hello and returned to line 1. The program has finished.",
            View(source, 2).Explanation);
    }

    [Fact]
    public void Explain_ReturnInMain() =>
        Assert.Equal("Line 1 used return, which ends main. The program has finished.", View("return;", 1).Explanation);

    [Fact]
    public void Describe_ACall_ShowsWhatIsPassedAndThenTheResult()
    {
        var source = Program("int a = 3;\nint b = a + square(a + 1);", Square);

        var calling = Assert.Single(View(source, 2).Calculations);
        Assert.Equal(["a + square(a + 1)", "3 + square(3 + 1)", "3 + square(4)"], calling.Lines);
        Assert.Equal("Java now runs square(4). This line is finished after it returns.", Assert.Single(calling.Notes));

        var returning = Assert.Single(View(source, 3).Calculations);
        Assert.Equal("Value to return", returning.Title);
        Assert.Equal(["x * x", "4 * 4", "16"], returning.Lines);

        var finished = Assert.Single(View(source, 4).Calculations);
        Assert.Equal(["a + square(a + 1)", "3 + square(a + 1)", "3 + 16", "19"], finished.Lines);
    }

    [Fact]
    public void Describe_AReturnedValueThatIsWidened()
    {
        var returned = Assert.Single(View(Program("double d = half(5);",
            "static double half(int n) { return n / 2; }"), 2).Calculations);

        Assert.Equal(["n / 2", "5 / 2", "2", "2.0"], returned.Lines);
        Assert.Contains("It is returned as a double, so 2 becomes 2.0.", returned.Notes);
    }

    [Theory]
    [InlineData("String a = \"hi\"; String v = \"h\"; boolean r = a == v + \"i\";",
        "== asks whether both are the same object. These two have the same text but are two objects. " +
        "To compare text, use equals.")]
    [InlineData("int[] a = { 1 }; int[] b = { 1 }; boolean r = a == b;",
        "== asks whether both are the same array. These are two arrays, whatever their elements.")]
    public void Describe_ComparingReferences_ExplainsAFalse(string source, string note)
    {
        var steps = source.Count(c => c == ';');

        Assert.Contains(note, Assert.Single(View(source, steps).Calculations).Notes);
    }

    [Fact]
    public void Build_SharedArray_IsOneObjectUsedByBothNames()
    {
        var view = View("int[] a = { 1, 2 };\nint[] b = a;\nb[0] = 9;", 3);

        var array = Assert.Single(view.Arrays);
        Assert.Equal(("#1", "int"), (array.Label, array.ElementType));
        Assert.Equal(["a", "b"], array.UsedBy);
        Assert.Equal(new ArrayCellView("9", PreviousValue: "1"), array.Cells[0]);
        Assert.Equal(["array #1", "array #1"], view.Scopes[0].Variables.Select(v => v.Value));
    }

    [Fact]
    public void Explain_SharedArray_NamesTheOtherVariables()
    {
        const string source = "int[] a = { 1 };\nint[] b = a;\nb[0] = 9;";

        Assert.Equal("Line 2 declared int[] b, referring to array #1, the same array as a. Line 3 runs next.",
            View(source, 2).Explanation);
        Assert.Equal("Line 3 changed b[0] from 1 to 9. a refers to the same array. The program has finished.",
            View(source, 3).Explanation);
    }

    [Fact]
    public void Build_ArrayPassedToAMethod_NamesBothFrames()
    {
        var view = View(Program("int[] a = { 1 };\nclear(a);", "static void clear(int[] v) {\nv[0] = 0;\n}"), 3);

        var array = Assert.Single(view.Arrays);
        Assert.Equal(["main: a", "clear: v"], array.UsedBy);
        Assert.Equal(new ArrayCellView("0", PreviousValue: "1"), array.Cells[0]);
    }

    [Fact]
    public void Build_ArrayNothingRefersTo_IsNotDrawn()
    {
        var view = View("int[] a = { 1 };\na = new int[2];", 2);

        Assert.Equal("#2", Assert.Single(view.Arrays).Label);
    }

    [Fact]
    public void Build_Strings_AreDrawnOnePerObject()
    {
        var view = View(
            "String a = \"hi\";\nString b = a;\nString h = \"h\";\nString c = h + \"i\";\nString[] s = { c };", 5);

        Assert.Equal(["\"hi\"", "\"h\"", "\"hi\""], view.Texts.Select(text => text.Text));
        Assert.Equal(["a, b", "h", "c, #1[0]"], view.Texts.Select(text => string.Join(", ", text.UsedBy)));
    }
}
