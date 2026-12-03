using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;

namespace CodeLens.Core.Tests.Execution;

public sealed class InterpreterTests
{
    private static readonly Interpreter Engine = new(ExecutionLimits.Default);

    [Fact]
    public void Start_NewProgram_IsReadyWithNothingExecuted()
    {
        var state = Engine.Start(TestPrograms.Compile("\nint x = 1;"));

        Assert.Equal("Ready next=2 [] out=\"\"", state.Describe());
        Assert.Equal(0, state.StepCount);
        Assert.Null(state.ExecutedSpan);
        Assert.Null(state.Change);
    }

    [Theory]
    [InlineData("")]
    [InlineData("// nothing here")]
    public void Start_EmptyProgram_IsAlreadyCompleted(string source)
    {
        Assert.Equal(ExecutionStatus.Completed, Engine.Start(TestPrograms.Compile(source)).Status);
    }

    [Fact]
    public void Step_Declaration_AddsTheVariableAndRecordsTheChange()
    {
        var program = TestPrograms.Compile("int x = 2 + 3;\nSystem.out.println(x);");

        var state = Engine.Step(program, Engine.Start(program));

        Assert.Equal("Paused next=2 [int x=5] out=\"\"", state.Describe());
        Assert.Equal(new VariableChange("x", null, new IntValue(5), IsDeclaration: true), state.Change);
        Assert.Equal(1, state.ExecutedSpan!.Value.Line);
    }

    [Fact]
    public void Step_Assignment_RecordsTheOldAndNewValue()
    {
        var program = TestPrograms.Compile("int x = 1; x = 4;");

        var state = Engine.Step(program, Engine.Step(program, Engine.Start(program)));

        Assert.Equal(new VariableChange("x", new IntValue(1), new IntValue(4), IsDeclaration: false), state.Change);
    }

    [Fact]
    public void Step_DoesNotModifyTheStateItWasGiven()
    {
        var program = TestPrograms.Compile("int x = 1;\nx = 2;\nSystem.out.println(x);");
        var first = Engine.Step(program, Engine.Start(program));
        var before = first.Describe();

        var second = Engine.Step(program, first);
        Engine.Step(program, second);

        Assert.Equal(before, first.Describe());
    }

    [Fact]
    public void Step_SameStateTwice_GivesTheSameResult()
    {
        var program = TestPrograms.Compile("int x = 1; x += 2;");
        var first = Engine.Step(program, Engine.Start(program));

        Assert.Equal(Engine.Step(program, first).Describe(), Engine.Step(program, first).Describe());
    }

    [Fact]
    public void Step_AfterCompletion_ReturnsTheSameState()
    {
        var program = TestPrograms.Compile("System.out.println(1);");
        var done = Engine.Step(program, Engine.Start(program));

        Assert.Equal(ExecutionStatus.Completed, done.Status);
        Assert.Same(done, Engine.Step(program, done));
    }

    [Fact]
    public void Step_RuntimeError_KeepsMemoryAndPointsAtTheFailingLine()
    {
        var program = TestPrograms.Compile("int a = 1;\nint b = 0;\nint c = a / b;\nSystem.out.println(c);");
        var state = Engine.Start(program);
        for (var i = 0; i < 3; i++)
        {
            state = Engine.Step(program, state);
        }

        Assert.Equal("Faulted next=3 [int a=1, int b=0] out=\"\" error=CL4002", state.Describe());
        Assert.Equal(3, state.Error!.Span.Line);
        Assert.Null(state.Change);
        Assert.Same(state, Engine.Step(program, state));
    }

    [Theory]
    [InlineData("int x = 1; x %= 0;", "CL4002")]
    [InlineData("int x = 1; x /= 0;", "CL4002")]
    public void Step_InvalidOperation_Faults(string source, string code)
    {
        var state = TestPrograms.Debug(source).RunToEnd();

        Assert.Equal(ExecutionStatus.Faulted, state.Status);
        Assert.Equal(code, state.Error!.Code);
    }

    [Fact]
    public void Step_BeyondTheStepLimit_Faults()
    {
        var limits = new ExecutionLimits { MaxSteps = 2 };

        var state = TestPrograms.Debug("System.out.println(1);\nSystem.out.println(2);\nSystem.out.println(3);", limits).RunToEnd();

        Assert.Equal("Faulted next=3 [] out=\"1\\n2\\n\" error=CL4006", state.Describe());
    }

    [Fact]
    public void Step_ProgramExactlyAtTheStepLimit_Completes()
    {
        var state = TestPrograms.Debug("System.out.println(1);\nSystem.out.println(2);", new ExecutionLimits { MaxSteps = 2 }).RunToEnd();

        Assert.Equal(ExecutionStatus.Completed, state.Status);
    }

    [Fact]
    public void Step_TooMuchOutput_FaultsWithoutAddingIt()
    {
        var limits = new ExecutionLimits { MaxOutputLength = 5 };

        var state = TestPrograms.Debug("System.out.print(\"abc\");\nSystem.out.print(\"def\");", limits).RunToEnd();

        Assert.Equal(DiagnosticCodes.TooMuchOutput, state.Error!.Code);
        Assert.Equal("abc", state.OutputText);
    }
}
