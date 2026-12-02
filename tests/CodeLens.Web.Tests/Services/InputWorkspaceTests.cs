using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

/// <summary>Input, from the controller to the words and values shown.</summary>
public sealed class InputWorkspaceTests
{
    private const string Program = "int n = readInt();\nprint(n * 2);";

    private static WorkspaceController Create(string source = Program)
    {
        var controller = new WorkspaceController(ExecutionLimits.Default);
        controller.Edit(source);
        return controller;
    }

    private static Task NoWait(CancellationToken token) => Task.CompletedTask;

    private static WorkspaceController Waiting(string source = Program)
    {
        var controller = Create(source);
        controller.Next();
        while (controller.CanStepForward)
        {
            controller.Next();
        }

        return controller;
    }

    private static ExecutionState Answered(string source, params string[] inputs)
    {
        var session = new DebugSession(Compiler.Compile(source).Program!, ExecutionLimits.Default);
        foreach (var input in inputs)
        {
            while (session.CanStepForward)
            {
                session.StepForward();
            }

            session.SubmitInput(input);
        }

        return session.Current;
    }

    [Fact]
    public void Next_OnAReadingLine_AsksAndBlocksStepping()
    {
        var controller = Waiting();

        var view = controller.View;
        Assert.Equal(RunStatus.WaitingForInput, view.Status);
        Assert.Equal(1, view.CurrentLine);
        Assert.Equal(new InputRequest("n", "int"), view.Input);
        Assert.True(controller.CanSubmitInput);
        Assert.False(controller.CanStepForward);
        Assert.False(controller.CanRun);
        Assert.True(controller.CanStepBack);
        Assert.True(controller.CanReset);
    }

    [Fact]
    public async Task Submit_AfterNext_StoresTheValueAndStaysPaused()
    {
        var controller = Waiting();

        await controller.SubmitInputAsync("21");

        Assert.Equal(RunStatus.Paused, controller.View.Status);
        Assert.Null(controller.View.Input);
        Assert.Equal("21", controller.View.Scopes.Single().Variables.Single().Value);
        Assert.Equal(new InputEntryView(1, "n", "\"21\""), Assert.Single(controller.View.InputHistory));
        Assert.Equal(string.Empty, controller.View.Output);
    }

    [Fact]
    public async Task Submit_Rejected_ShowsTheReason()
    {
        var controller = Waiting();

        await controller.SubmitInputAsync("many");

        var request = controller.View.Input!;
        Assert.Equal("\"many\" is not a whole number.", request.Error);
        Assert.NotNull(request.Suggestion);
        Assert.Contains("still waiting", controller.View.Explanation);
        Assert.Empty(controller.View.Diagnostics);
    }

    [Fact]
    public async Task Submit_DuringRun_ContinuesTheRun()
    {
        var controller = Create();
        await controller.RunAsync(NoWait);
        Assert.Equal(RunStatus.WaitingForInput, controller.View.Status);
        Assert.False(controller.CanPause);

        await controller.SubmitInputAsync("x");
        await controller.SubmitInputAsync("4");

        Assert.Equal(RunStatus.Completed, controller.View.Status);
        Assert.Equal("8\n", controller.View.Output);
    }

    [Fact]
    public async Task Submit_AfterSteppingBackFromARunsRequest_DoesNotRunOn()
    {
        var controller = Create("int a = 1;\n" + Program);
        await controller.RunAsync(NoWait);

        controller.Previous();
        Assert.False(controller.CanSubmitInput);
        controller.Next();
        await controller.SubmitInputAsync("4");

        Assert.Equal(RunStatus.Paused, controller.View.Status);
        Assert.Equal(string.Empty, controller.View.Output);
    }

    [Fact]
    public async Task Submit_AfterThePageWasLeftWhileARunWaited_DoesNotRunOn()
    {
        var controller = Create();
        await controller.RunAsync(NoWait);

        controller.Pause(); // What the workspace page does when it is closed.
        await controller.SubmitInputAsync("4");

        Assert.Equal(RunStatus.Paused, controller.View.Status);
        Assert.Equal(string.Empty, controller.View.Output);
    }

    [Fact]
    public async Task Submit_WhenNothingIsAsked_DoesNothing()
    {
        var controller = Create();

        await controller.SubmitInputAsync("4");

        Assert.Equal(RunStatus.NotStarted, controller.View.Status);
    }

    [Theory]
    [InlineData("int v = readInt();", "a whole number for v")]
    [InlineData("double v = readDouble();", "a number for v")]
    [InlineData("bool v = readBool();", "true or false for v")]
    [InlineData("string v = readString();", "some text for v")]
    [InlineData("int[] v = new int[2];\nv[1] = readInt();", "a whole number for v[1]")]
    public void Explain_Waiting_SaysWhatToType(string source, string phrase)
    {
        var explanation = Waiting(source).View.Explanation!;

        Assert.Contains("is waiting for input", explanation);
        Assert.Contains(phrase, explanation);
    }

    [Theory]
    [InlineData("int v = readInt();", "5", "Line 1 read the input and declared int v with the value 5.")]
    [InlineData("int v = 1;\nv = readInt();", "5", "Line 2 read the input and changed v from 1 to 5.")]
    [InlineData("string v;\nv = readString();", "hi", "Line 2 read the input and gave v its first value, \"hi\".")]
    [InlineData("int[] v = new int[2];\nv[1] = readInt();", "0",
        "Line 2 read the input and assigned v[1] the value it already had, 0.")]
    public void Explain_AfterInput_SaysWhatWasStored(string source, string input, string expected)
    {
        Assert.StartsWith(expected, StepExplainer.Explain(Answered(source, input)));
    }

    [Fact]
    public void Build_ElementInput_NamesTheElementInTheHistory()
    {
        var state = Answered("string[] names = new string[2];\nnames[1] = readString();", " Sam ");

        var view = WorkspaceViewBuilder.Build(state, [], isRunning: false);

        Assert.Equal(new InputEntryView(2, "names[1]", "\" Sam \""), Assert.Single(view.InputHistory));
    }
}
