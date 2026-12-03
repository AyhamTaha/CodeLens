using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Execution;

public sealed class ControlFlowTests
{
    private static ExecutionState Run(String source, ExecutionLimits? limits = null) =>
        TestPrograms.Debug(source, limits).RunToEnd();

    private static String Output(String source)
    {
        var state = Run(source);
        Assert.Null(state.Error);
        return state.OutputText;
    }

    private static List<string> Trace(String source)
    {
        var session = TestPrograms.Debug(source);
        var lines = new List<string> { session.Current.Describe() };
        while (session.CanStepForward)
        {
            session.StepForward();
            lines.Add(session.Current.Describe());
        }

        return lines;
    }

    [Fact]
    public void Trace_ForLoop_MatchesTheDesignDocument()
    {
        var trace = Trace("""
            int total = 0;
            for (int i = 1; i <= 2; i++) {
                total += i;
            }
            System.out.println(total);
            """);

        Assert.Equal("""
            Ready next=1 [] out=""
            Paused next=2 [int total=0] out=""
            Paused next=2 [int total=0, int i=1] out=""
            Paused next=3 [int total=0, int i=1] out=""
            Paused next=2 [int total=1, int i=1] out=""
            Paused next=2 [int total=1, int i=2] out=""
            Paused next=3 [int total=1, int i=2] out=""
            Paused next=2 [int total=3, int i=2] out=""
            Paused next=2 [int total=3, int i=3] out=""
            Paused next=5 [int total=3, int i=3] out=""
            Completed next=- [int total=3] out="3\n"
            """.ReplaceLineEndings("\n"), string.Join('\n', trace));
    }

    [Theory]
    [InlineData(5, "big\nend\n")]
    [InlineData(0, "zero\nend\n")]
    [InlineData(-2, "negative\nend\n")]
    public void Run_IfElseChain_TakesOneBranch(int x, String expected)
    {
        var output = Output($$"""
            int x = {{x}};
            if (x > 0) { System.out.println("big"); }
            else if (x == 0) { System.out.println("zero"); }
            else { System.out.println("negative"); }
            System.out.println("end");
            """);

        Assert.Equal(expected, output);
    }

    [Theory]
    [InlineData("if (false) { System.out.println(1); } System.out.println(2);", "2\n")]
    [InlineData("if (true) { } System.out.println(2);", "2\n")]
    [InlineData("if (false) { System.out.println(1); }", "")]
    [InlineData("int i = 0; while (i < 3) { System.out.print(i); i++; }", "012")]
    [InlineData("boolean no = false; while (no) { System.out.print(1); } System.out.print(2);", "2")]
    [InlineData("for (int i = 3; i > 0; i--) { System.out.print(i); }", "321")]
    [InlineData("int i = 0; for (; i < 2;) { System.out.print(i); i++; }", "01")]
    [InlineData("int i = 0; for (i = 5; ; i++) { if (i == 7) { break; } System.out.print(i); }", "56")]
    [InlineData("for (int i = 0; i < 4; i++) { if (i == 1) { continue; } System.out.print(i); }", "023")]
    [InlineData("int i = 0; while (i < 4) { i++; if (i == 2) { continue; } System.out.print(i); }", "134")]
    [InlineData("int i = 0; while (true) { if (i == 2) { break; } i++; } System.out.print(i);", "2")]
    [InlineData("for (int i = 0; i < 2; i++) { for (int j = 0; j < 3; j++) { if (j == 1) { break; } System.out.print(i); System.out.print(j); } }", "0010")]
    [InlineData("for (int i = 0; i < 2; i++) { int j = 0; while (j < 3) { j++; if (j == 2) { continue; } System.out.print(j); } }", "1313")]
    [InlineData("for (int i = 0; i < 2; i++) { System.out.print(i); } for (int i = 5; i < 7; i++) { System.out.print(i); }", "0156")]
    [InlineData("if (true) { int a = 1; System.out.print(a); } if (true) { int a = 2; System.out.print(a); }", "12")]
    [InlineData("int sum = 0; if (true) { while (sum < 10) { sum += 4; } } System.out.print(sum);", "12")]
    public void Run_ControlFlow_ProducesExpectedOutput(String source, String expected)
    {
        Assert.Equal(expected, Output(source));
    }

