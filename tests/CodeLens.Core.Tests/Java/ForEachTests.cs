using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Execution;
using static CodeLens.Core.Tests.Java.JavaRun;

namespace CodeLens.Core.Tests.Java;

/// <summary>The for-each loop over an array. Expected output was checked with JDK 21.</summary>
public sealed class ForEachTests
{
    private const string Numbers = "int[] a = { 3, 9, 4 };\n";

    /// <summary>The methods come after main; the statements of main start on line 1.</summary>
    private static string WithMethods(string main, string methods) =>
        "public class Main { public static void main(String[] args) { " + main + "\n}\n" + methods + "\n}";

    private const string PrintEach = Numbers + "for (int x : a) {\n System.out.println(x); }";

    private static DebugSession After(string source, int steps)
    {
        var session = TestPrograms.Debug(source);
        for (var i = 0; i < steps; i++)
        {
            session.StepForward();
        }

        return session;
    }

    [Theory]
    [InlineData("for (int x : a) { System.out.print(x + \" \"); }", "3 9 4 ")]
    [InlineData("for (double x : a) { System.out.print(x + \" \"); }", "3.0 9.0 4.0 ")]
    [InlineData("for (final int x : a) { System.out.print(x); }", "394")]
    [InlineData("for (int x : a) { if (x == 9) { break; } System.out.print(x); }", "3")]
    [InlineData("for (int x : a) { if (x == 9) { continue; } System.out.print(x); }", "34")]
    [InlineData("for (int x : a) { x = x * 10; } System.out.println(a[0] + \" \" + a[1]);", "3 9\n")]
    [InlineData("for (int x : a) { a[2] = 100; System.out.print(x + \" \"); }", "3 9 100 ")]
    [InlineData("for (int x : a) { a = new int[1]; System.out.print(x); } System.out.print(\"|\" + a.length);",
        "394|1")]
    [InlineData("for (int x : a) { for (int y : a) { if (y > x) { System.out.print(x + \"<\" + y + \" \"); } } }",
        "3<9 3<4 4<9 ")]
    [InlineData("for (int x : a) { int twice = x * 2; System.out.print(twice + \" \"); }", "6 18 8 ")]
    [InlineData("for (int x : a) { } for (int x : a) { System.out.print(x); }", "394")]
    public void Run_OverAnIntArray_BehavesAsInJava(string loop, string expected) =>
        Assert.Equal(expected, Output(JavaSource.Program(Numbers + loop)));

    [Theory]
    [InlineData("char[] c = { 'a', 'b' }; for (char x : c) { System.out.print(x); }", "ab")]
    [InlineData("char[] c = { 'a', 'b' }; for (int x : c) { System.out.print(x + \" \"); }", "97 98 ")]
    [InlineData("char[] c = { 'a' }; for (double x : c) { System.out.print(x); }", "97.0")]
    [InlineData("String[] s = { \"hi\", \"yo\" }; for (String w : s) { System.out.print(w.toUpperCase()); }", "HIYO")]
    [InlineData("boolean[] b = new boolean[2]; for (boolean x : b) { System.out.print(x + \" \"); }", "false false ")]
    [InlineData("int[] e = new int[0]; for (int x : e) { System.out.print(x); } System.out.print(\"done\");", "done")]
    public void Run_OverOtherArrays_BehavesAsInJava(string body, string expected) =>
        Assert.Equal(expected, Output(JavaSource.Program(body)));

    [Fact]
    public void Run_OverTheResultOfAMethod_CallsItOnce() =>
        Assert.Equal("made 5 6 ", Output(WithMethods(
            "for (int x : make()) { System.out.print(x + \" \"); }",
            "static int[] make() { System.out.print(\"made \"); int[] r = { 5, 6 }; return r; }")));

    [Fact]
    public void Run_InAMethodThatReturnsFromTheLoop_Works() =>
        Assert.Equal("1 -1\n", Output(WithMethods(
            "int[] a = { 3, 9 }; System.out.println(find(a, 9) + \" \" + find(a, 7));",
            "static int find(int[] a, int wanted) { int i = 0; for (int x : a) { if (x == wanted) { return i; } " +
            "i++; } return -1; }")));

    [Fact]
    public void Run_CallingAMethodInTheBody_KeepsItsPlace() =>
        Assert.Equal("9 81 16 ", Output(WithMethods(
            Numbers + "for (int x : a) { System.out.print(square(x) + \" \"); }",
            "static int square(int n) { return n * n; }")));

    [Fact]
    public void Run_ARecursionInsideTheLoop_KeepsOnePlacePerCall() =>
        Assert.Equal("1212 1212 ", Output(WithMethods(
            "int[] a = { 1, 2 }; walk(a, 1); walk(a, 1);",
            "static void walk(int[] a, int depth) { for (int x : a) { if (depth > 0) { walk(a, 0); } " +
            "else { System.out.print(x); } } if (depth > 0) { System.out.print(\" \"); } }")));

    [Fact]
    public void Step_EachRound_TakesTheNextElement()
    {
        var session = After(JavaSource.Program(PrintEach), 2);

        var state = session.Current;

        Assert.Equal(new ForEachRound("a", Object: 1, Index: 0, Length: 3), state.Control!.Round);
        Assert.Equal(ControlKind.ForEach, state.Control.Kind);
        Assert.True(state.Control.ConditionValue);
        Assert.Equal(new ElementRead("a", 0, 1), Assert.Single(state.Reads));
        Assert.Equal("x", state.Change!.Name);
        Assert.True(state.Change.IsDeclaration);
        Assert.Equal(new IntValue(3), state.Find("x")!.Value);
        Assert.Equal(3, state.NextLine);
    }

