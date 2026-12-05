using CodeLens.Core.Debugging;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Execution;
using static CodeLens.Core.Tests.Java.JavaRun;

namespace CodeLens.Core.Tests.Java;

/// <summary>Arrays with two dimensions. Expected output was checked with JDK 21.</summary>
public sealed class TwoDimensionalArrayTests
{
    private const string Grid = "int[][] g = { { 1, 2, 3 }, { 4, 5 } };\n";

    /// <summary>The methods come after main; the statements of main start on line 1.</summary>
    private static string WithMethods(string main, string methods) =>
        "public class Main { public static void main(String[] args) { " + main + "\n}\n" + methods + "\n}";

    private static string Result(string body) => Output(JavaSource.Program(body));

    private static ExecutionState Final(string body) => Run(JavaSource.Program(body));

    private static DebugSession After(string body, int steps)
    {
        var session = TestPrograms.Debug(JavaSource.Program(body));
        for (var i = 0; i < steps; i++)
        {
            session.StepForward();
        }

        return session;
    }

    [Theory]
    [InlineData("int[][] a = new int[2][3]; a[1][2] = 7; System.out.println(a[1][2] + a[0][0]); " +
        "System.out.println(a.length + \" \" + a[1].length);", "7\n2 3\n")]
    [InlineData(Grid + "System.out.println(g[0][2] + g[1][0]); System.out.println(g[1].length);", "7\n2\n")]
    [InlineData(Grid + "g[0][0] += 10; g[0][1]++; g[1][0]--; g[1][1] *= 3; " +
        "System.out.println(g[0][0] + \" \" + g[0][1] + \" \" + g[1][0] + \" \" + g[1][1]);", "11 3 3 15\n")]
    [InlineData(Grid + "int[] row = g[0]; row[0] = 9; System.out.println(g[0][0]); " +
        "System.out.println(row == g[0]);", "9\ntrue\n")]
    [InlineData(Grid + "g[1] = g[0]; g[1][0] = 8; System.out.println(g[0][0]);", "8\n")]
    [InlineData(Grid + "g[1] = new int[4]; System.out.println(g[1].length + \" \" + g[1][3]);", "4 0\n")]
    [InlineData(Grid + "int[] r = { 7 }; g[0] = r; System.out.println(g[0][0]);", "7\n")]
    [InlineData("int[] r = { 5, 6 }; int[][] a = { r, { 1 }, {} }; r[0] = 50; " +
        "System.out.println(a[0][0] + \" \" + a[1][0] + \" \" + a[2].length);", "50 1 0\n")]
    [InlineData("int[][] a = new int[0][5]; System.out.println(a.length);", "0\n")]
    [InlineData("double[][] d = { { 1, 'a' } }; System.out.println(d[0][0] + d[0][1]); d[0][0] = 3; " +
        "System.out.println(d[0][0]);", "98.0\n3.0\n")]
    [InlineData("char[][] c = new char[1][2]; c[0][0] = 'h'; c[0][1] = 'i'; " +
        "System.out.println(\"\" + c[0][0] + c[0][1]);", "hi\n")]
    [InlineData("boolean[][] b = new boolean[1][1]; System.out.println(b[0][0]);", "false\n")]
    [InlineData("String[][] s = new String[1][2]; s[0][0] = \"ab\"; System.out.println(s[0][0].length() + \" \" + " +
        "s[0][1]);", "2 null\n")]
    [InlineData(Grid + "for (int[] row : g) { for (int x : row) { System.out.print(x); } System.out.print(\" \"); }",
        "123 45 ")]
    [InlineData(Grid + "int s = 0; for (int i = 0; i < g.length; i++) { for (int j = 0; j < g[i].length; j++) " +
        "{ s += g[i][j]; } } System.out.println(s);", "15\n")]
    [InlineData(Grid + "int i = 0; System.out.println(g[i + 1][g[0][0]]);", "5\n")]
    public void Run_ATwoDimensionalArray_BehavesAsInJava(string body, string expected) =>
        Assert.Equal(expected, Result(body));

    [Fact]
    public void Run_MethodsTakeAndReturnTwoDimensionalArrays() =>
        Assert.Equal("6 3\n", Output(WithMethods(
            "int[][] t = make(3); bump(t); System.out.println(t[2][1] + \" \" + t.length);",
            "static int[][] make(int n) { int[][] r = new int[n][2]; r[2][1] = 5; return r; }\n" +
            "static void bump(int[][] a) { a[2][1]++; }")));

    [Fact]
    public void Run_AMethodThatReplacesTheRow_DoesNotMoveACompoundAssignment() =>
        Assert.Equal("100 11\n", Output(WithMethods(
            "int[][] a = { { 1 } }; int[] first = a[0]; a[0][0] += swap(a); " +
            "System.out.println(a[0][0] + \" \" + first[0]);",
            "static int swap(int[][] a) { a[0] = new int[1]; a[0][0] = 100; return 10; }")));

