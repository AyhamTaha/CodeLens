using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

public sealed class WorkspaceControllerTests
{
    private const string Program = """
        int total = 1;
        total += 2;
        System.out.println(total);
        """;

    private static WorkspaceController Create(string source = Program)
    {
        var controller = new WorkspaceController(ExecutionLimits.Default);
        controller.Edit(Wrapped.Source(source));
        return controller;
    }

    private static Task NoWait(CancellationToken token) => Task.CompletedTask;

    private static Task WaitForever(CancellationToken token) => Task.Delay(Timeout.Infinite, token);

    [Fact]
    public void New_Controller_HasSampleProgramAndIsNotStarted()
    {
        var controller = new WorkspaceController(ExecutionLimits.Default);

        Assert.NotEmpty(controller.Source);
        Assert.Equal(RunStatus.NotStarted, controller.View.Status);
        Assert.True(controller.CanStepForward);
        Assert.True(controller.CanRun);
        Assert.False(controller.CanStepBack);
        Assert.False(controller.CanPause);
        Assert.False(controller.CanReset);
    }

    [Fact]
    public async Task RunAsync_SampleProgram_Finishes()
    {
        var controller = new WorkspaceController(ExecutionLimits.Default);

        await controller.RunAsync(NoWait);

        Assert.Equal(RunStatus.Completed, controller.View.Status);
        Assert.Empty(controller.View.Diagnostics);
    }

    [Fact]
    public void Next_FirstTime_PreparesWithoutExecuting()
    {
        var controller = Create();

        controller.Next();

        Assert.Equal(RunStatus.Ready, controller.View.Status);
        Assert.Equal(1, controller.View.CurrentLine);
        Assert.Equal(0, controller.View.StepNumber);
        Assert.Empty(controller.View.Scopes);
        Assert.False(controller.CanStepBack);
    }

    [Fact]
    public void Next_ToTheEnd_CompletesAndDisablesForward()
    {
        var controller = Create();

        for (var i = 0; i < 4; i++)
        {
            controller.Next();
        }

        Assert.Equal(RunStatus.Completed, controller.View.Status);
        Assert.Equal("3\n", controller.View.Output);
        Assert.Null(controller.View.CurrentLine);
        Assert.False(controller.CanStepForward);
        Assert.False(controller.CanRun);
        Assert.True(controller.CanStepBack);
        Assert.True(controller.CanReset);
    }

    [Fact]
    public void Previous_AfterSteps_RestoresMemory()
    {
        var controller = Create();
        controller.Next();
        controller.Next();
        controller.Next();

        controller.Previous();

        var variable = Assert.Single(Assert.Single(controller.View.Scopes).Variables);
        Assert.Equal("1", variable.Value);
        Assert.Equal(2, controller.View.CurrentLine);
    }

    [Fact]
    public void Reset_AfterSteps_ReturnsToTheStart()
    {
        var controller = Create();
        controller.Next();
        controller.Next();

        controller.Reset();

        Assert.Equal(RunStatus.Ready, controller.View.Status);
        Assert.Empty(controller.View.Scopes);
        Assert.False(controller.CanReset);
    }

    [Fact]
    public void Edit_DuringARun_DiscardsIt()
    {
        var controller = Create();
        controller.Next();
        controller.Next();

        controller.Edit("System.out.println(1);");

        Assert.Equal("System.out.println(1);", controller.Source);
        Assert.Equal(RunStatus.NotStarted, controller.View.Status);
        Assert.Null(controller.View.CurrentLine);
        Assert.Empty(controller.View.Scopes);
    }

    [Fact]
    public void Next_ProgramWithErrors_ShowsThemUntilEdited()
    {
        var controller = Create("int a = 1;\nb = 2;");

        controller.Next();

        Assert.Equal(RunStatus.HasErrors, controller.View.Status);
        Assert.Equal(2, controller.View.ErrorLine);
        Assert.Single(controller.View.Diagnostics);
        Assert.False(controller.CanStepForward);
        Assert.False(controller.CanRun);

        controller.Edit("int a = 1;");

        Assert.Empty(controller.View.Diagnostics);
        Assert.True(controller.CanStepForward);
    }

    [Fact]
    public async Task RunAsync_WholeProgram_WaitsBeforeEveryStepAndRaisesChanged()
    {
        var controller = Create();
        var waits = new List<int>();
        var changes = 0;
        controller.Changed += () => changes++;

        await controller.RunAsync(_ =>
        {
            waits.Add(controller.View.StepNumber);
            return Task.CompletedTask;
        });

        Assert.Equal([0, 1, 2], waits);
        Assert.Equal(RunStatus.Completed, controller.View.Status);
        Assert.True(changes >= 3);
    }

    [Fact]
    public async Task Pause_WhileWaiting_StopsBeforeTheNextStep()
    {
        var controller = Create();
        var run = controller.RunAsync(WaitForever);
        Assert.Equal(RunStatus.Running, controller.View.Status);
        Assert.True(controller.CanPause);
        Assert.False(controller.CanStepForward);
        Assert.False(controller.CanStepBack);
        Assert.False(controller.CanRun);

        controller.Pause();
        await run;

        Assert.Equal(RunStatus.Ready, controller.View.Status);
        Assert.Equal(0, controller.View.StepNumber);
        Assert.False(controller.CanPause);
        Assert.True(controller.CanRun);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EditOrReset_WhileRunning_StopsTheRun(bool edit)
    {
        var controller = Create();
        var run = controller.RunAsync(WaitForever);

        if (edit)
        {
            controller.Edit("System.out.println(1);");
        }
        else
        {
            controller.Reset();
        }

        await run;

        Assert.False(controller.CanPause);
        Assert.Equal(edit ? RunStatus.NotStarted : RunStatus.Ready, controller.View.Status);
    }

    [Fact]
    public async Task RunAsync_RestartedAfterPause_OldRunDoesNotKeepStepping()
    {
        var controller = Create();
        var oldWait = new TaskCompletionSource();
        var first = controller.RunAsync(_ => oldWait.Task);
        controller.Pause();
        var second = controller.RunAsync(WaitForever);

        oldWait.SetResult();
        await first;

        Assert.Equal(0, controller.View.StepNumber);
        Assert.True(controller.CanPause);

        controller.Pause();
        await second;
    }

    [Fact]
    public async Task RunAsync_RuntimeError_StopsAndMarksTheLine()
    {
        var controller = Create("int a = 0;\nSystem.out.println(1 / a);");

        await controller.RunAsync(NoWait);

        Assert.Equal(RunStatus.RuntimeError, controller.View.Status);
        Assert.Equal(2, controller.View.ErrorLine);
        Assert.Null(controller.View.CurrentLine);
        Assert.False(controller.CanStepForward);
        Assert.True(controller.CanStepBack);
    }
}
