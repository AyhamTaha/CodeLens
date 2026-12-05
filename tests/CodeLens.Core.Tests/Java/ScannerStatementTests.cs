using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Execution;

namespace CodeLens.Core.Tests.Java;

/// <summary>input.nextLine(); and input.close(); on their own lines. Checked with JDK 21.</summary>
public sealed class ScannerStatementTests
{
    private static string[] Codes(string source) =>
        [.. Compiler.Compile(source).Diagnostics.Select(d => d.Code)];

    private static ExecutionState Answer(DebugSession session, params string[] lines)
    {
        foreach (var line in lines)
        {
            session.RunToEnd();
            session.SubmitInput(line);
        }

        return session.RunToEnd();
    }

    [Fact]
    public void LoneNextLine_AfterNextInt_ThrowsAwayTheRestOfThatLine()
    {
        var session = TestPrograms.Debug(JavaSource.WithInput(
            "int n = input.nextInt(); input.nextLine(); String s = input.nextLine(); " +
            "System.out.println(n + \"|\" + s);"));

        var state = Answer(session, "5 extra", "hello");

        Assert.Equal("5|hello\n", state.OutputText);
        Assert.Equal([("n", "5"), (null, " extra"), ("s", "hello")],
            state.Inputs.Select(input => (input.Variable, input.Text)));
    }

    [Fact]
    public void LoneNextLine_WithNothingTyped_WaitsAndStoresNothing()
    {
        var session = TestPrograms.Debug(JavaSource.WithInput("input.nextLine(); int x = 1;"));
        var waiting = session.RunToEnd();
        Assert.Equal(ExecutionStatus.WaitingForInput, waiting.Status);
        Assert.Null(waiting.Pending!.Variable);

        session.SubmitInput("anything");

        Assert.Null(session.Current.Change);
        Assert.Null(session.Current.Received!.Variable);
        Assert.Null(session.Current.InputBuffer);
        Assert.Equal(0, session.Current.StoredTextLength);
        Assert.Equal(ExecutionStatus.Completed, session.RunToEnd().Status);
    }

    [Fact]
    public void StepBack_OverALoneNextLine_BringsTheTypedTextBack()
    {
        var session = TestPrograms.Debug(JavaSource.WithInput("int n = input.nextInt(); input.nextLine();"));
        Answer(session, "5 extra");
        Assert.Null(session.Current.InputBuffer);

        session.StepBack();

        Assert.Equal(" extra", session.Current.InputBuffer);
        Assert.Single(session.Current.Inputs);
    }

    [Fact]
    public void Close_Twice_IsAllowedAndForgetsTheTypedLine()
    {
        var session = TestPrograms.Debug(JavaSource.WithInput(
            "int n = input.nextInt(); input.close(); input.close(); System.out.println(n);"));

        var state = Answer(session, "5 extra");

        Assert.Equal(ExecutionStatus.Completed, state.Status);
        Assert.Equal("5\n", state.OutputText);
        Assert.True(state.ScannerClosed);
        Assert.Null(state.InputBuffer);
    }

    [Fact]
    public void Close_Step_NamesTheScannerAndPreviousReopensIt()
    {
        var session = TestPrograms.Debug(JavaSource.WithInput("input.close();"));
        var state = session.RunToEnd();
        Assert.Equal("input", state.ClosedScanner);

        session.StepBack();

        Assert.False(session.Current.ScannerClosed);
        Assert.Null(session.Current.ClosedScanner);
    }

    [Theory]
    [InlineData("input.close(); int n = input.nextInt();")]
    [InlineData("input.close(); input.nextLine();")]
    [InlineData("int[] a = new int[1]; input.close(); a[9] = input.nextInt();")]
    public void Read_AfterClose_FailsAsInJava(string body)
    {
        var state = TestPrograms.Debug(JavaSource.WithInput(body)).RunToEnd();

        Assert.Equal(ExecutionStatus.Faulted, state.Status);
        Assert.Equal("CL4012", state.Error!.Code);
        Assert.Contains("IllegalStateException: Scanner closed", state.Error.Message);
    }

    [Theory]
    [InlineData("nope.nextLine();", "CL3001")]
    [InlineData("nope.close();", "CL3001")]
    [InlineData("int n = 1; n.close();", "CL3012")]
    [InlineData("input.nextInt();", "CL2006")]
    [InlineData("input.next();", "CL2006")]
    [InlineData("input.close(1);", "CL2001")]
    [InlineData("input.nextLine().length();", "CL2005")]
    [InlineData("for (int i = 0; i < 1; input.close()) { }", "CL2006")]
    public void Mistakes_AreReportedBeforeRunning(string body, string code) =>
        Assert.Equal(code, Codes(JavaSource.WithInput(body)).FirstOrDefault());
}