    [Fact]
    public void Run_AnElementReadBeforeACall_KeepsTheValueItHad() =>
        Assert.Equal("11 100\n", Output(WithMethods(
            "int[][] a = { { 1 } }; System.out.println(a[0][0] + swap(a) + \" \" + a[0][0]);",
            "static int swap(int[][] a) { a[0] = new int[1]; a[0][0] = 100; return 10; }")));

    [Fact]
    public void Run_ABadRowIndex_FailsBeforeTheRestIsWorkedOut()
    {
        var state = Run(WithMethods("int[][] a = new int[2][2]; a[5][0] = loud();",
            "static int loud() { System.out.println(\"called\"); return 1; }"));

        Assert.Equal(DiagnosticCodes.IndexOutOfRange, state.Error!.Code);
        Assert.Equal(string.Empty, state.OutputText);
    }

    [Fact]
    public void Run_ABadElementIndex_FailsAfterTheValueIsWorkedOut()
    {
        var state = Run(WithMethods("int[][] a = new int[2][2]; a[0][5] = loud();",
            "static int loud() { System.out.println(\"called\"); return 1; }"));

        Assert.Equal(DiagnosticCodes.IndexOutOfRange, state.Error!.Code);
        Assert.Equal("called\n", state.OutputText);
    }

    [Theory]
    [InlineData(Grid + "System.out.println(g[2][0]);", "'g' of length 2")]
    [InlineData(Grid + "System.out.println(g[1][2]);", "'g[1]' of length 2")]
    [InlineData(Grid + "g[1][-1] = 0;", "'g[1]' of length 2")]
    [InlineData(Grid + "g[2] = new int[1];", "'g' of length 2")]
    [InlineData(Grid + "g[1][7] += 1;", "'g[1]' of length 2")]
    public void Run_AnIndexOutsideItsArray_NamesThatArray(string body, string named)
    {
        var state = Final(body);

        Assert.Equal(DiagnosticCodes.IndexOutOfRange, state.Error!.Code);
        Assert.Contains(named, state.Error.Message);
    }

    [Fact]
    public void Run_ReadingIntoAnElement_StoresIt() =>
        Assert.Equal("7 9\n", Output(JavaSource.WithInput(
            "int[][] a = new int[2][2]; a[1][0] = input.nextInt(); a[0][1] = input.nextInt(); " +
            "System.out.println(a[1][0] + \" \" + a[0][1]);"), "7", "9"));

    [Fact]
    public void Run_ReadingIntoAMissingElement_FailsAfterTheLineIsTyped()
    {
        var state = Run(JavaSource.WithInput("int[][] a = new int[1][1]; a[0][3] = input.nextInt();"), "4");

        Assert.Equal(DiagnosticCodes.IndexOutOfRange, state.Error!.Code);
        Assert.Contains("'a[0]'", state.Error.Message);
    }

    [Theory]
    [InlineData("int[][] a = new int[101][1];")]
    [InlineData("int[][] a = new int[1][101];")]
    [InlineData("int[][] a = new int[100][11];")]
    [InlineData("int[][] a = new int[-1][2];")]
    [InlineData("int[][] a = new int[0][-1];")]
    public void Run_ALengthOutsideTheLimits_Stops(string body) =>
        Assert.Equal(DiagnosticCodes.BadArrayLength, Final(body).Error!.Code);

    [Fact]
    public void Run_TheLargestAllowedArray_IsCreated() =>
        Assert.Equal("10 100\n",
            Result("int[][] a = new int[10][100]; System.out.println(a.length + \" \" + a[9].length);"));

    [Fact]
    public void Run_CreatingArraysWithoutEnd_IsStoppedBeforeMemoryRunsOut()
    {
        var state = Final("while (true) { int[][] a = new int[10][100]; }");

        Assert.Equal(DiagnosticCodes.BadArrayLength, state.Error!.Code);
        Assert.Contains("during this run", state.Error.Message);
    }

    [Fact]
    public void Run_CreatingOneDimensionalArraysWithoutEnd_StillReachesTheStepLimit() =>
        Assert.Equal(DiagnosticCodes.StepLimitReached,
            Final("while (true) { int[] a = new int[100]; }").Error!.Code);

    [Fact]
    public void Run_CallsInsideTheIndexesAndLengths_AreEachMadeOnce() =>
        Assert.Equal("one\none\none\n2 3 5\n", Output(WithMethods(
            "int[][] a = new int[2][one() + 2]; a[one()][2] += 5; int[][] b = { { 1, one() + 1 } }; " +
            "System.out.println(b[0][1] + \" \" + a[0].length + \" \" + a[1][2]);",
            "static int one() { System.out.println(\"one\"); return 1; }")));