    [Fact]
    public void Step_DeclarationAtTheEndOfABlock_StaysVisibleUntilTheNextStep()
    {
        var trace = Trace("""
            if (true) {
                int a = 1;
            }
            System.out.println(2);
            """);

        Assert.Equal("Paused next=4 [int a=1] out=\"\"", trace[2]);
        Assert.Equal("Completed next=- [] out=\"2\\n\"", trace[3]);
    }

    [Fact]
    public void Step_DeclarationAsTheLastStatement_IsStillShownWhenFinished()
    {
        var state = Run("if (true) { int a = 1; }");

        Assert.Equal(ExecutionStatus.Completed, state.Status);
        Assert.Equal(new IntValue(1), state.Find("a")!.Value);
        Assert.Equal([ScopeKind.Program, ScopeKind.IfBlock], state.Scopes.Select(s => s.Kind));
    }

    [Fact]
    public void Compile_VariableAssignedOnOnlyOnePathInALoopBody_IsReported()
    {
        var result = Wrapped.Compile("""
            for (int i = 0; i < 2; i++) {
                int x;
                if (i == 0) { x = 7; }
                System.out.println(x);
            }
            """);

        Assert.Equal(DiagnosticCodes.NotInitialized, Assert.Single(result.Diagnostics).Code);
    }

    [Fact]
    public void Step_InsideNestedBlocks_ReportsScopeKinds()
    {
        var session = TestPrograms.Debug("""
            for (int i = 0; i < 1; i++) {
                while (i < 1) {
                    if (false) { } else { int deep = 1; }
                    break;
                }
            }
            """);
        while (session.Current.Find("deep") is null)
        {
            session.StepForward();
        }

        Assert.Equal(
            [ScopeKind.Program, ScopeKind.ForLoop, ScopeKind.ForBody, ScopeKind.WhileBody, ScopeKind.ElseBlock],
            session.Current.Scopes.Select(s => s.Kind));

        session.StepForward(); // break

        Assert.Equal([ScopeKind.Program, ScopeKind.ForLoop, ScopeKind.ForBody], session.Current.Scopes.Select(s => s.Kind));
    }

    [Fact]
    public void Step_Conditions_RecordTheirOutcome()
    {
        var session = TestPrograms.Debug("""
            boolean no = false;
            if (no) { }
            while (no) { }
            for (;;) {
                break;
            }
            for (int i = 0; i < 1; i++) { continue; }
            """);
        var outcomes = new List<ControlOutcome?>();
        while (session.CanStepForward)
        {
            session.StepForward();
            outcomes.Add(session.Current.Control);
        }

        Assert.Equal(
        [
            null, // boolean no = false
            new(ControlKind.If, false),
            new(ControlKind.While, false),
            new(ControlKind.For, null),
            new(ControlKind.Break, null),
            null, // int i = 0
            new(ControlKind.For, true),
            new(ControlKind.Continue, null),
            null, // i++
            new(ControlKind.For, false)
        ], outcomes);
    }

    [Theory]
    [InlineData("while (true) { }")]
    [InlineData("for (;;) { }")]
    [InlineData("for (;;) { continue; }")]
    [InlineData("int i = 0; while (i < 1) { }")]
    public void Run_InfiniteLoop_StopsAtTheStepLimit(String source)
    {
        var session = TestPrograms.Debug(source);

        var state = session.RunToEnd();

        Assert.Equal(DiagnosticCodes.StepLimitReached, state.Error!.Code);
        Assert.Equal(ExecutionLimits.Default.MaxSteps, state.StepCount);
        Assert.Equal(ExecutionLimits.Default.MaxSteps + 2, session.HistoryLength);
    }

    [Fact]
    public void Run_ErrorInACondition_StopsOnThatLine()
    {
        var state = Run("int a = 0;\nwhile (1 / a > 0) { }");

        Assert.Equal(ExecutionStatus.Faulted, state.Status);
        Assert.Equal(DiagnosticCodes.DivisionByZero, state.Error!.Code);
        Assert.Equal(2, state.NextLine);
        Assert.Null(state.Control);
    }

    [Fact]
    public void StepBack_ThroughALoop_RestoresEveryState()
    {
        var session = TestPrograms.Debug("""
            int total = 0;
            for (int i = 0; i < 3; i++) {
                int twice = i * 2;
                if (twice == 2) { continue; }
                total += twice;
            }
            System.out.println(total);
            """);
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
        Assert.EndsWith("out=\"4\\n\"", forward[^1]);
    }
}
