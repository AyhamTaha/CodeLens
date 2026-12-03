using CodeLens.Core.Compilation;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Execution;

namespace CodeLens.Core.Tests.Java;

/// <summary>docs/JAVA_SPECIFICATION.md. The expected values were checked with JDK 21.</summary>
public sealed class JavaBehaviourTests
{
    private static ExecutionState Run(string source, params string[] lines)
    {
        var session = TestPrograms.Debug(source);
        var next = 0;
        while (true)
        {
            var state = session.RunToEnd();
            if (state.Status != ExecutionStatus.WaitingForInput || next == lines.Length)
            {
                return state;
            }

            session.SubmitInput(lines[next++]);
        }
    }

    private static string Output(string source, params string[] lines)
    {
        var state = Run(source, lines);
        Assert.Null(state.Error);
        Assert.Equal(ExecutionStatus.Completed, state.Status);
        return state.OutputText;
    }

    private static string[] Codes(string source) =>
        [.. Compiler.Compile(source).Diagnostics.Select(d => d.Code)];

    [Fact]
    public void FullProgram_WithImportAndScanner_Runs()
    {
        const string source = """
            import java.util.Scanner;

            public class Doubler {
                public static void main(String[] args) {
                    Scanner input = new Scanner(System.in);
                    int n = input.nextInt();
                    System.out.println(n * 2);
                }
            }
            """;

        Assert.Equal("42\n", Output(source, "21"));
    }

    [Theory]
    [InlineData("int x = 2147483647; x++; System.out.println(x);", "-2147483648\n")]
    [InlineData("int x = 2147483647; System.out.println(x + 1);", "-2147483648\n")]
    [InlineData("int x = -2147483648; System.out.println(-x);", "-2147483648\n")]
    [InlineData("int x = -2147483648; System.out.println(x / -1);", "-2147483648\n")]
    [InlineData("int x = -2147483648; System.out.println(x % -1);", "0\n")]
    [InlineData("int x = 100000; System.out.println(x * x);", "1410065408\n")]
    [InlineData("System.out.println(7 / -2); System.out.println(-7 % 3);", "-3\n-1\n")]
    [InlineData("System.out.println(1.0 / 0); System.out.println(0.0 / 0);", "Infinity\nNaN\n")]
    [InlineData("System.out.println(-1 / 0.0); System.out.println(5.0 % 0);", "-Infinity\nNaN\n")]
    [InlineData("double d = 100; System.out.println(d);", "100.0\n")]
    [InlineData("System.out.println(10000000.0); System.out.println(9999999.0);", "1.0E7\n9999999.0\n")]
    [InlineData("System.out.println(0.00001); System.out.println(0.001);", "1.0E-5\n0.001\n")]
    [InlineData("System.out.println(0.1 + 0.2);", "0.30000000000000004\n")]
    [InlineData("System.out.println(-0.0); System.out.println(100.0 / 3);", "-0.0\n33.333333333333336\n")]
    [InlineData("System.out.println(-12345678.9);", "-1.23456789E7\n")]
    [InlineData("int i = 5; i += 2.9; System.out.println(i);", "7\n")]
    [InlineData("int i = 5; i -= 7.5; System.out.println(i);", "-2\n")]
    [InlineData("int[] a = { 10 }; a[0] *= 0.25; System.out.println(a[0]);", "2\n")]
    [InlineData("System.out.println(\"a\" + 1 + 2); System.out.println(1 + 2 + \"a\");", "a12\n3a\n")]
    [InlineData("System.out.print(\"x\"); System.out.print(true); System.out.println(); System.out.print(1.5);",
        "xtrue\n1.5")]
    [InlineData("String[] s = new String[2]; System.out.println(s[0] + \"!\");", "null!\n")]
    [InlineData("int[] a = new int[0]; System.out.println(a.length);", "0\n")]
    [InlineData("boolean[] b = new boolean[1]; double[] d = new double[1]; System.out.println(b[0] + \" \" + d[0]);",
        "false 0.0\n")]
    [InlineData("int i = 0; do { i++; } while (i < 3); System.out.println(i);", "3\n")]
    [InlineData("int i = 9; do { i++; } while (i < 3); System.out.println(i);", "10\n")]
    [InlineData("int i = 0; int n = 0; do { i++; if (i == 2) { continue; } n += i; } while (i < 4); System.out.println(n);",
        "8\n")]
    [InlineData("int i = 0; do { i++; if (i == 2) { break; } } while (true); System.out.println(i);", "2\n")]
    [InlineData("int i = 0; ++i; ++i; --i; System.out.println(i);", "1\n")]
    [InlineData("for (int i = 0; i < 3; ++i) { System.out.print(i); }", "012")]
    [InlineData("final int N = 3; int[] a = new int[N]; a[N - 1] = N; System.out.println(a[2]);", "3\n")]
    [InlineData("int x; if (true) { x = 1; } System.out.println(x);", "1\n")]
    [InlineData("int x; boolean b = false; if (b) { x = 1; } else { x = 2; } System.out.println(x);", "2\n")]
    [InlineData("int x; while (true) { x = 4; break; } System.out.println(x);", "4\n")]
    [InlineData("int x; do { x = 5; } while (x < 3); System.out.println(x);", "5\n")]
    public void Statements_BehaveAsInJava(string body, string expected) =>
        Assert.Equal(expected, Output(JavaSource.Program(body)));

