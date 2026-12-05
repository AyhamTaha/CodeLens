using CodeLens.Core.Execution;
using CodeLens.Web.Library;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

/// <summary>Which exercises and challenges count as solved.</summary>
public sealed class SolvedProgressTests
{
    private static WorkspaceController Create() => new(ExecutionLimits.Default);

    private static Exercise EvenSum => Challenges.All.Single(e => e.Id == "even-sum");

    private static Exercise EvenOrOdd => Exercises.All.Single(e => e.Id == "even-or-odd");

    private static WorkspaceController Solve(Exercise task)
    {
        var controller = Create();
        controller.Load(task);
        controller.Edit(task.Solution);
        controller.CheckSolution();
        return controller;
    }

    [Fact]
    public void New_HasNothingSolved() => Assert.Empty(Create().Solved);

    [Fact]
    public void Check_ThatPassesEveryRun_MarksTheChallengeSolved() =>
        Assert.Equal(["even-sum"], Solve(EvenSum).Solved);

    [Fact]
    public void Check_ThatPassesEveryRun_MarksAnExerciseToo() =>
        Assert.Equal(["even-or-odd"], Solve(EvenOrOdd).Solved);

    [Fact]
    public void Check_ThatFails_MarksNothing()
    {
        var controller = Create();
        controller.Load(EvenSum);

        controller.CheckSolution();

        Assert.Empty(controller.Solved);
    }

    [Fact]
    public void Edit_AfterSolving_KeepsTheMark()
    {
        var controller = Solve(EvenSum);

        controller.Edit("class Broken {");
        controller.CheckSolution();

        Assert.Equal(["even-sum"], controller.Solved);
    }

    [Fact]
    public void RestoreSolved_AddsKnownTasksToWhatIsAlreadySolved()
    {
        var controller = Solve(EvenSum);
        var changes = 0;
        controller.Changed += () => changes++;

        controller.RestoreSolved(["even-or-odd", "removed-task", "largest"]);

        // "largest" is an example, which cannot be solved.
        Assert.Equal(["even-or-odd", "even-sum"], controller.Solved.Order());
        Assert.Equal(1, changes);
    }

    [Fact]
    public void ClearSolved_ForgetsEveryMarkAndTellsListeners()
    {
        var controller = Solve(EvenSum);
        var changes = 0;
        controller.Changed += () => changes++;

        controller.ClearSolved();

        Assert.Empty(controller.Solved);
        Assert.Equal(1, changes);
        Assert.Equal(EvenSum.Solution, controller.Source);
    }

    [Fact]
    public void Restore_SavedWorkOnAChallenge_BringsTheTaskBack()
    {
        var controller = Create();

        controller.Restore(new SavedWork("class Mine {}", "even-sum"));

        Assert.Same(EvenSum, controller.Lesson);
    }
}
