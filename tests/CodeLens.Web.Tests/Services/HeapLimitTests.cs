using Bunit;
using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Components;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

/// <summary>
/// A recursion that makes arrays can keep hundreds of thousands of elements alive within the limits.
/// Drawing them all would freeze the page, so the heap draws a bounded number.
/// </summary>
public sealed class HeapLimitTests
{
    /// <summary>Each call makes one array of 100 and calls again, so eight arrays are alive at the end.</summary>
    private const string EightArrays =
        "public class Main { public static void main(String[] args) { fill(7);\n}\n" +
        "static void fill(int n) {\nint[] a = new int[100];\nif (n > 0) {\nfill(n - 1);\n}\n" +
        "a[0] = n + 1;\n}\n}";

    private static List<WorkspaceView> Run(string source)
    {
        var compiled = Wrapped.Compile(source);
        Assert.Empty(compiled.Diagnostics);
        var session = new DebugSession(compiled.Program!, ExecutionLimits.Default);
        var views = new List<WorkspaceView>();
        while (session.CanStepForward)
        {
            session.StepForward();
            views.Add(WorkspaceViewBuilder.Build(session.Current, [], isRunning: false));
        }

        return views;
    }

    [Fact]
    public void Build_WithMoreElementsThanCanBeDrawn_DrawsTheFirstArraysAndCountsTheRest()
    {
        var fullest = Run(EightArrays).MaxBy(view => view.Arrays.Count + view.HiddenArrays)!;

        Assert.Equal(["#1", "#2", "#3", "#4", "#5", "#6"], fullest.Arrays.Select(array => array.Label));
        Assert.Equal(2, fullest.HiddenArrays);
    }

    [Fact]
    public void Build_AfterWritingAnArrayBeyondTheFirst_StillDrawsIt()
    {
        // The innermost call writes its element first: array #8, while all eight are alive.
        var written = Run(EightArrays)
            .First(view => view.Arrays.Any(array => array.Cells.Any(cell => cell.PreviousValue is not null)));

        Assert.Equal(["#1", "#2", "#3", "#4", "#5", "#8"], written.Arrays.Select(array => array.Label));
        Assert.Equal("was 0", $"was {written.Arrays[^1].Cells[0].PreviousValue}");
        Assert.Equal(2, written.HiddenArrays);
    }

    [Fact]
    public void HeapPanel_WithHiddenArrays_SaysHowMany()
    {
        using var context = new BunitContext();

        var panel = context.Render<HeapPanel>(p => p
            .Add(x => x.Arrays, [])
            .Add(x => x.HiddenArrays, 2));

        Assert.Contains("2 more arrays are in use but not drawn", panel.Markup);
    }

    [Fact]
    public void Build_WithASmallHeap_HidesNothing()
    {
        var views = Run("int[] a = new int[100];\nint[] b = new int[100];");

        Assert.Equal(2, views[^1].Arrays.Count);
        Assert.Equal(0, views[^1].HiddenArrays);
    }

    [Fact]
    public void TextsOf_StringsInHiddenArrays_AreNotListed()
    {
        const string source =
            "public class Main { public static void main(String[] args) { fill(7);\n}\n" +
            "static void fill(int n) {\nString[] a = new String[100];\na[0] = \"in \" + n;\nif (n > 0) {\nfill(n - 1);\n}\n" +
            "}\n}";

        var fullest = Run(source).MaxBy(view => view.Texts.Count)!;

        Assert.Equal(6, fullest.Texts.Count);
    }
}
