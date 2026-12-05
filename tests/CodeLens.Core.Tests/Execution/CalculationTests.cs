using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Syntax;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Execution;

/// <summary>What the engine reports about how the last step worked out its expressions.</summary>
public sealed class CalculationTests
{
    private static DebugSession After(string body, int steps)
    {
        var session = TestPrograms.Debug(JavaSource.WithInput(body));
        for (var i = 0; i < steps; i++)
        {
            session.StepForward();
        }

        return session;
    }

    // The first step of WithInput creates the Scanner.
    private static IReadOnlyList<Calculation> Last(string body, int steps = 1) => After(body, steps + 1).Calculations;

    private static string[] Parts(Calculation calculation) =>
        [.. calculation.Parts.Select(part => $"{Name(part.Node)}={part.Value.ToText()}")];

    private static string Name(Expression node) => node switch
    {
        NameExpression name => name.Name,
        BinaryExpression binary => binary.Operator.ToString(),
        IndexExpression index => index.ArrayName + "[]",
        _ => node.GetType().Name.Replace("Expression", string.Empty)
    };

    [Fact]
    public void Parts_AreListedInTheOrderJavaWorksThemOut()
    {
        var calculation = Assert.Single(Last("int a = 2; int x = a + 3 * a;", 2));

        Assert.Equal(CalculationRole.Value, calculation.Role);
        Assert.Equal(["a=2", "a=2", "Multiply=6", "Add=8"], Parts(calculation));
        Assert.Equal("8", calculation.Result!.ToText());
    }

    [Fact]
    public void ShortCircuit_LeavesTheRightSideOut()
    {
        var calculation = Assert.Single(Last("int x = 0; boolean b = x > 0 && 10 / x > 1;", 2));

        Assert.Equal(["x=0", "Greater=false", "And=false"], Parts(calculation));
    }

    [Fact]
    public void Conditional_ListsOnlyTheChosenSide()
    {
        var calculation = Assert.Single(Last("int x = 4; int y = x > 0 ? x * 2 : x / 0;", 2));

        Assert.Equal(["x=4", "Greater=true", "x=4", "Multiply=8", "Conditional=8"], Parts(calculation));
    }

    [Theory]
    [InlineData("if (1 < 2) { }", 1, "Condition")]
    [InlineData("System.out.println(1 + 2);", 1, "Printed")]
    [InlineData("switch (1 + 1) { case 2: break; }", 1, "Selector")]
    [InlineData("int[] a = new int[1 + 1];", 1, "Length")]
    [InlineData("int[] a = { 1 + 1, 3, 2 * 2 };", 1, "Element,Element")]
    [InlineData("int[] a = new int[2]; a[0 + 1] = 2 + 3;", 2, "Index,Value")]
    [InlineData("int[] a = new int[2]; a[0 + 1] = input.nextInt();", 2, "Index")]
    [InlineData("int x = input.nextInt();", 1, "")]
    [InlineData("System.out.println();", 1, "")]
    public void EachExpressionOfAStep_IsReportedWithItsRole(string body, int steps, string roles) =>
        Assert.Equal(roles, string.Join(",", Last(body, steps).Select(c => c.Role)));

    [Fact]
    public void AListElement_KnowsItsPosition()
    {
        var calculations = Last("int[] a = { 3, 1 + 1, 5, 2 * 2 };");

        Assert.Equal([1, 3], calculations.Select(calculation => calculation.Position));
    }

    [Fact]
    public void CompoundAssignment_ShowsTheOldValueBeingRead()
    {
        var calculation = Assert.Single(Last("int total = 5; total += 2;", 2));

        Assert.Equal(["total=5", "Add=7"], Parts(calculation));
    }

    [Fact]
    public void AFault_KeepsWhatWasWorkedOutBeforeIt()
    {
        var calculation = Assert.Single(Last("int x = 0; int y = (x + 6) / x;", 2));

        Assert.Equal(["x=0", "Add=6", "x=0"], Parts(calculation));
        Assert.Null(calculation.Result);
    }

    [Fact]
    public void Calculations_FollowTheStateBeingShown()
    {
        var session = After("int a = 1 + 1; int b = a * 5;", 3);
        Assert.Equal("10", Assert.Single(session.Calculations).Result!.ToText());

        session.StepBack();
        Assert.Equal("2", Assert.Single(session.Calculations).Result!.ToText());

        session.StepBack();
        session.StepBack();
        Assert.Empty(session.Calculations);
    }

    [Fact]
    public void AskingForCalculations_ChangesNothing()
    {
        var session = After("int a = 1 + 1;", 2);
        var before = session.Current;

        _ = session.Calculations;

        Assert.Same(before, session.Current);
        Assert.Equal(3 - 1, session.Current.StepCount);
        Assert.Equal(3, session.HistoryLength);
    }

    [Fact]
    public void AnElementReadFromTypedInput_KeepsItsIndexCalculation()
    {
        var session = After("int[] a = new int[2]; a[0 + 1] = input.nextInt();", 3);
        session.SubmitInput("7");

        Assert.Equal(CalculationRole.Index, Assert.Single(session.Calculations).Role);
    }

    [Fact]
    public void AfterTheStepLimit_ThereIsNothingToShow()
    {
        var session = TestPrograms.Debug(JavaSource.Program("int x = 0; while (true) { x++; }"));
        session.RunToEnd();

        Assert.Equal(ExecutionStatus.Faulted, session.Current.Status);
        Assert.Empty(session.Calculations);
    }
}
