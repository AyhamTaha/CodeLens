using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;

namespace CodeLens.Core.Tests.Execution;

public sealed class ArrayTests
{
    private static ExecutionState Run(string source) => TestPrograms.Debug(source).RunToEnd();

    private static string Output(string source)
    {
        var state = Run(source);
        Assert.Null(state.Error);
        return state.OutputText;
    }

    private static ArrayValue Array(ExecutionState state, string name) =>
        Assert.IsType<ArrayValue>(state.Find(name)!.Value);

    [Fact]
    public void Run_NewArrays_StartWithDefaultElements()
    {
        var state = Run("""
            int[] i = new int[3];
            double[] d = new double[2];
            bool[] b = new bool[1];
            string[] s = new string[2];
            """);

        Assert.Equal(
            "Completed next=- [int[] i={ 0, 0, 0 }, double[] d={ 0, 0 }, bool[] b={ false }, string[] s={ ,  }] out=\"\"",
            state.Describe());
        Assert.IsType<DoubleValue>(Array(state, "d").Elements[0]);
    }

    [Fact]
    public void Run_ArrayList_EvaluatesAndWidensElements()
    {
        var state = Run("int x = 2;\ndouble[] d = { x, x * 1.5 };");

        Assert.Equal(new Value[] { new DoubleValue(2), new DoubleValue(3) }, Array(state, "d").Elements);
    }

    [Fact]
    public void Step_ArrayDeclaration_IsOneStepAndRecordsTheChange()
    {
        var session = TestPrograms.Debug("int[] a = { 1, 2 };");

        session.StepForward();

        var change = session.Current.Change!;
        Assert.True(change.IsDeclaration);
        Assert.Null(change.Index);
        Assert.Equal("{ 1, 2 }", change.NewValue!.ToText());
        Assert.Equal(1, session.Current.StepCount);
    }

    [Theory]
    [InlineData("int n = 2; int[] a = new int[n + 1]; print(a.Length);", "3\n")]
    [InlineData("int[] a = new int[100]; print(a.Length);", "100\n")]
    [InlineData("int[] a = new int[2]; a[1] = 5; a[0] = a[1] + 1; print(a[0] + a[1]);", "11\n")]
    [InlineData("int[] a = { 10 }; a[0] += 5; a[0] -= 1; a[0] *= 2; a[0] /= 4; a[0] %= 4; print(a[0]);", "3\n")]
    [InlineData("int[] a = { 1, 1 }; a[0]++; a[1]--; write(a[0]); write(a[1]);", "20")]
    [InlineData("double[] d = new double[1]; d[0] = 3; print(d[0] / 2);", "1.5\n")]
    [InlineData("string[] s = { \"a\" }; s[0] += 1; print(s[0]);", "a1\n")]
    [InlineData("int[] a = { 1, 0 }; a[a[1]] += 5; print(a[0]);", "6\n")]
    [InlineData("int[] a = { 3, 1, 2 }; int s = 0; for (int i = 0; i < a.Length; i++) { s += a[i]; } print(s);", "6\n")]
    [InlineData("int[] a = { 3, 1, 2 }; for (int i = 0; i < a.Length; i++) { for (int j = 0; j + 1 < a.Length - i; j++) { if (a[j] > a[j + 1]) { int t = a[j]; a[j] = a[j + 1]; a[j + 1] = t; } } } write(a[0]); write(a[1]); write(a[2]);", "123")]
    [InlineData("for (int i = 0; i < 2; i++) { int[] a = new int[1]; a[0]++; write(a[0]); }", "11")]
    public void Run_ArrayProgram_ProducesExpectedOutput(string source, string expected)
    {
        Assert.Equal(expected, Output(source));
    }

    [Theory]
    [InlineData("int[] a = new int[0];", "0")]
    [InlineData("int n = -3; int[] a = new int[n];", "-3")]
    [InlineData("int[] a = new int[101];", "101")]
    public void Run_BadLength_FailsWithTheLength(string source, string length)
    {
        var state = Run(source);

        Assert.Equal(DiagnosticCodes.BadArrayLength, state.Error!.Code);
        Assert.Contains(length, state.Error.Message);
        Assert.Null(state.Find("a"));
    }

