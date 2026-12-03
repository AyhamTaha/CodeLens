using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

/// <summary>Input, from the controller to the words and values shown.</summary>
public sealed class InputWorkspaceTests
{
    private const string Program = "int n = input.nextInt();\nSystem.out.println(n * 2);";

    private static WorkspaceController Create(string source = Program)
    {
        var controller = new WorkspaceController(ExecutionLimits.Default);
        controller.Edit(Wrapped.Source(source));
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
        var session = new DebugSession(Wrapped.Compile(source).Program!, ExecutionLimits.Default);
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
        Assert.Equal(new InputRequest("n", "int", "nextInt() takes the next word of the line as a whole number."), view.Input);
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

        await controller.SubmitInputAsync("");

        var request = controller.View.Input!;
        Assert.Equal("The line is empty, so Java keeps waiting.", request.Error);
        Assert.NotNull(request.Suggestion);
        Assert.Contains("still waiting", controller.View.Explanation);
        Assert.Empty(controller.View.Diagnostics);
    }

    [Fact]
    public async Task Submit_WordOfTheWrongKind_StopsTheProgramAsJavaDoes()
    {
        var controller = Waiting();

        await controller.SubmitInputAsync("many");

        Assert.Equal(RunStatus.RuntimeError, controller.View.Status);
        Assert.StartsWith("InputMismatchException", Assert.Single(controller.View.Diagnostics).Message);
        Assert.Null(controller.View.Input);
    }

    [Fact]
    public async Task Submit_MoreThanIsRead_ShowsWhatIsLeftAndUsesItLater()
    {
        var controller = Waiting("int a = input.nextInt();\nint b = input.nextInt();");

        await controller.SubmitInputAsync("3 4");
        Assert.Equal("\" 4\"", controller.View.LeftOnLine);

        controller.Next();

        Assert.Equal(RunStatus.Completed, controller.View.Status);
        Assert.True(controller.View.InputHistory[1].FromEarlierLine);
        Assert.StartsWith("Line 2 took \"4\" from the line already typed, without waiting,",
            controller.View.Explanation);
    }

    [Fact]
    public async Task Next_NextLineAfterNextInt_ExplainsTheEmptyRest()
    {
        var controller = Waiting("int a = input.nextInt();\nString rest = input.nextLine();");

        await controller.SubmitInputAsync("3");
        Assert.Equal("\"\"", controller.View.LeftOnLine);

        controller.Next();

        Assert.StartsWith("Line 2 took the empty rest of the line already typed, without waiting,",
            controller.View.Explanation);
        Assert.Null(controller.View.LeftOnLine);
    }

    [Fact]
    public async Task Submit_DuringRun_ContinuesTheRun()
    {
        var controller = Create();
        await controller.RunAsync(NoWait);
        Assert.Equal(RunStatus.WaitingForInput, controller.View.Status);
        Assert.False(controller.CanPause);

        await controller.SubmitInputAsync("");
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
    [InlineData("int v = input.nextInt();", "a whole number for v")]
    [InlineData("double v = input.nextDouble();", "a number for v")]
    [InlineData("boolean v = input.nextBoolean();", "true or false for v")]
    [InlineData("String v = input.nextLine();", "a line of text for v")]
    [InlineData("int[] v = new int[2];\nv[1] = input.nextInt();", "a whole number for v[1]")]
    public void Explain_Waiting_SaysWhatToType(string source, string phrase)
    {
        var explanation = Waiting(source).View.Explanation!;

        Assert.Contains("is waiting for input", explanation);
        Assert.Contains(phrase, explanation);
    }

    [Theory]
    [InlineData("int v = input.nextInt();", "5", "Line 1 read \"5\" from your line and declared int v with the value 5.")]
    [InlineData("int v = 1;\nv = input.nextInt();", "5", "Line 2 read \"5\" from your line and changed v from 1 to 5.")]
    [InlineData("String v;\nv = input.nextLine();", "hi", "Line 2 read \"hi\" from your line and gave v its first value, \"hi\".")]
    [InlineData("int[] v = new int[2];\nv[1] = input.nextInt();", "0",
        "Line 2 read \"0\" from your line and assigned v[1] the value it already had, 0.")]
    public void Explain_AfterInput_SaysWhatWasStored(string source, string input, string expected)
    {
        Assert.StartsWith(expected, StepExplainer.Explain(Answered(source, input)));
    }

    [Fact]
    public void Build_ElementInput_NamesTheElementInTheHistory()
    {
        var state = Answered("String[] names = new String[2];\nnames[1] = input.nextLine();", " Sam ");

        var view = WorkspaceViewBuilder.Build(state, [], isRunning: false);

        Assert.Equal(new InputEntryView(2, "names[1]", "\" Sam \""), Assert.Single(view.InputHistory));
    }
}