    [Fact]
    public void Step_AfterTheLastElement_SaysTheLoopEnded()
    {
        var session = After(JavaSource.Program(PrintEach), 8);

        var state = session.Current;

        Assert.Equal(new ForEachRound("a", Object: 1, Index: 3, Length: 3), state.Control!.Round);
        Assert.False(state.Control.ConditionValue);
        Assert.Empty(state.Reads);
        Assert.Null(state.Find("x"));
        Assert.Single(state.Scopes);
        Assert.Equal(ExecutionStatus.Completed, state.Status);
        Assert.Equal("3\n9\n4\n", state.OutputText);
    }

    [Fact]
    public void Step_BetweenRounds_HighlightsTheLoopHeaderAgain()
    {
        var session = After(JavaSource.Program(PrintEach), 3);

        Assert.Equal(2, session.Current.NextLine);
    }

    [Fact]
    public void StepBack_FromALaterRound_RestoresTheEarlierOne()
    {
        var session = After(JavaSource.Program(PrintEach), 4);
        var second = session.Current.Describe();
        session.StepForward();
        session.StepForward();

        session.StepBack();
        session.StepBack();

        Assert.Equal(second, session.Current.Describe());
        session.StepForward();
        session.StepForward();
        Assert.Equal(new IntValue(4), session.Current.Find("x")!.Value);
    }

    [Fact]
    public void Run_ALoopThatNeverEnds_IsStoppedAtTheStepLimit()
    {
        var state = Run(JavaSource.Program("int[] a = { 1 }; while (true) { for (int x : a) { } }"));

        Assert.Equal(DiagnosticCodes.StepLimitReached, state.Error!.Code);
    }

    [Fact]
    public void Run_ANestedLoopOverLargeArrays_IsStoppedAtTheStepLimit()
    {
        var state = Run(JavaSource.Program(
            "int[] a = new int[100]; for (int x : a) { for (int y : a) { } }"));

        Assert.Equal(DiagnosticCodes.StepLimitReached, state.Error!.Code);
    }

    [Theory]
    [InlineData("String s = \"hi\"; for (char c : s) { }", DiagnosticCodes.NotAnArray)]
    [InlineData("int n = 3; for (int x : n) { }", DiagnosticCodes.NotAnArray)]
    [InlineData("double[] d = { 1 }; for (int x : d) { }", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[] a = { 1 }; for (char x : a) { }", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[] a = { 1 }; for (String x : a) { }", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[] a = { 1 }; for (int[] x : a) { }", DiagnosticCodes.TypeMismatch)]
    [InlineData("int[] a = { 1 }; int x = 0; for (int x : a) { }", DiagnosticCodes.AlreadyDeclared)]
    [InlineData("int[] a = { 1 }; for (int a : a) { }", DiagnosticCodes.AlreadyDeclared)]
    [InlineData("for (int x : x) { }", DiagnosticCodes.UndeclaredName)]
    [InlineData("int[] a = { 1 }; for (int x : a) { } x = 1;", DiagnosticCodes.UndeclaredName)]
    [InlineData("int[] a = { 1 }; for (final int x : a) { x = 2; }", DiagnosticCodes.FinalAssigned)]
    [InlineData("int[] a = { 1 }; for (final int x : a) { x++; }", DiagnosticCodes.FinalAssigned)]
    [InlineData("int[] a = { 1 }; int x; for (x : a) { }", DiagnosticCodes.ExpectedToken)]
    [InlineData("int[] a = { 1 }; for (int x = 0 : a) { }", DiagnosticCodes.ExpectedToken)]
    [InlineData("int[] a = { 1 }; for (int x : a) System.out.println(x);", DiagnosticCodes.BracesRequired)]
    [InlineData("int[] a = { 1 }; for (var x : a) { }", DiagnosticCodes.NotSupported)]
    [InlineData("int[] a = { 1 }; int y; for (int x : a) { y = x; } System.out.println(y);",
        DiagnosticCodes.NotInitialized)]
    [InlineData("int[] a = { 1 }; while (true) { for (int x : a) { break; } } int z = 0;",
        DiagnosticCodes.Unreachable)]
    public void Compile_AForEachJavaWouldRefuse_IsRefused(string body, string code) =>
        Assert.Contains(code, Codes(JavaSource.Program(body)));

    [Theory]
    [InlineData("int[] a = { 1 }; int y; for (int x : a) { y = x; System.out.println(y); }")]
    [InlineData("int[] a = { 1 }; for (int x : a) { final int y = x; } for (int x : a) { int y = 2; }")]
    [InlineData("int[] a = { 1 }; for (int x : a) { x++; System.out.println(x); }")]
    public void Compile_AValidForEach_HasNoDiagnostics(string body) =>
        Assert.Empty(Compiler.Compile(JavaSource.Program(body)).Diagnostics);

    [Fact]
    public void Compile_AReturnOnlyInsideTheLoop_IsMissingAReturn() =>
        Assert.Contains(DiagnosticCodes.MissingReturn, Codes(WithMethods(string.Empty,
            "static int first(int[] a) { for (int x : a) { return x; } }")));

    [Fact]
    public void Compile_OverAString_SaysHowToVisitItsCharacters()
    {
        var diagnostic = Assert.Single(Compiler.Compile(JavaSource.Program(
            "String s = \"hi\"; for (char c : s) { }")).Diagnostics);

        Assert.Contains("charAt", diagnostic.Suggestion);
    }
}