    [Fact]
    public void Run_ListLongerThanTheLimit_Fails()
    {
        var items = string.Join(", ", Enumerable.Repeat("1", 101));

        var state = Run($"int[] a = {{ {items} }};");

        Assert.Equal(DiagnosticCodes.BadArrayLength, state.Error!.Code);
    }

    [Theory]
    [InlineData("a[3] = 1;", 3)]
    [InlineData("a[-1] = 1;", -1)]
    [InlineData("a[3] += 1;", 3)]
    [InlineData("a[5]++;", 5)]
    [InlineData("print(a[3]);", 3)]
    public void Run_IndexOutsideTheArray_FailsAndKeepsTheArray(string statement, int index)
    {
        var state = Run($"int[] a = {{ 1, 2, 3 }};\n{statement}");

        Assert.Equal(DiagnosticCodes.IndexOutOfRange, state.Error!.Code);
        Assert.Equal($"Index {index} is outside the array 'a' of length 3.", state.Error.Message);
        Assert.Equal("Valid indexes are 0 to 2.", state.Error.Suggestion);
        Assert.Equal(2, state.NextLine);
        Assert.Equal("{ 1, 2, 3 }", Array(state, "a").ToText());
        Assert.Null(state.Change);
        Assert.Empty(state.Reads);
    }

    [Theory]
    [InlineData("int[] a = new int[2]; int i; a[i] = 1;")]
    [InlineData("int[] a = new int[2]; int v; a[0] = v;")]
    [InlineData("int n; int[] a = new int[n];")]
    [InlineData("int v; int[] a = { 1, v };")]
    public void Run_UnassignedValueInAnArrayStatement_Fails(string source)
    {
        Assert.Equal(DiagnosticCodes.UnassignedVariable, Run(source).Error!.Code);
    }

    [Fact]
    public void Step_ElementWrite_RecordsIndexAndBothValues()
    {
        var session = TestPrograms.Debug("int[] a = { 4, 4 };\na[1] = 9;");
        session.StepForward();
        var before = session.Current;

        session.StepForward();

        Assert.Equal(new VariableChange("a", new IntValue(4), new IntValue(9), IsDeclaration: false, Index: 1),
            session.Current.Change);
        Assert.Equal("{ 4, 4 }", Array(before, "a").ToText());
        Assert.Equal("{ 4, 9 }", Array(session.Current, "a").ToText());
    }

    [Theory]
    [InlineData("int s = a[2] + a[0] + a[2];", "a2 a0")]
    [InlineData("bool b = false && a[1] > 0;", "")]
    [InlineData("int n = a.Length;", "")]
    [InlineData("a[1] = 7;", "")]
    [InlineData("a[1] += 7;", "a1")]
    [InlineData("a[a[0]] = a[2];", "a0 a2")]
    [InlineData("print(a[1]);", "a1")]
    [InlineData("if (a[0] > a[1]) { }", "a0 a1")]
    [InlineData("int[] copy = { a[2] };", "a2")]
    public void Step_Statement_RecordsTheElementsItRead(string statement, string reads)
    {
        var session = TestPrograms.Debug("int[] a = { 1, 2, 3 };\n" + statement);
        session.StepForward();

        session.StepForward();

        Assert.Equal(reads, string.Join(' ', session.Current.Reads.Select(r => $"{r.Array}{r.Index}")));
    }

    [Fact]
    public void Step_AfterAStepThatRead_ForgetsTheReads()
    {
        var session = TestPrograms.Debug("int[] a = { 1 };\nprint(a[0]);\nprint(1);");
        session.StepForward();
        session.StepForward();

        session.StepForward();

        Assert.Empty(session.Current.Reads);
    }

    [Fact]
    public void StepBack_AfterElementWrites_RestoresEveryElement()
    {
        var session = TestPrograms.Debug("int[] a = { 1, 2 };\na[0] = 9;\na[1] = 8;");
        session.RunToEnd();

        session.StepBack();
        Assert.Equal("{ 9, 2 }", Array(session.Current, "a").ToText());
        session.StepBack();
        Assert.Equal("{ 1, 2 }", Array(session.Current, "a").ToText());
        Assert.Equal("a", session.Current.Change!.Name);
        session.StepBack();
        Assert.Null(session.Current.Find("a"));
    }
}
