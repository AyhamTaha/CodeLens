using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;

namespace CodeLens.Core.Tests.Execution;

/// <summary>
/// The history keeps every state, so the text a run stores is limited in total
/// (specification section 9).
/// </summary>
public sealed class StoredTextTests
{
    private static ExecutionLimits Limit(int length) => new() { MaxStoredTextLength = length };

    [Theory]
    [InlineData("String a = \"abc\";", 3)]
    [InlineData("String a = \"abc\";\nString b = a;", 6)]
    [InlineData("String a = \"ab\";\na = \"cde\";", 5)]
    [InlineData("String a = \"ab\";\na += \"c\";", 5)]
    [InlineData("String[] a = { \"ab\", \"cde\" };", 5)]
    [InlineData("String[] a = new String[100];", 0)]
    [InlineData("String[] a = new String[3];\na[1] = \"abcd\";", 4)]
    [InlineData("int n = 123456;\ndouble d = 1.5;\nboolean b = true;\nint[] a = { 1, 2 };", 0)]
    [InlineData("System.out.println(\"abc\" + \"def\");", 0)]
    public void Run_CountsTheTextItStores(string source, int expected)
    {
        var state = TestPrograms.Debug(source).RunToEnd();

        Assert.Equal(ExecutionStatus.Completed, state.Status);
        Assert.Equal(expected, state.StoredTextLength);
    }

    [Fact]
    public void Step_ExactlyAtTheLimit_Completes()
    {
        var state = TestPrograms.Debug("String a = \"abc\";\nString b = \"de\";", Limit(5)).RunToEnd();

        Assert.Equal(ExecutionStatus.Completed, state.Status);
    }

    [Theory]
    [InlineData("String a = \"abc\";\nString b = \"def\";")]
    [InlineData("String a = \"abc\";\na = \"def\";")]
    [InlineData("String a = \"abc\";\nString[] b = { \"d\", \"ef\" };")]
    [InlineData("String[] a = { \"abc\" };\na[0] = \"def\";")]
    public void Step_OverTheLimit_FaultsWithoutStoringAnything(string source)
    {
        var session = TestPrograms.Debug(source, Limit(5));
        session.StepForward();
        var before = session.Current;

        session.StepForward();
        var after = session.Current;

        Assert.Equal(ExecutionStatus.Faulted, after.Status);
        Assert.Equal(DiagnosticCodes.TooMuchStoredText, after.Error!.Code);
        Assert.Equal(2, after.Error.Span.Line);
        Assert.Equal(before.Scopes.SelectMany(s => s.Variables), after.Scopes.SelectMany(s => s.Variables));
        Assert.Equal(3, after.StoredTextLength);
        Assert.Null(after.Change);
        Assert.False(session.CanStepForward);
    }

    [Fact]
    public void SubmitInput_Text_IsCounted()
    {
        var session = TestPrograms.Debug("String s = input.nextLine();");
        session.StepForward(); // creates the Scanner
        session.StepForward(); // asks for input

        session.SubmitInput("hello");

        Assert.Equal(5, session.Current.StoredTextLength);
    }

    [Fact]
    public void SubmitInput_OverTheLimit_FaultsWithoutStoringAnything()
    {
        var session = TestPrograms.Debug("String s = input.nextLine();", Limit(4));
        session.StepForward(); // creates the Scanner
        session.StepForward(); // asks for input

        session.SubmitInput("hello");

        Assert.Equal(DiagnosticCodes.TooMuchStoredText, session.Current.Error!.Code);
        Assert.Null(session.Current.Find("s"));
        Assert.Null(session.Current.Pending);
        Assert.Empty(session.Current.Inputs);
        Assert.False(session.CanSubmitInput);
    }

    [Fact]
    public void StepBack_AfterStoringText_RestoresTheTotal()
    {
        var session = TestPrograms.Debug("String a = \"abc\";\nString b = \"de\";");
        session.RunToEnd();

        session.StepBack();

        Assert.Equal(3, session.Current.StoredTextLength);
    }

    /// <summary>The kind of program that reached 368 MB before this limit existed.</summary>
    [Fact]
    public void Run_CopyingLongTextInALoop_StopsBeforeTheHistoryGrowsLarge()
    {
        const string source = """
            String s = "0123456789";
            for (int i = 0; i < 6; i++) {
                s += s;
            }
            while (true) {
                String[] a = { s + "a", s + "b", s + "c", s + "d", s + "e" };
            }
            """;

        var state = TestPrograms.Debug(source).RunToEnd();

        Assert.Equal(DiagnosticCodes.TooMuchStoredText, state.Error!.Code);
        Assert.Contains("1,000,000", state.Error.Message);
        Assert.InRange(state.StoredTextLength, 990_000, 1_000_000);
        Assert.True(state.StepCount < 1_000);
    }
}
