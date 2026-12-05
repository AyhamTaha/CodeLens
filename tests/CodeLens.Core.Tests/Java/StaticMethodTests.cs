using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Execution;
using static CodeLens.Core.Tests.Java.JavaRun;

namespace CodeLens.Core.Tests.Java;

/// <summary>
/// Your own static methods, section 4 of the specification: calls, recursion and the call stack.
/// Expected output was checked with JDK 21.
/// </summary>
public sealed class StaticMethodTests
{
    /// <summary>The methods come after main; the statements of main start on line 1.</summary>
    private static string Program(string main, string methods) =>
        "public class Main { public static void main(String[] args) { " + main + "\n}\n" + methods + "\n}";

    private static string Result(string main, string methods) => Output(Program(main, methods));

    private const string Square = "static int square(int x) { return x * x; }";

    private const string Factorial = "static int fact(int n) { if (n <= 1) { return 1; } return n * fact(n - 1); }";

    [Theory]
    [InlineData("System.out.println(square(5));", "25\n")]
    [InlineData("int y = square(2) + square(3); System.out.println(y);", "13\n")]
    [InlineData("System.out.println(square(square(2)));", "16\n")]
    [InlineData("int n = 0; while (square(n) < 10) { n++; } System.out.println(n);", "4\n")]
    [InlineData("for (int i = square(1); i < square(2); i += square(1)) { System.out.print(i); }", "123")]
    [InlineData("int[] a = new int[square(2)]; System.out.println(a.length);", "4\n")]
    [InlineData("int[] a = { square(2), 0 }; a[square(1)] = square(3); System.out.println(a[0] + a[1]);", "13\n")]
    [InlineData("System.out.println(false && square(1) > 0); System.out.println(true ? 7 : square(1));", "false\n7\n")]
    [InlineData("switch (square(2)) { case 4: System.out.println(\"four\"); break; }", "four\n")]
    [InlineData("System.out.println(Math.max(square(3), 2));", "9\n")]
    [InlineData("square(2); System.out.println(1);", "1\n")]
    public void Run_CallInAnyExpression_UsesTheReturnedValue(string main, string expected) =>
        Assert.Equal(expected, Result(main, Square));

    [Fact]
    public void Run_Recursion_UnwindsToTheAnswer() =>
        Assert.Equal("120\n", Result("System.out.println(fact(5));", Factorial));

    [Fact]
    public void Run_TwoRecursiveCallsInOneExpression_AreRunLeftToRight() =>
        Assert.Equal("21\n", Result("System.out.println(fib(8));",
            "static int fib(int n) { if (n < 2) { return n; } return fib(n - 1) + fib(n - 2); }"));

    [Fact]
    public void Run_MethodsCallingEachOther_MayBeDeclaredInAnyOrder() =>
        Assert.Equal("true false\n", Result("System.out.println(isEven(10) + \" \" + isEven(7));",
            "static boolean isEven(int n) { if (n == 0) { return true; } return isOdd(n - 1); }\n" +
            "static boolean isOdd(int n) { if (n == 0) { return false; } return isEven(n - 1); }"));

    [Fact]
    public void Run_MethodsBeforeMain_Work() =>
        Assert.Equal("9\n", Output(
            "public class Main {\n" + Square +
            "\npublic static void main(String[] args) { System.out.println(square(3)); }\n}"));

    [Fact]
    public void Run_Parameter_IsACopyOfTheValue() =>
        Assert.Equal("100 1\n", Result("int n = 1; int m = grow(n); System.out.println(m + \" \" + n);",
            "static int grow(int n) { n = n * 100; return n; }"));

    [Fact]
    public void Run_ArrayParameter_SharesTheArray() =>
        Assert.Equal("10 20\n", Result("int[] a = { 1, 2 }; scale(a); System.out.println(a[0] + \" \" + a[1]);",
            "static void scale(int[] v) { for (int i = 0; i < v.length; i++) { v[i] *= 10; } v = new int[1]; }"));

    [Fact]
    public void Run_ReturnedArray_CanBeKept() =>
        Assert.Equal("3 2\n", Result("int[] a = make(3); System.out.println(a.length + \" \" + a[2]);",
            "static int[] make(int n) { int[] r = new int[n]; for (int i = 0; i < n; i++) { r[i] = i; } return r; }"));