    [Fact]
    public void Run_ARowIndexFromACall_IsKeptWhileWaitingForInput() =>
        Assert.Equal("8\n", Output("import java.util.Scanner; " + WithMethods(
            "Scanner input = new Scanner(System.in); int[][] a = new int[2][2]; a[last(a)][0] = input.nextInt(); " +
            "System.out.println(a[1][0]);",
            "static int last(int[][] a) { return a.length - 1; }"), "8"));

    [Fact]
    public void Run_AMissingRowForANewArray_FailsWithTheRowsAsTheyWere()
    {
        var state = Final(Grid + "g[5] = new int[2];");

        Assert.Equal(DiagnosticCodes.IndexOutOfRange, state.Error!.Code);
        Assert.Equal(3, state.Heap.Count);
    }

    [Fact]
    public void Step_WritingAnElement_SaysWhichRowAndPlace()
    {
        var session = After("int[][] a = new int[2][3];\n a[1][2] = 7;", 2);

        var state = session.Current;

        Assert.Equal(1, state.Change!.Row);
        Assert.Equal(2, state.Change.Index);
        Assert.Equal("a", state.Change.Name);
        // #1 is the array of rows, #2 and #3 are the rows.
        Assert.Equal(3, state.Change.Object);
        Assert.Equal(new ElementRead("a", 1, 1), Assert.Single(state.Reads));
    }

    [Fact]
    public void Step_ReadingAnElement_ReadsTheRowAndThenTheElement()
    {
        var session = After(Grid + "int x = g[1][0];", 2);

        Assert.Equal([new ElementRead("g", 1, 1), new ElementRead("g[1]", 0, 3)], session.Current.Reads);
    }

    [Fact]
    public void StepBack_AfterWritingAnElement_RestoresTheRow()
    {
        var session = After(Grid + "g[1][1] = 50;", 2);
        var written = session.Current;

        session.StepBack();

        Assert.Equal(new IntValue(5), session.Current.Heap[2].Elements[1]);
        Assert.Equal(new IntValue(50), written.Heap[2].Elements[1]);
    }

    [Theory]
    [InlineData("int[][][] a = new int[1][1][1];", DiagnosticCodes.NotSupported)]
    [InlineData("int[][] a = new int[3][];", DiagnosticCodes.NotSupported)]
    [InlineData("int[][] a = new int[2][2][2];", DiagnosticCodes.NotSupported)]
    [InlineData("int[][] a = new int[2][2]; a[0][0][0] = 1;", DiagnosticCodes.NotSupported)]
    [InlineData("int[][] a = new int[2][2]; int x = a[0][0][0];", DiagnosticCodes.NotSupported)]
    [InlineData("int[][] a = new int[3];", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[] a = new int[2][2];", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[][] a = new double[2][2];", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[][] a = { 1, 2 };", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[] a = { { 1 } };", DiagnosticCodes.ArrayMisuse)]
    [InlineData("int[][] a = { { 1.5 } };", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[][] a = new int[2][2]; int x = a[0];", DiagnosticCodes.ArrayMisuse)]
    [InlineData("int[][] a = new int[2][2]; System.out.println(a[0]);", DiagnosticCodes.ArrayMisuse)]
    [InlineData("int[][] a = new int[2][2]; a[0] += 1;", DiagnosticCodes.ArrayMisuse)]
    [InlineData("int[][] a = new int[2][2]; a[0]++;", DiagnosticCodes.ArrayMisuse)]
    [InlineData("int[][] a = new int[2][2]; a[0] = 5;", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[][] a = new int[2][2]; double[] d = a[0];", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[] a = new int[2]; a[0][0] = 1;", DiagnosticCodes.NotAnArray)]
    [InlineData("int[] a = new int[2]; int x = a[0][0];", DiagnosticCodes.NotAnArray)]
    [InlineData("int[] a = new int[2]; int x = a[0].length;", DiagnosticCodes.NotAnArray)]
    [InlineData("int[][] a = new int[2][2]; a[0][\"x\".length()][0] = 1;", DiagnosticCodes.NotSupported)]
    [InlineData("int[][] a = new int[2][2]; for (int x : a) { }", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[][] a = new int[2][2]; a[1.5][0] = 1;", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[][] a = new int[2][2]; a[0][true] = 1;", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[][] a = new int[2][2]; int k; a[0][k] = 1;", DiagnosticCodes.NotInitialized)]
    [InlineData("int k; int[][] a = { { k } };", DiagnosticCodes.NotInitialized)]
    [InlineData("int k; int[][] a = new int[1][k];", DiagnosticCodes.NotInitialized)]
    public void Compile_WhatCodeLensCannotRun_IsRefused(string body, string code) =>
        Assert.Contains(code, Codes(JavaSource.Program(body)));
}
