namespace CodeLens.Core.Tests.Execution;

public sealed class WrittenTextTests
{
    [Fact]
    public void Step_Output_RecordsTheTextOfThatStepOnly()
    {
        var session = TestPrograms.Debug("System.out.println(1);\nSystem.out.print(\"\");\nint a = 2;");

        Assert.Null(session.Current.Written);
        session.StepForward();
        Assert.Equal("1\n", session.Current.Written);
        session.StepForward();
        Assert.Equal("", session.Current.Written);
        session.StepForward();
        Assert.Null(session.Current.Written);
        session.StepBack();
        session.StepBack();
        Assert.Equal("1\n", session.Current.Written);
    }

    [Fact]
    public void Step_FaultAfterOutput_RecordsNoText()
    {
        var state = TestPrograms.Debug("System.out.print(1);\nSystem.out.print(1 / 0);").RunToEnd();

        Assert.NotNull(state.Error);
        Assert.Null(state.Written);
    }
}
