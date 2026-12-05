using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Execution;
using static CodeLens.Core.Tests.Java.JavaRun;

namespace CodeLens.Core.Tests.Java;

/// <summary>?: and switch, section 3 of the specification. Expected values were checked with JDK 21.</summary>
public sealed class ConditionalAndSwitchTests
{
    [Theory]
    [InlineData("int a = 3; int b = 7; System.out.println(a > b ? a : b);", "7\n")]
    [InlineData("System.out.println(true ? 1 : 2.0);", "1.0\n")]
    [InlineData("boolean f = false; System.out.println(f ? 'a' : 98);", "b\n")]
    [InlineData("boolean f = false; int k = 98; System.out.println(f ? 'a' : k);", "98\n")]
    [InlineData("boolean f = false; System.out.println(f ? 'a' : 70000);", "70000\n")]
    [InlineData("System.out.println(true ? 'a' : 0);", "a\n")]
    [InlineData("int n = 5; String s = n < 0 ? \"neg\" : n == 0 ? \"zero\" : \"pos\"; System.out.println(s);", "pos\n")]
    [InlineData("int z = 0; System.out.println(z == 0 ? 0 : 10 / z);", "0\n")]
    [InlineData("int x; int y = true ? 1 : x; System.out.println(y);", "1\n")]
    [InlineData("final boolean B = true; char c = B ? 'x' : 'y'; c = true ? 65 : 66; System.out.println(c);", "A\n")]
    [InlineData("double[] d = { 1 > 0 ? 2 : 0.5 }; System.out.println(d[0]);", "2.0\n")]
    [InlineData("boolean t = true; System.out.println(\"v=\" + (t ? 1 : 2.5));", "v=1.0\n")]
    [InlineData("int k = 2; switch (k) { case 1: System.out.print(\"a\"); break; case 2: System.out.print(\"b\"); " +
        "break; default: System.out.print(\"d\"); }", "b")]
    [InlineData("int k = 1; switch (k) { case 1: System.out.print(\"a\"); case 2: System.out.print(\"b\"); " +
        "break; case 3: System.out.print(\"c\"); }", "ab")]
    [InlineData("switch (3) { case 1: case 3: System.out.print(\"odd\"); break; case 2: System.out.print(\"two\"); }",
        "odd")]
    [InlineData("switch (9) { case 1: System.out.print(1); break; default: System.out.print(\"d\"); case 5: " +
        "System.out.print(5); }", "d5")]
    [InlineData("switch (9) { case 1: System.out.print(1); } System.out.print(\".\");", ".")]
    [InlineData("int k = 1; switch (k) { } System.out.print(k);", "1")]
    [InlineData("char c = 'b'; switch (c) { case 'a': System.out.print(1); break; case 98: System.out.print(2); }", "2")]
    [InlineData("switch (97) { case 'a': System.out.print(\"a\"); }", "a")]
    [InlineData("String s = \"no\"; switch (s) { case \"yes\": System.out.print(1); break; case \"n\" + \"o\": " +
        "System.out.print(0); }", "0")]
    [InlineData("final int A = 2; switch (2) { case A + 1: break; case A: System.out.print(A); }", "2")]
    [InlineData("int k = 98; switch (k) { case 1: int y = 1; System.out.println(y); break; case 98: y = 7; " +
        "System.out.println(y); }", "7\n")]
    [InlineData("int k = 1; switch (k) { case 1: int y = 4; case 2: System.out.print(\"ok\"); }", "ok")]
    [InlineData("int k = 1; int x; switch (k) { case 1: x = 1; break; default: x = 2; } System.out.print(x);", "1")]
    [InlineData("int k = 1; int x; switch (k) { case 1: default: x = 3; } System.out.print(x);", "3")]
    [InlineData("for (int i = 0; i < 3; i++) { switch (i) { case 1: continue; default: break; } System.out.print(i); }",
        "02")]
    [InlineData("int i = 0; while (true) { switch (i) { case 3: break; default: i++; continue; } break; } " +
        "System.out.print(i);", "3")]
    [InlineData("switch (1) { case 1: for (int i = 0; i < 9; i++) { if (i == 2) { break; } System.out.print(i); } " +
        "System.out.print(\"x\"); break; }", "01x")]
    [InlineData("int k = 1; switch (k) { case 1: if (k > 0) { int z = 2; System.out.print(z); break; } " +
        "System.out.print(\"no\"); }", "2")]
    [InlineData("for (int i = 0; i < 2; i++) { switch (i) { default: int t = i; System.out.print(t); } }", "01")]
    public void Statements_BehaveAsInJava(string body, string expected) =>
        Assert.Equal(expected, Output(JavaSource.Program(body)));