    [Theory]
    [InlineData("int[] a = { 1 }; System.out.println(a[0] + bump(a));", "6\n")]
    [InlineData("int[] a = { 1 }; System.out.println(bump(a) + a[0]);", "10\n")]
    [InlineData("int[] a = { 1 }; a[0] += bump(a); System.out.println(a[0]);", "6\n")]
    [InlineData("int[] a = { 0, 0 }; a[next(a)] += 7; System.out.println(a[0] + \" \" + a[1]);", "1 7\n")]
    public void Run_MethodThatChangesAnArray_KeepsJavasOrderOfEvaluation(string main, string expected) =>
        Assert.Equal(expected, Result(main,
            "static int bump(int[] v) { v[0] = 5; return 5; }\n" +
            "static int next(int[] v) { v[0]++; return 1; }"));

    [Fact]
    public void Run_ValuesAreWidenedForParametersAndResults() =>
        Assert.Equal("98.0 97.0\n", Result("System.out.println(twice('1') + \" \" + same('a'));",
            "static double twice(int x) { return x * 2; }\nstatic double same(char c) { return c; }"));

    [Fact]
    public void Run_ReturnLeavesLoopsAndBlocks() =>
        Assert.Equal("2\n-1\n", Result(
            "int[] a = { 4, 5, 6 }; System.out.println(find(a, 6)); System.out.println(find(a, 9));",
            "static int find(int[] v, int wanted) { for (int i = 0; i < v.length; i++) { " +
            "if (v[i] == wanted) { return i; } } return -1; }"));

    [Fact]
    public void Run_ReturnInMain_EndsTheProgram() =>
        Assert.Equal("1\n", Output(JavaSource.Program(
            "System.out.println(1); if (true) { return; } System.out.println(2);")));

    [Fact]
    public void Step_Call_EntersTheMethodWithItsOwnVariables()
    {
        var session = TestPrograms.Debug(Program("int a = 3;\nint b = square(a);", Square));
        session.StepForward();

        session.StepForward();

        var state = session.Current;
        Assert.Equal(ExecutionStatus.Paused, state.Status);
        Assert.Equal("square", state.Method!.Name);
        Assert.Single(state.Callers);
        Assert.Equal(new IntValue(3), state.Find("x")!.Value);
        Assert.Null(state.Find("a"));
        Assert.Equal("square", state.Called!.Method);
        Assert.Equal(new Value[] { new IntValue(3) }, state.Called.Arguments.ToArray());
        Assert.Equal(4, state.NextLine);
    }

    [Fact]
    public void Step_Return_GoesBackAndThenTheCallersLineFinishes()
    {
        var session = TestPrograms.Debug(Program("int a = 3;\nint b = square(a);", Square));
        session.StepForward();
        session.StepForward();

        session.StepForward();

        var returned = session.Current;
        Assert.Null(returned.Method);
        Assert.Empty(returned.Callers);
        Assert.Equal("square", returned.Returned!.Method);
        Assert.Equal(new IntValue(9), returned.Returned.Value);
        Assert.Equal(2, returned.NextLine);
        Assert.Null(returned.Find("b"));

        session.StepForward();

        Assert.Equal(new IntValue(9), session.Current.Find("b")!.Value);
        Assert.Equal(ExecutionStatus.Completed, session.Current.Status);
        Assert.Equal(4, session.Current.StepCount);
    }

    [Fact]
    public void Step_Back_RestoresTheCallStack()
    {
        var session = TestPrograms.Debug(Program("System.out.println(fact(3));", Factorial));
        while (session.Current.Callers.Count < 3)
        {
            session.StepForward();
        }

        var deepest = session.Current;
        session.StepForward();
        session.StepBack();

        Assert.Same(deepest, session.Current);
        Assert.Equal(new IntValue(1), session.Current.Find("n")!.Value);
        Assert.Equal(new IntValue(3), session.Current.Callers[1].Scopes[0].Find("n")!.Value);
    }

    [Fact]
    public void Step_VoidCallOnItsOwn_ComesBackInOneStep()
    {
        var session = TestPrograms.Debug(Program("hello();\nSystem.out.println(2);",
            "static void hello() {\nSystem.out.println(1);\n}"));

        session.StepForward();
        session.StepForward();
        session.StepForward();

        Assert.Equal("hello", session.Current.Returned!.Method);
        Assert.Null(session.Current.Returned.Value);
        Assert.Equal(2, session.Current.NextLine);
        Assert.Equal("1\n", session.Current.OutputText);

        session.StepForward();

        Assert.Equal(ExecutionStatus.Completed, session.Current.Status);
        Assert.Equal("1\n2\n", session.Current.OutputText);
    }

