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
        var session = TestPrograms.Debug("int a = 1;\nint n = input.nextInt();");

        session.StepForward(); // creates the Scanner
        session.StepForward();
        session.StepForward();

        var state = session.Current;
        Assert.Equal(ExecutionStatus.WaitingForInput, state.Status);
        Assert.Equal(2, state.NextLine);
        Assert.Equal(2, state.StepCount);
        Assert.Equal(new PendingInput("n", ScannerMethod.NextInt, null), state.Pending);
        Assert.Null(state.Find("n"));
        Assert.Null(state.Change);
        Assert.False(session.CanStepForward);
        Assert.True(session.CanSubmitInput);
        Assert.True(session.CanStepBack);
    }

    [Theory]
    [InlineData("int v = input.nextInt();\nSystem.out.println(v + 1);", "41", "42\n")]
    [InlineData("int v = input.nextInt();\nSystem.out.println(v);", "  -7 ", "-7\n")]
    [InlineData("int v = input.nextInt();\nSystem.out.println(v);", "+5", "5\n")]
    [InlineData("int v = input.nextInt();\nSystem.out.println(v);", "-2147483648", "-2147483648\n")]
    [InlineData("double v = input.nextDouble();\nSystem.out.println(v * 2);", "2.5", "5.0\n")]
    [InlineData("double v = input.nextDouble();\nSystem.out.println(v);", "-3", "-3.0\n")]
    [InlineData("double v = input.nextInt();\nSystem.out.println(v / 2);", "5", "2.5\n")]
    [InlineData("boolean v = input.nextBoolean();\nSystem.out.println(!v);", "true", "false\n")]
    [InlineData("boolean v = input.nextBoolean();\nSystem.out.println(v);", " false ", "false\n")]
    [InlineData("String v = input.nextLine();\nSystem.out.println(\"[\" + v + \"]\");", " two words ", "[ two words ]\n")]
    [InlineData("String v = input.nextLine();\nSystem.out.println(\"[\" + v + \"]\");", "", "[]\n")]
    [InlineData("int v;\nv = input.nextInt();\nSystem.out.println(v);", "3", "3\n")]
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
        var session = Waiting("int n = input.nextInt();\nSystem.out.println(n);");

        session.SubmitInput("5");

        var state = session.Current;
        Assert.Equal(ExecutionStatus.Paused, state.Status);
        Assert.Equal(2, state.NextLine);
        Assert.Equal(2, state.StepCount);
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
        var session = Waiting("int n = 1;\nn = input.nextInt();");

        session.SubmitInput("9");

        Assert.Equal(new VariableChange("n", new IntValue(1), new IntValue(9), IsDeclaration: false),
            session.Current.Change);
    }

    [Fact]
    public void Submit_ArrayElement_WritesThatElement()
    {
        var session = Waiting("int[] a = { 1, 2 };\nint i = 1;\na[i] = input.nextInt();");
        Assert.Equal(new PendingInput("a", ScannerMethod.NextInt, 1), session.Current.Pending);

        session.SubmitInput("8");

        Assert.Equal(new VariableChange("a", new IntValue(2), new IntValue(8), IsDeclaration: false, 1) { Object = 1 },
            session.Current.Change);
        Assert.Equal("{ 1, 8 }",
            session.Current.ArrayOf((ArrayReference)session.Current.Find("a")!.Value!).ToText());
        Assert.Equal("a", session.Current.Received!.Variable);
        Assert.Equal(1, session.Current.Received.Index);
    }

    [Fact]
    public void Step_ElementIndexThatReadsAnArray_RecordsTheRead()
    {
        var session = Waiting("int[] i = { 0 };\nint[] a = { 1 };\na[i[0]] = input.nextInt();");

        Assert.Equal([new ElementRead("i", 0, 1)], session.Current.Reads);

        session.SubmitInput("2");

        Assert.Equal([new ElementRead("i", 0, 1)], session.Current.Reads);
    }

    [Theory]
    [InlineData("int", "nextInt", "abc")]
    [InlineData("int", "nextInt", "2.5")]
    [InlineData("int", "nextInt", "1,000")]
    [InlineData("int", "nextInt", "2147483648")]
    [InlineData("double", "nextDouble", "2,5")]
    [InlineData("double", "nextDouble", "1d")]
    [InlineData("boolean", "nextBoolean", "yes")]
    [InlineData("boolean", "nextBoolean", "1")]
    public void Submit_TextOfTheWrongKind_StopsTheProgram(string type, string method, string line)
    {
        var session = Waiting($"{type} v = input.{method}();");

        session.SubmitInput(line);

        var state = session.Current;
        Assert.Equal(ExecutionStatus.Faulted, state.Status);
        Assert.Equal(DiagnosticCodes.InputMismatch, state.Error!.Code);
        Assert.NotNull(state.Error.Suggestion);
        Assert.Null(state.Pending);
        Assert.Null(state.Find("v"));
        Assert.Empty(state.Inputs);
        Assert.False(session.CanSubmitInput);
    }

    [Fact]
    public void Submit_TooLongLine_KeepsWaiting()
    {
        var session = Waiting("String s = input.nextLine();");

        session.SubmitInput(new string('x', 1001));

        Assert.Equal(DiagnosticCodes.InputNotAccepted, session.Current.Pending!.Rejection!.Code);

        session.SubmitInput(new string('x', 1000));

        Assert.Equal(ExecutionStatus.Completed, session.Current.Status);
    }

    [Fact]
    public void Submit_ValidTextAfterAnEmptyLine_ClearsTheMessage()
    {
        var session = Waiting("int v = input.nextInt();");
        session.SubmitInput("   ");
        Assert.NotNull(session.Current.Pending!.Rejection);

        session.SubmitInput("4");

        Assert.Null(session.Current.Pending);
        Assert.Equal(2, session.Current.StepCount);
    }

    [Fact]
    public void Step_ValueAlreadyTyped_FinishesWithoutWaiting()
    {
        var session = Waiting("int a = input.nextInt();\nint b = input.nextInt();");
        session.SubmitInput("3 4");
        Assert.Equal(" 4", session.Current.InputBuffer);

        session.StepForward();

        Assert.Equal(ExecutionStatus.Completed, session.Current.Status);
        Assert.Equal("", session.Current.InputBuffer);
        Assert.True(session.Current.Received!.FromEarlierLine);
        Assert.Equal(["3", "4"], session.Current.Inputs.Select(record => record.Text));

        session.StepBack();

        Assert.Equal(" 4", session.Current.InputBuffer);
        Assert.Null(session.Current.Find("b"));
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
        var session = TestPrograms.Debug("int a = 1;\nint n = input.nextInt();\nSystem.out.println(n);");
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
        var session = TestPrograms.Debug("int a = 1;\nint n = input.nextInt();");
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
        var session = Waiting("int n = input.nextInt();");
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
                int n = input.nextInt();
                total += n;
            }
            System.out.println(total);
            """, "1", "2", "3");

        Assert.Equal("6\n", state.OutputText);
        Assert.Equal(["1", "2", "3"], state.Inputs.Select(input => input.Text));
    }

    [Fact]
    public void Run_InputAsALoopHeaderInitializerAndUpdate_Works()
    {
        var state = Run("for (int n = input.nextInt(); n > 0; n = input.nextInt()) {\n    System.out.print(n);\n}", "2", "1", "0");

        Assert.Equal("21", state.OutputText);
        Assert.Equal(ExecutionStatus.Completed, state.Status);
    }

    [Fact]
    public void Run_StepLimitOnAReadingLine_FaultsInsteadOfAsking()
    {
        var session = TestPrograms.Debug("int n = 0;\nn = input.nextInt();", new ExecutionLimits { MaxSteps = 2 });

        var state = session.RunToEnd();

        Assert.Equal(DiagnosticCodes.StepLimitReached, state.Error!.Code);
        Assert.False(session.CanSubmitInput);
    }
}