    [Theory]
    [InlineData("int x = true ? 1 : 2.0;", "CL3003")]
    [InlineData("boolean f = true; char c = f ? 65 : 66;", "CL3003")]
    [InlineData("int x = 1 ? 2 : 3;", "CL3005")]
    [InlineData("System.out.println(true ? 1 : \"a\");", "CL3004")]
    [InlineData("int x = true ? 2;", "CL2001")]
    [InlineData("int x; int y; boolean b = true; y = b ? 1 : x;", "CL3010")]
    [InlineData("int s = true ? input.nextInt() : 0;", "CL2005")]
    [InlineData("switch (true) { }", "CL3014")]
    [InlineData("switch (1.5) { }", "CL3014")]
    [InlineData("switch (1) { case 1: break; case 1: break; }", "CL3015")]
    [InlineData("switch (97) { case 97: break; case 'a': break; }", "CL3015")]
    [InlineData("switch (1) { default: break; default: break; }", "CL3015")]
    [InlineData("int n = 1; switch (1) { case n: break; }", "CL3016")]
    [InlineData("switch (1) { case \"a\": break; }", "CL3003")]
    [InlineData("char c = 'a'; switch (c) { case 98000: break; }", "CL3003")]
    [InlineData("switch (1) { case 1 -> System.out.println(1); }", "CL2006")]
    [InlineData("switch (1) { case 1, 2: break; }", "CL2006")]
    [InlineData("switch (1) { System.out.println(1); }", "CL2001")]
    [InlineData("switch (1) { case 1 break; }", "CL2001")]
    [InlineData("switch (1) { case 1: break; case 2: continue; }", "CL3006")]
    [InlineData("int k = 1; switch (k) { case 1: break; k++; }", "CL3011")]
    [InlineData("int k = 1; int x; switch (k) { case 1: x = 1; break; } System.out.println(x);", "CL3010")]
    [InlineData("int k = 1; switch (k) { case 1: int y = 1; break; case 2: System.out.println(y); }", "CL3010")]
    [InlineData("int k = 1; switch (k) { case 1: int y = 1; break; case 2: int y = 2; }", "CL3002")]
    [InlineData("int k = 1; switch (k) { case 1: int y = 1; } y = 2;", "CL3001")]
    [InlineData("int k = 1; while (true) { switch (k) { case 1: continue; default: continue; } k++; }", "CL3011")]
    [InlineData("case 1: break;", "CL2003")]
    public void Mistakes_AreReportedBeforeRunning(string body, string code) =>
        Assert.Equal(code, Codes(JavaSource.Program(body)).FirstOrDefault());

    [Fact]
    public void Switch_OnAStringThatWasNeverFilled_Fails()
    {
        var state = Run(JavaSource.Program("String[] s = new String[1]; switch (s[0]) { default: }"));

        Assert.Equal("CL4013", state.Error?.Code);
        Assert.Contains("NullPointerException", state.Error!.Message);
    }

    [Fact]
    public void Switch_IsOneStep_AndFallingIntoTheNextCaseIsAnother()
    {
        var session = TestPrograms.Debug(JavaSource.Program(
            "int k = 1;\nswitch (k) {\ncase 1:\n    k = 5;\ncase 2:\n    k = 6;\n}"));
        session.StepForward();

        session.StepForward();
        var chosen = session.Current;
        Assert.Equal(ControlKind.Switch, chosen.Control!.Kind);
        Assert.Equal("case 1", chosen.Control.Label);
        Assert.Equal(4, chosen.NextLine);

        session.StepForward();
        Assert.Equal(5, session.Current.NextLine);

        session.StepForward();
        Assert.Equal(ControlKind.FallThrough, session.Current.Control!.Kind);
        Assert.Equal("case 2", session.Current.Control.Label);
        Assert.Equal(6, session.Current.NextLine);

        Assert.Equal(ExecutionStatus.Completed, session.RunToEnd().Status);
    }

    [Theory]
    [InlineData("switch (7) { case 1: break; default: break; }", "default")]
    [InlineData("switch (7) { case 1: break; }", null)]
    public void Switch_Step_SaysWhichLabelWasChosen(string body, string? label)
    {
        var session = TestPrograms.Debug(JavaSource.Program(body));

        session.StepForward();

        Assert.Equal(label, session.Current.Control!.Label);
    }

    [Fact]
    public void Break_InASwitch_LeavesTheSwitchOnly()
    {
        var session = TestPrograms.Debug(JavaSource.Program(
            "switch (1) { case 1: int y = 1; break; } int z = 2;"));
        session.StepForward();
        session.StepForward();

        session.StepForward();

        Assert.Equal(ControlKind.SwitchBreak, session.Current.Control!.Kind);
        Assert.Single(session.Current.Scopes);
    }

    [Fact]
    public void Switch_JumpingPastADeclaration_ShowsTheVariableWithoutAValue()
    {
        var session = TestPrograms.Debug(JavaSource.Program(
            "switch (2) { case 1: int y = 1; break; case 2: y = 7; }"));

        session.StepForward();

        Assert.Equal("Paused next=1 [int y=?] out=\"\"", session.Current.Describe());
        session.StepBack();
        Assert.Single(session.Current.Scopes);
    }
}
