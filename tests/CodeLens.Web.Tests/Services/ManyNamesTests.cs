using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

/// <summary>
/// A recursion that passes one grid on under many names gives each row tens of thousands of ways to be
/// reached. Writing them all out at every step would freeze the page.
/// </summary>
public sealed class ManyNamesTests
{
    private const int Parameters = 150;

    private static string Passing()
    {
        var names = Enumerable.Range(0, Parameters).Select(i => $"p{i}").ToList();
        var declared = string.Join(", ", names.Select(name => $"int[][] {name}"));
        var passed = string.Join(", ", names);
        var first = string.Join(", ", names.Select(_ => "g"));
        return "public class Main { public static void main(String[] args) {\nint[][] g = new int[100][1];\n" +
            $"f(90, {first});\n}}\nstatic void f(int n, {declared}) {{\nif (n > 0) {{\nf(n - 1, {passed});\n}}\n" +
            "p0[0][0] = n;\n}\n}";
    }

    /// <summary>The state at the first write to a row, with 91 calls of f waiting.</summary>
    private static ExecutionState Deepest()
    {
        var compiled = Wrapped.Compile(Passing());
        Assert.Empty(compiled.Diagnostics);
        var session = new DebugSession(compiled.Program!, ExecutionLimits.Default);
        while (session.CanStepForward && session.Current.Change?.Object is null)
        {
            session.StepForward();
        }

        Assert.Equal(91, session.Current.Callers.Count);
        return session.Current;
    }

    [Fact]
    public void Users_ARowReachedByTheSameNameInManyCalls_NamesEachWayOnce()
    {
        var users = HeapViewBuilder.Users(Deepest());

        // g from main and each parameter of f, however many calls of f are waiting.
        Assert.Equal(Parameters + 1, users[2].Count);
        Assert.Equal(users[2].Count, users[2].Distinct().Count());
    }

    [Fact]
    public void Explain_AWriteSeenThroughVeryManyNames_NamesAFewAndCountsTheRest()
    {
        var view = WorkspaceViewBuilder.Build(Deepest(), [], isRunning: false);

        Assert.True(view.Explanation!.Length < 1_000, $"{view.Explanation.Length} characters");
        Assert.Contains(" more ", view.Explanation);
    }
}