    [Theory]
    [InlineData("System.out.println(1 / 0);", "CL4002", "ArithmeticException")]
    [InlineData("int z = 0; System.out.println(5 % z);", "CL4002", "ArithmeticException")]
    [InlineData("int[] a = new int[3]; a[3] = 1;", "CL4004", "ArrayIndexOutOfBoundsException")]
    [InlineData("int[] a = new int[2]; int z = 0; a[5] = 1 / z;", "CL4002", "ArithmeticException")]
    [InlineData("int[] a = new int[2]; int z = 0; a[5] += 1 / z;", "CL4004", "ArrayIndexOutOfBoundsException")]
    [InlineData("int n = -1; int[] a = new int[n];", "CL4008", "NegativeArraySizeException")]
    [InlineData("int[] a = new int[101];", "CL4008", "101")]
    public void Statements_FailAsInJava(string body, string code, string said)
    {
        var state = Run(JavaSource.Program(body));

        Assert.Equal(code, state.Error?.Code);
        Assert.Contains(said, state.Error!.Message);
    }

    [Theory]
    [InlineData("int x; System.out.println(x);", "CL3010")]
    [InlineData("int x; boolean b = true; if (b) { x = 1; } System.out.println(x);", "CL3010")]
    [InlineData("int x; int i = 0; while (i < 1) { x = 1; i++; } System.out.println(x);", "CL3010")]
    [InlineData("int x; x += 1;", "CL3010")]
    [InlineData("int x; for (int i = 0; i < 1; i++) { x = i; } x++;", "CL3010")]
    [InlineData("int x; boolean b = true; while (true) { if (b) { break; } x = 1; } x++;", "CL3010")]
    [InlineData("while (true) { } System.out.println(1);", "CL3011")]
    [InlineData("for (;;) { } System.out.println(1);", "CL3011")]
    [InlineData("while (false) { System.out.println(1); }", "CL3011")]
    [InlineData("for (; false;) { }; ", "CL2003")]
    [InlineData("while (true) { break; System.out.println(1); }", "CL3011")]
    [InlineData("for (int i = 0; i < 3; i++) { continue; i++; }", "CL3011")]
    [InlineData("final int N = 1; N = 2;", "CL3009")]
    [InlineData("final int N = 1; N++;", "CL3009")]
    [InlineData("int y = 1.5;", "CL3003")]
    [InlineData("int y = 1; y = y * 2.0;", "CL3003")]
    [InlineData("String s = \"a\"; boolean b = s == \"a\";", "CL3004")]
    [InlineData("boolean b = true; b += 1;", "CL3004")]
    [InlineData("int args = 1;", "CL3002")]
    [InlineData("int[] a = { 1 }; System.out.println(a);", "CL3007")]
    [InlineData("int x = input.nextInt();", "CL3001")]
    [InlineData("int x = 010;", "CL1005")]
    [InlineData("final int x;", "CL2006")]
    [InlineData("print(1);", "CL2006")]
    [InlineData("string s = \"a\";", "CL2006")]
    [InlineData("bool b = true;", "CL2006")]
    [InlineData("char c = 'a';", "CL2006")]
    [InlineData("String c = 'a';", "CL1007")]
    [InlineData("int class = 1;", "CL2008")]
    [InlineData("int[] a = { 1 }; System.out.println(a.Length);", "CL2006")]
    [InlineData("System.out.printf(\"%d\", 1);", "CL2006")]
    public void Mistakes_AreReportedBeforeRunning(string body, string code) =>
        Assert.Equal(code, Codes(JavaSource.Program(body)).FirstOrDefault());

