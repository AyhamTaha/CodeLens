using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Execution;

namespace CodeLens.Core.Tests.Debugging;

public sealed class DebugSessionTests
{
    private const string Program = """
        int x = 1;
        System.out.println("a");
        x = 5;
        String s = "new";
        System.out.println(x);
        """;

    [Fact]
    public void NewSession_CanOnlyStepForward()
    {
        var session = TestPrograms.Debug(Program);

        Assert.True(session.CanStepForward);
        Assert.False(session.CanStepBack);
        Assert.Equal(ExecutionStatus.Ready, session.Current.Status);
    }

    [Fact]
    public void StepBack_AtTheStart_DoesNothing()
    {
        var session = TestPrograms.Debug(Program);
        var start = session.Current;

        session.StepBack();

        Assert.Same(start, session.Current);
    }

    [Fact]
    public void StepBack_FromTheEnd_RestoresEveryEarlierState()
    {
        var session = TestPrograms.Debug(Program);
        var forward = new List<string> { session.Current.Describe() };
        while (session.CanStepForward)
        {
            session.StepForward();
            forward.Add(session.Current.Describe());
        }

        var backward = new List<string> { session.Current.Describe() };
        while (session.CanStepBack)
        {
            session.StepBack();
            backward.Add(session.Current.Describe());
        }

        backward.Reverse();
        Assert.Equal(forward, backward);
    }

    [Fact]
    public void StepBack_UndoesAssignmentDeclarationAndOutput()
    {
        var session = TestPrograms.Debug(Program);
        session.RunToEnd();

        session.StepBack();
        Assert.Equal("Paused next=5 [int x=5, String s=new] out=\"a\\n\"", session.Current.Describe());
        session.StepBack();
        Assert.Equal("Paused next=4 [int x=5] out=\"a\\n\"", session.Current.Describe());
        session.StepBack();
        Assert.Equal("Paused next=3 [int x=1] out=\"a\\n\"", session.Current.Describe());
        session.StepBack();
        Assert.Equal("Paused next=2 [int x=1] out=\"\"", session.Current.Describe());
    }

    [Fact]
    public void StepForward_AfterStepBack_ReplaysTheRecordedState()
    {
        var session = TestPrograms.Debug(Program);
        session.StepForward();
        session.StepForward();
        var recorded = session.Current;

        session.StepBack();
        session.StepForward();

        Assert.Same(recorded, session.Current);
    }

    [Fact]
    public void StepBack_FromARuntimeError_RemovesTheError()
    {
        var session = TestPrograms.Debug("int d = 0;\nSystem.out.println(1 / d);");
        session.RunToEnd();
        Assert.Equal(ExecutionStatus.Faulted, session.Current.Status);
        Assert.False(session.CanStepForward);

        session.StepBack();

        Assert.Null(session.Current.Error);
        Assert.True(session.CanStepForward);
        session.StepForward();
        Assert.Equal(ExecutionStatus.Faulted, session.Current.Status);
    }

    [Fact]
    public void StepForward_AfterTheEnd_DoesNotGrowTheHistory()
    {
        var session = TestPrograms.Debug("System.out.println(1);");
        session.RunToEnd();
        var length = session.HistoryLength;

        session.StepForward();

        Assert.Equal(length, session.HistoryLength);
    }

    [Fact]
    public void Reset_ReturnsToTheStartAndForgetsTheHistory()
    {
        var session = TestPrograms.Debug(Program);
        var start = session.Current.Describe();
        session.RunToEnd();

        session.Reset();

        Assert.Equal(start, session.Current.Describe());
        Assert.Equal(1, session.HistoryLength);
        Assert.False(session.CanStepBack);
        session.RunToEnd();
        Assert.Equal("a\n5\n", session.Current.OutputText);
    }

    [Fact]
    public void LongProgram_KeepsOneStatePerStep()
    {
        var source = "int n = 0;\n" + string.Concat(Enumerable.Repeat("n++;\n", 1500));
        var session = TestPrograms.Debug(source);

        var end = session.RunToEnd();

        Assert.Equal(1502, session.HistoryLength);
        Assert.Equal("1500", end.Find("n")!.Value!.ToText());
        for (var i = 0; i < 1000; i++)
        {
            session.StepBack();
        }

        Assert.Equal("500", session.Current.Find("n")!.Value!.ToText());
    }
}