    [Fact]
    public void Run_RecursionWithoutAnEnd_StopsWithAStackOverflow()
    {
        var state = Run(Program("down(0);", "static void down(int n) { down(n + 1); }"));

        Assert.Equal(DiagnosticCodes.StackOverflow, state.Error!.Code);
        Assert.StartsWith("StackOverflowError", state.Error.Message);
        Assert.Equal(ExecutionLimits.Default.MaxCallDepth, state.Callers.Count);
    }

    [Fact]
    public void Run_DepthUpToTheLimit_IsAllowed() =>
        Assert.Equal("99\n", Result("System.out.println(depth(99));",
            "static int depth(int n) { if (n == 0) { return 0; } return 1 + depth(n - 1); }"));

    [Fact]
    public void Run_FaultInsideAMethod_KeepsTheCallStack()
    {
        var state = Run(Program("System.out.println(half(0));", "static int half(int n) {\nreturn 10 / n;\n}"));

        Assert.Equal(DiagnosticCodes.DivisionByZero, state.Error!.Code);
        Assert.Equal("half", state.Method!.Name);
        Assert.Single(state.Callers);
    }

    [Fact]
    public void Run_ReadingAfterACall_StoresTheLine()
    {
        var state = Run("import java.util.Scanner;\n" +
            "public class Main { public static void main(String[] args) { Scanner input = new Scanner(System.in);\n" +
            "int[] a = new int[2]; a[one()] = input.nextInt(); System.out.println(a[1]); }\n" +
            "static int one() { return 1; } }", "42");

        Assert.Equal("42\n", state.OutputText);
    }

    [Theory]
    [InlineData("missing(1);", "CL3001")]
    [InlineData("println(1);", "CL3001")]
    [InlineData("int y = square();", "CL3013")]
    [InlineData("int y = square(1, 2);", "CL3013")]
    [InlineData("int y = square(2.5);", "CL3003")]
    [InlineData("int y = square(\"2\");", "CL3003")]
    [InlineData("String s = square(2);", "CL3003")]
    [InlineData("int y = nothing();", "CL3013")]
    [InlineData("System.out.println(nothing());", "CL3013")]
    [InlineData("int[] a = { 1 }; int y = square(a);", "CL3007")]
    [InlineData("takes(1);", "CL3003")]
    [InlineData("final int k = 65; initial(k);", "CL3003")]
    [InlineData("return 1;", "CL3003")]
    [InlineData("return; System.out.println(1);", "CL3011")]
    [InlineData("int x; show(x);", "CL3010")]
    public void Check_MisusedCall_IsRejected(string main, string code) =>
        Assert.Equal([code], Codes(Program(main, Square +
            "\nstatic void nothing() { }\nstatic void takes(int[] v) { }\nstatic void initial(char c) { }" +
            "\nstatic void show(int v) { }")));

    [Theory]
    [InlineData("static int f(int n) { if (n > 0) { return 1; } }", "CL3017")]
    [InlineData("static int f(int n) { while (n > 0) { return n; } }", "CL3017")]
    [InlineData("static int f() { return; }", "CL3003")]
    [InlineData("static void f() { return 1; }", "CL3003")]
    [InlineData("static int f() { return \"a\"; }", "CL3003")]
    [InlineData("static int f(int a, int a) { return a; }", "CL3002")]
    [InlineData("static int f(int a) { int a = 1; return a; }", "CL3002")]
    [InlineData("static int f() { return 1; }\nstatic int f(int a) { return a; }", "CL3002")]
    [InlineData("static void main() { }", "CL3002")]
    [InlineData("static int f() { return hidden; }", "CL3001")]
    [InlineData("static int f() { return 1; System.out.println(1); }", "CL3011")]
    [InlineData("static int f() { int x; return x; }", "CL3010")]
    [InlineData("static void f() { Scanner s = new Scanner(System.in); }", "CL3012")]
    [InlineData("void f() { }", "CL2006")]
    public void Check_MisdeclaredMethod_IsRejected(string method, string code) =>
        Assert.Equal([code], Codes("import java.util.Scanner;\n" + Program("int hidden = 1;", method)));

    [Fact]
    public void Check_LoopThatNeverEnds_NeedsNoReturn() =>
        Assert.Empty(Codes(Program("", "static int f() { while (true) { } }")));

    [Fact]
    public void Check_VariableOfMain_SuggestsAParameter()
    {
        var result = Wrapped.Compile(Program("int total = 1;", "static int f() { return total; }"));

        Assert.Contains("parameter", Assert.Single(result.Diagnostics).Suggestion);
    }
}