    [Theory]
    [InlineData("int x = 1;")]
    [InlineData("System.out.println(1);")]
    [InlineData("public class Main { }")]
    [InlineData("public class Main { static void main(String[] args) { } }")]
    [InlineData("public class Main { public static void main(String[] args) { } } int x;")]
    public void Program_WithoutTheJavaShape_IsOneMistake(string source) =>
        Assert.Equal(["CL2011"], Codes(source));

    [Fact]
    public void Scanner_WithoutImport_IsReported() =>
        Assert.Equal("CL3012",
            Codes(JavaSource.Program("Scanner input = new Scanner(System.in);")).FirstOrDefault());

    [Theory]
    [InlineData("int a = input.nextInt(); int b = input.nextInt(); System.out.println(a + b);", "7\n", "3 4")]
    [InlineData("int a = input.nextInt(); String rest = input.nextLine(); String name = input.nextLine(); " +
        "System.out.println(\"[\" + rest + \"]\" + name);", "[]Sam Lee\n", "12", "Sam Lee")]
    [InlineData("int a = input.nextInt(); String rest = input.nextLine(); System.out.println(\"[\" + rest + \"]\");",
        "[ and more]\n", "12 and more")]
    [InlineData("String w = input.next(); String v = input.next(); System.out.println(v + w);", "ba\n", "  a   b ")]
    [InlineData("int a = input.nextInt(); System.out.println(a);", "5\n", "", "  ", "5")]
    [InlineData("boolean b = input.nextBoolean(); double d = input.nextDouble(); System.out.println(b + \" \" + d);",
        "true 1000.0\n", "TRUE 1e3")]
    [InlineData("String s = input.nextLine(); System.out.println(\"[\" + s + \"]\");", "[  two  ]\n", "  two  ")]
    public void Scanner_ReadsAsInJava(string body, string expected, params string[] lines) =>
        Assert.Equal(expected, Output(JavaSource.WithInput(body), lines));

    [Theory]
    [InlineData("int a = input.nextInt();", "ten")]
    [InlineData("int a = input.nextInt();", "2.5")]
    [InlineData("int a = input.nextInt();", "3000000000")]
    [InlineData("double d = input.nextDouble();", "infinity")]
    [InlineData("boolean b = input.nextBoolean();", "yes")]
    public void Scanner_WrongKindOfValue_StopsTheProgram(string body, string line)
    {
        var state = Run(JavaSource.WithInput(body), line);

        Assert.Equal(ExecutionStatus.Faulted, state.Status);
        Assert.Equal("CL4009", state.Error!.Code);
        Assert.Contains("InputMismatchException", state.Error.Message);
    }

    [Fact]
    public void Scanner_IndexOutsideArray_IsFoundAfterReading()
    {
        var session = TestPrograms.Debug(JavaSource.WithInput("int[] a = new int[1]; a[4] = input.nextInt();"));
        Assert.Equal(ExecutionStatus.WaitingForInput, session.RunToEnd().Status);

        session.SubmitInput("7");

        Assert.Equal("CL4004", session.Current.Error?.Code);
    }

    [Fact]
    public void Scanner_EmptyLine_KeepsWaiting()
    {
        var session = TestPrograms.Debug(JavaSource.WithInput("int a = input.nextInt();"));
        session.RunToEnd();

        session.SubmitInput("");

        Assert.Equal(ExecutionStatus.WaitingForInput, session.Current.Status);
        Assert.Equal("CL4011", session.Current.Pending!.Rejection?.Code);
    }
}
