using CodeLens.Core.Debugging;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Tests.Execution;

public sealed class InputTests
{
    /// <summary>Runs to the end, answering each request with the next of the given texts.</summary>
    private static ExecutionState Run(string source, params string[] inputs)
    {
        var session = TestPrograms.Debug(source);
        var state = session.RunToEnd();

        foreach (var input in inputs)
        {
            Assert.True(session.CanSubmitInput);
            session.SubmitInput(input);
            state = session.RunToEnd();
        }

        return state;
    }

    private static DebugSession Waiting(string source)
    {
        var session = TestPrograms.Debug(source);
        session.RunToEnd();
        Assert.Equal(ExecutionStatus.WaitingForInput, session.Current.Status);
        return session;
    }

    [Fact]
    public void Step_ReadingLine_WaitsWithoutCountingAStep()
    {
        var session = TestPrograms.Debug("int a = 1;\nint n = readInt();");

        session.StepForward();
        session.StepForward();

        var state = session.Current;
        Assert.Equal(ExecutionStatus.WaitingForInput, state.Status);
        Assert.Equal(2, state.NextLine);
        Assert.Equal(1, state.StepCount);
        Assert.Equal(new PendingInput("n", ScalarType.Int, null), state.Pending);
        Assert.Null(state.Find("n"));
        Assert.Null(state.Change);
        Assert.False(session.CanStepForward);
        Assert.True(session.CanSubmitInput);
        Assert.True(session.CanStepBack);
    }

    [Theory]
    [InlineData("int v = readInt();\nprint(v + 1);", "41", "42\n")]
    [InlineData("int v = readInt();\nprint(v);", "  -7 ", "-7\n")]
    [InlineData("int v = readInt();\nprint(v);", "+5", "5\n")]
    [InlineData("int v = readInt();\nprint(v);", "-2147483648", "-2147483648\n")]
    [InlineData("double v = readDouble();\nprint(v * 2);", "2.5", "5\n")]
    [InlineData("double v = readDouble();\nprint(v);", "-3", "-3\n")]
    [InlineData("double v = readInt();\nprint(v / 2);", "5", "2.5\n")]
    [InlineData("bool v = readBool();\nprint(!v);", "true", "false\n")]
    [InlineData("bool v = readBool();\nprint(v);", " false ", "false\n")]
    [InlineData("string v = readString();\nprint(\"[\" + v + \"]\");", " two words ", "[ two words ]\n")]
    [InlineData("string v = readString();\nprint(\"[\" + v + \"]\");", "", "[]\n")]
    [InlineData("int v;\nv = readInt();\nprint(v);", "3", "3\n")]
    public void Submit_ValidText_StoresTheValue(string source, string input, string output)
    {
        var state = Run(source, input);

        Assert.Null(state.Error);
        Assert.Equal(ExecutionStatus.Completed, state.Status);
        Assert.Equal(output, state.OutputText);
    }

    [Fact]
    public void Submit_Declaration_CompletesTheStepAndRecordsIt()
    {
        var session = Waiting("int n = readInt();\nprint(n);");

        session.SubmitInput("5");

        var state = session.Current;
        Assert.Equal(ExecutionStatus.Paused, state.Status);
        Assert.Equal(2, state.NextLine);
        Assert.Equal(1, state.StepCount);
        Assert.Equal(1, state.ExecutedSpan!.Value.Line);
        Assert.Null(state.Pending);
        Assert.Equal(new VariableChange("n", null, new IntValue(5), IsDeclaration: true), state.Change);
        var record = new InputRecord("n", null, "5", 1);
        Assert.Equal(record, state.Received);
        Assert.Equal([record], state.Inputs);
    }

    [Fact]
    public void Submit_Assignment_RecordsTheOldValue()
    {
        var session = Waiting("int n = 1;\nn = readInt();");

        session.SubmitInput("9");

        Assert.Equal(new VariableChange("n", new IntValue(1), new IntValue(9), IsDeclaration: false),
            session.Current.Change);
    }

    [Fact]
    public void Submit_ArrayElement_WritesThatElement()
    {
        var session = Waiting("int[] a = { 1, 2 };\nint i = 1;\na[i] = readInt();");
        Assert.Equal(new PendingInput("a", ScalarType.Int, 1), session.Current.Pending);

        session.SubmitInput("8");

        Assert.Equal(new VariableChange("a", new IntValue(2), new IntValue(8), IsDeclaration: false, 1),
            session.Current.Change);
        Assert.Equal("{ 1, 8 }", session.Current.Find("a")!.Value!.ToText());
        Assert.Equal("a", session.Current.Received!.Variable);
        Assert.Equal(1, session.Current.Received.Index);
    }

    [Fact]
    public void Step_ElementIndexOutsideTheArray_FaultsBeforeAsking()
    {
        var state = Run("int[] a = { 1 };\na[1] = readInt();");

        Assert.Equal(ExecutionStatus.Faulted, state.Status);
        Assert.Equal(DiagnosticCodes.IndexOutOfRange, state.Error!.Code);
        Assert.Null(state.Pending);
    }

    [Fact]
    public void Step_ElementIndexThatReadsAnArray_RecordsTheRead()
    {
        var session = Waiting("int[] i = { 0 };\nint[] a = { 1 };\na[i[0]] = readInt();");

        Assert.Equal([new ElementRead("i", 0)], session.Current.Reads);

        session.SubmitInput("2");

        Assert.Equal([new ElementRead("i", 0)], session.Current.Reads);
    }

