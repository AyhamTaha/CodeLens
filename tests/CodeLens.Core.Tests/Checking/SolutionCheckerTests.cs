using CodeLens.Core.Checking;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Checking;

public sealed class SolutionCheckerTests
{
    private static readonly string Doubler =
        JavaSource.WithInput("int n = input.nextInt();\nSystem.out.println(n * 2);");

    private static TestCase Case(string expected, params string[] inputs) => new([.. inputs], expected);

    private static CheckReport Check(string source, params TestCase[] cases) =>
        SolutionChecker.Check(source, cases, ExecutionLimits.Default);

    [Fact]
    public void Check_ACorrectProgram_PassesEveryCase()
    {
        var report = Check(Doubler, Case("8\n", "4"), Case("-6\n", "-3"));

        Assert.True(report.Passed);
        Assert.Empty(report.CompileErrors);
        Assert.Equal([CaseOutcome.Passed, CaseOutcome.Passed], report.Cases.Select(c => c.Outcome));
    }

    [Fact]
    public void Check_AWrongOutput_FailsThatCaseAndKeepsTheOutput()
    {
        var report = Check(JavaSource.WithInput("int n = input.nextInt();\nSystem.out.println(8);"),
            Case("8\n", "4"), Case("10\n", "5"));

        Assert.False(report.Passed);
        Assert.Equal([CaseOutcome.Passed, CaseOutcome.WrongOutput], report.Cases.Select(c => c.Outcome));
        Assert.Equal("8\n", report.Cases[1].Output);
    }

    [Theory]
    [InlineData("System.out.print(\"a\");\nSystem.out.println();\nSystem.out.print(\"b\");", "a\nb\n")]
    [InlineData("System.out.println(\"a  \");\nSystem.out.println(\"b\");\nSystem.out.println();", "a\nb\n")]
    public void Check_SpacesAtLineEndsAndEmptyLinesAtTheEnd_DoNotMatter(string body, string expected)
    {
        Assert.True(Check(JavaSource.Program(body), Case(expected)).Passed);
    }

    [Theory]
    [InlineData("System.out.println(\"Even\");", "even\n")]
    [InlineData("System.out.println(\" even\");", "even\n")]
    [InlineData("System.out.println();\nSystem.out.println(\"even\");", "even\n")]
    [InlineData("System.out.println(\"even\");\nSystem.out.println(\"even\");", "even\n")]
    public void Check_AnyOtherDifference_Matters(string body, string expected)
    {
        Assert.False(Check(JavaSource.Program(body), Case(expected)).Passed);
    }

    [Fact]
    public void Check_AProgramWithMistakes_IsNotRun()
    {
        var report = Check(JavaSource.Program("int x = ;"), Case("1\n"));

        Assert.False(report.Passed);
        Assert.NotEmpty(report.CompileErrors);
        Assert.Empty(report.Cases);
    }

    [Fact]
    public void Check_ARuntimeError_FailsTheCaseWithTheError()
    {
        var report = Check(JavaSource.WithInput("int n = input.nextInt();\nSystem.out.println(10 / n);"),
            Case("5\n", "2"), Case("0\n", "0"));

        Assert.Equal(CaseOutcome.Stopped, report.Cases[1].Outcome);
        Assert.Equal(DiagnosticCodes.DivisionByZero, report.Cases[1].Error!.Code);
    }

    [Fact]
    public void Check_AnEndlessLoop_IsStoppedByTheStepLimit()
    {
        var report = Check(JavaSource.Program("while (true) { }"), Case("1\n"));

        Assert.Equal(DiagnosticCodes.StepLimitReached, Assert.Single(report.Cases).Error!.Code);
    }

    [Fact]
    public void Check_AProgramThatAsksForMore_FailsTheCase()
    {
        var report = Check(JavaSource.WithInput("int a = input.nextInt();\nint b = input.nextInt();"),
            Case("", "1"));

        Assert.Equal(CaseOutcome.NeededMoreInput, Assert.Single(report.Cases).Outcome);
    }

    [Fact]
    public void Check_OneLineWithTwoNumbers_AnswersTwoReads()
    {
        var source = JavaSource.WithInput(
            "int a = input.nextInt();\nint b = input.nextInt();\nSystem.out.println(a + b);");

        Assert.True(Check(source, Case("7\n", "3 4")).Passed);
    }

    [Fact]
    public void Check_NoCases_DoesNotPass()
    {
        Assert.False(Check(Doubler).Passed);
    }
}