    [Theory]
    [InlineData("int", "")]
    [InlineData("int", "abc")]
    [InlineData("int", "2.5")]
    [InlineData("int", "1,000")]
    [InlineData("int", "2147483648")]
    [InlineData("int", "1 2")]
    [InlineData("double", "")]
    [InlineData("double", "2,5")]
    [InlineData("double", "NaN")]
    [InlineData("double", "Infinity")]
    [InlineData("double", "1e5")]
    [InlineData("bool", "yes")]
    [InlineData("bool", "True")]
    [InlineData("bool", "1")]
    public void Submit_TextOfTheWrongKind_KeepsWaitingAndExplains(string type, string input)
    {
        var reader = type switch { "int" => "readInt", "double" => "readDouble", _ => "readBool" };
        var session = Waiting($"{type} v = {reader}();");
        var length = session.HistoryLength;

        session.SubmitInput(input);

        var state = session.Current;
        Assert.Equal(ExecutionStatus.WaitingForInput, state.Status);
        Assert.Equal(DiagnosticCodes.BadInput, state.Pending!.Rejection!.Code);
        Assert.NotNull(state.Pending.Rejection.Suggestion);
        Assert.Null(state.Error);
        Assert.Null(state.Find("v"));
        Assert.Empty(state.Inputs);
        Assert.Equal(0, state.StepCount);
        Assert.Equal(length, session.HistoryLength);
        Assert.True(session.CanSubmitInput);
    }

    [Fact]
    public void Submit_TooLongText_IsRejected()
    {
        var session = Waiting("string s = readString();");

        session.SubmitInput(new string('x', 1001));

        Assert.Equal(DiagnosticCodes.BadInput, session.Current.Pending!.Rejection!.Code);

        session.SubmitInput(new string('x', 1000));

        Assert.Equal(ExecutionStatus.Completed, session.Current.Status);
    }

    [Fact]
    public void Submit_ValidTextAfterARejection_ClearsTheMessage()
    {
        var session = Waiting("int v = readInt();");
        session.SubmitInput("x");

        session.SubmitInput("4");

        Assert.Null(session.Current.Pending);
        Assert.Equal(1, session.Current.StepCount);
    }

    [Fact]
    public void Submit_WhenNothingWasAsked_DoesNothing()
    {
        var session = TestPrograms.Debug("int a = 1;");
        var before = session.Current;

        session.SubmitInput("5");

        Assert.False(session.CanSubmitInput);
        Assert.Same(before, session.Current);
    }

    [Fact]
    public void StepBack_AfterInput_RestoresTheMomentBeforeTheLineAndReplaysIt()
    {
        var session = TestPrograms.Debug("int a = 1;\nint n = readInt();\nprint(n);");
        session.RunToEnd();
        session.SubmitInput("5");
        var after = session.Current;

        session.StepBack();

        Assert.Equal(ExecutionStatus.Paused, session.Current.Status);
        Assert.Equal(2, session.Current.NextLine);
        Assert.Null(session.Current.Find("n"));
        Assert.Empty(session.Current.Inputs);

        session.StepForward();

        Assert.Same(after, session.Current);
        Assert.False(session.CanSubmitInput);
    }

    [Fact]
    public void StepBack_WhileWaiting_ReturnsToTheSameRequest()
    {
        var session = TestPrograms.Debug("int a = 1;\nint n = readInt();");
        session.RunToEnd();
        var waiting = session.Current;

        session.StepBack();

        Assert.False(session.CanSubmitInput);

        session.StepForward();

        Assert.Same(waiting, session.Current);
    }

    [Fact]
    public void Reset_AfterInput_AsksAgain()
    {
        var session = Waiting("int n = readInt();");
        session.SubmitInput("5");

        session.Reset();
        session.RunToEnd();

        Assert.True(session.CanSubmitInput);
        Assert.Empty(session.Current.Inputs);
    }

    [Fact]
    public void Run_InputInALoop_AsksEveryRoundAndKeepsTheOrder()
    {
        var state = Run("""
            int total = 0;
            for (int i = 0; i < 3; i++) {
                int n = readInt();
                total += n;
            }
            print(total);
            """, "1", "2", "3");

        Assert.Equal("6\n", state.OutputText);
        Assert.Equal(["1", "2", "3"], state.Inputs.Select(input => input.Text));
    }

    [Fact]
    public void Run_InputAsALoopHeaderInitializerAndUpdate_Works()
    {
        var state = Run("for (int n = readInt(); n > 0; n = readInt()) {\n    write(n);\n}", "2", "1", "0");

        Assert.Equal("21", state.OutputText);
        Assert.Equal(ExecutionStatus.Completed, state.Status);
    }

    [Fact]
    public void Run_StepLimitOnAReadingLine_FaultsInsteadOfAsking()
    {
        var session = TestPrograms.Debug("int n = 0;\nn = readInt();", new ExecutionLimits { MaxSteps = 1 });

        var state = session.RunToEnd();

        Assert.Equal(DiagnosticCodes.StepLimitReached, state.Error!.Code);
        Assert.False(session.CanSubmitInput);
    }
}
