using System.Diagnostics;
using System.Text;
using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Library;

namespace CodeLens.Web.Tests.Academic;

/// <summary>
/// Runs the same programs with an installed JDK and with CodeLens and compares what they do.
/// Only programs written in this repository are compiled; nothing a user types ever reaches Java.
/// It is a check for developers, skipped unless CODELENS_JDK_TESTS=1 (specification section 10).
/// </summary>
public sealed class JdkComparisonTests
{
    private sealed class JdkFactAttribute : FactAttribute
    {
        public JdkFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("CODELENS_JDK_TESTS") != "1")
            {
                Skip = "Comparison with a JDK. Set CODELENS_JDK_TESTS=1 to run it.";
            }
        }
    }

    private sealed record Sample(string Name, string Source, params string[] Inputs);

    private static IEnumerable<Sample> LibrarySamples() =>
        CodeExamples.All.Select(e => new Sample($"example {e.Id}", e.Source, [.. e.SampleInputs]))
            .Concat(Exercises.All
                .Where(e => e.Id != "fix-the-loop")
                .Select(e => new Sample($"starter {e.Id}", e.Source, [.. e.SampleInputs])))
            .Concat(Challenges.All.Select(e => new Sample($"starter {e.Id}", e.Source, [.. e.SampleInputs])))
            .Concat(Exercises.All.Concat(Challenges.All).SelectMany(e => e.Cases.Select((test, i) =>
                new Sample($"solution {e.Id}, case {i + 1}", e.Solution, [.. test.Inputs]))))
            .Concat(GuideContent.Sections.Where(s => s.Code is not null)
                .Select(s => new Sample($"guide {s.Id}", s.Code!, [.. s.SampleInputs])));

    private static IEnumerable<Sample> BehaviourSamples() =>
    [
        Body("int limits", """
            int max = 2147483647;
            int min = -2147483648;
            System.out.println(max + 1);
            System.out.println(min - 1);
            System.out.println(min / -1);
            System.out.println(min % -1);
            System.out.println(-min);
            System.out.println(100000 * 100000);
            System.out.println(7 / -2);
            System.out.println(-7 % 3);
            """),
        Body("double printing", """
            double[] values = { 100.0, 10000000000.0, 10000000.0, 9999999.0, 0.00001, 0.001,
                0.1 + 0.2, -0.0, -12345678.9, 1.0 / 3, 2.0 / 3, 123456.789, 0.000123 };
            for (int i = 0; i < values.length; i++) {
                System.out.println(values[i]);
            }
            double zero = 0.0;
            System.out.println(1.0 / zero);
            System.out.println(-1.0 / zero);
            System.out.println(zero / zero);
            System.out.println(5.0 % zero);
            double product = 1.0;
            for (int i = 0; i < 40; i++) {
                product *= 37.5;
                System.out.println(product);
                System.out.println(1.0 / product);
            }
            """),
        Body("text and compound assignment", """
            int i = 5;
            i += 2.9;
            System.out.println(i);
            i *= 0.5;
            System.out.println(i);
            String s = "n" + 1 + 2;
            s += 3.0;
            System.out.println(s);
            System.out.println(1 + 2 + "x" + 1 + 2);
            String[] words = new String[2];
            System.out.println(words[0] + "!");
            boolean[] flags = new boolean[2];
            System.out.println(flags[1]);
            int[] empty = new int[0];
            System.out.println(empty.length);
            System.out.print("a");
            System.out.println();
            """),
        Body("definite assignment that Java accepts", """
            int z;
            if (true) {
                z = 1;
            }
            System.out.println(z);
            int y;
            boolean b = z > 0;
            if (b) {
                y = 2;
            } else {
                y = 3;
            }
            System.out.println(y);
            int w;
            while (true) {
                w = 4;
                break;
            }
            System.out.println(w);
            """),
        Body("zero divisor before bounds", "int[] a = new int[2];\nint zero = 0;\na[5] = 1 / zero;"),
        Body("bounds before zero divisor", "int[] a = new int[2];\nint zero = 0;\na[5] += 1 / zero;"),
        Body("negative length", "int n = -1;\nint[] a = new int[n];"),
        Read("one line, several reads", """
            int a = input.nextInt();
            double b = input.nextDouble();
            boolean c = input.nextBoolean();
            String d = input.next();
            String rest = input.nextLine();
            String line = input.nextLine();
            System.out.println(a + " " + b + " " + c + " " + d + "[" + rest + "][" + line + "]");
            """, "  7 .5 TRUE word  and more ", " second line "),
        Read("empty lines are skipped", "int a = input.nextInt();\nSystem.out.println(a);", "", "   ", "-12"),
        Read("exponent input", "double a = input.nextDouble();\nSystem.out.println(a);", "1e3"),
        Read("plus sign input", "int a = input.nextInt();\nSystem.out.println(a);", "+5"),
        Read("wrong kind", "System.out.println(\"go\");\nint a = input.nextInt();", "ten"),
        Read("too large for int", "int a = input.nextInt();", "2147483648"),
        Read("input before bounds", "int[] a = new int[2];\na[5] = input.nextInt();", "1"),
        Read("first character of a word", """
            char c = input.next().charAt(0);
            int code = input.next().charAt(0);
            double[] d = new double[1];
            d[0] = input.next().charAt(0);
            String rest = input.nextLine();
            System.out.println(c + "|" + code + "|" + d[0] + "|" + rest);
            """, "  yes A", "z left over"),
        Read("lone nextLine and close", """
            int n = input.nextInt();
            input.nextLine();
            String s = input.nextLine();
            System.out.println(n + "|" + s);
            input.close();
            input.close();
            System.out.println("closed");
            input.nextLine();
            """, "5 extra", "hello", "more"),
        Body("chars and casts", """
            for (char c = 'x'; c <= 'z'; c++) {
                System.out.println(c + " " + (c + 0) + " " + (char) (c + 1));
            }
            char big = 65535;
            big++;
            System.out.println((int) big);
            big += 70000;
            System.out.println((int) big);
            double[] values = { -3.7, 1e20, -1e20, 0.0 / 0, 97.9, -1.5 };
            for (int i = 0; i < values.length; i++) {
                System.out.println((int) values[i]);
                System.out.println((int) (char) values[i]);
            }
            System.out.println(1.0E10);
            System.out.println(2.5e-7);
            """),
        Body("methods", """
            String s = "Programming";
            for (int i = -2; i < 13; i++) {
                System.out.println(s.indexOf('m', i) + " " + s.indexOf("gr", i) + " " + s.indexOf("", i));
            }
            System.out.println(s.toUpperCase() + s.toLowerCase() + s.substring(3, 7) + s.charAt(10));
            System.out.println(s.equalsIgnoreCase("PROGRAMMING") + " " + s.equals("PROGRAMMING"));
            double[] values = { -2.5, -1.5, -0.5, 0.5, 1.5, 2.5, 0.49999999999999994, 1e30, -1e30, 4503599627370497.0 };
            for (int i = 0; i < values.length; i++) {
                System.out.println(Math.round(values[i]));
                System.out.println(Math.abs(values[i]) + " " + Math.sqrt(Math.abs(values[i])));
                System.out.println(Math.max(values[i], 0) + " " + Math.min(values[i], 0));
            }
            System.out.println(Math.round(123456789) + Math.round(-123456789));
            System.out.println(Math.pow(2, -2) + " " + Math.pow(-8, 1.0 / 3) + " " + Math.pow(0, -1));
            System.out.println(Math.pow(1.1, 20));
            """),
        Body("switch", """
            for (int i = 0; i < 6; i++) {
                switch (i) {
                    case 0:
                        int seen = 10;
                        System.out.println(seen);
                    case 1:
                        System.out.println("one");
                        break;
                    default:
                        System.out.println("other");
                    case 3:
                        seen = i;
                        System.out.println(seen);
                        break;
                    case 4:
                        continue;
                }
                System.out.println("end " + (i % 2 == 0 ? 'e' : 'o'));
            }
            """),
        Body("substring past the end", "System.out.println(\"abc\".substring(2, 5));"),
        Body("null text", "String[] s = new String[1];\nSystem.out.println(s[0].length());"),
        Methods("evaluation order around calls", """
            int[] a = { 1, 2 };
            System.out.println(a[0] + bump(a));
            System.out.println(bump(a) + a[0]);
            a[0] += bump(a);
            System.out.println(a[0]);
            int i = 0;
            a[next(a)] += 5;
            System.out.println(a[0] + " " + a[1] + " " + i);
            System.out.println(twice(twice(3)) - twice(1));
            System.out.println(a[0] > 0 || bump(a) > 0);
            System.out.println(a[0]);
            """, """
            static int bump(int[] values) {
                values[0] += 10;
                System.out.println("bump");
                return values[0];
            }

            static int next(int[] values) {
                System.out.println("next");
                values[1]++;
                return 1;
            }

            static int twice(int x) {
                return x * 2;
            }
            """),
        Methods("references and parameters", """
            int[] a = { 1, 2 };
            int[] b = a;
            int n = 5;
            change(a, n);
            System.out.println(b[0] + " " + n);
            b = fresh();
            System.out.println(a == b);
            System.out.println(a != b);
            System.out.println(b.length + " " + a[1]);
            half(7);
            System.out.println(fib(12));
            """, """
            static void change(int[] values, int n) {
                values[0] = 40;
                n = 99;
                values = new int[1];
                values[0] = 7;
            }

            static int[] fresh() {
                int[] made = new int[3];
                return made;
            }

            static void half(double x) {
                if (x > 100) {
                    return;
                }
                System.out.println(x / 2);
            }

            static int fib(int n) {
                if (n < 2) {
                    return n;
                }
                return fib(n - 1) + fib(n - 2);
            }
            """),
        Methods("string identity", """
            String a = "Sam";
            String b = "Sa";
            String c = b + "m";
            final String d = "Sa";
            System.out.println(a == "Sam");
            System.out.println(a == c);
            System.out.println(a == d + "m");
            System.out.println(a != c);
            System.out.println(a.equals(c));
            System.out.println(same(a, a));
            System.out.println(a.substring(0) == a);
            System.out.println(a.substring(1, 1) == "");
            System.out.println(a.toUpperCase() == a);
            System.out.println("sam".toLowerCase() == "sam");
            String[] words = { "Sam", c };
            System.out.println(words[0] == a);
            System.out.println(words[1] == c);
            """, """
            static boolean same(String x, String y) {
                return x == y;
            }
            """)
    ,
        Methods("for-each", """
            int[] a = { 3, 9, 4 };
            for (int x : a) {
                x = x * 10;
                System.out.print(x + " " + a[0] + " ");
            }
            for (double x : a) {
                a[2] = 100;
                System.out.print(x + " ");
            }
            for (final int x : a) {
                switch (x) {
                    case 9: continue;
                    case 100: break;
                    default: System.out.print("-");
                }
                System.out.print(x + " ");
            }
            for (int x : a) {
                a = new int[1];
                if (x == 100) {
                    break;
                }
                System.out.print(x + " ");
            }
            System.out.println(a.length);
            char[] letters = { 'h', 'i' };
            for (int code : letters) {
                System.out.print(code + " ");
            }
            String[] words = { "ab", "cd" };
            for (String word : words) {
                System.out.print(word + (word == words[0]));
            }
            int[] empty = new int[0];
            for (int x : empty) {
                System.out.print(x);
            }
            for (int x : make()) {
                for (int y : make()) {
                    System.out.print(x * y + " ");
                }
            }
            System.out.println(find(make(), 6) + " " + find(make(), 7));
            """, """
            static int[] make() {
                System.out.print("make ");
                int[] r = { 5, 6 };
                return r;
            }

            static int find(int[] r, int wanted) {
                int i = 0;
                for (int x : r) {
                    if (x == wanted) {
                        return i;
                    }
                    i++;
                }
                return -1;
            }
            """),
        Methods("two-dimensional arrays", """
            int[][] g = { { 1, 2, 3 }, { 4, 5 } };
            g[0][0] += 10;
            g[0][1]++;
            g[1][0]--;
            g[1][1] *= 3;
            for (int[] row : g) {
                for (int x : row) {
                    System.out.print(x + " ");
                }
                System.out.print(row.length + "; ");
            }
            int[] first = g[0];
            first[0] = 7;
            System.out.print(g[0][0] + " " + (first == g[0]) + " " + (g[0] == g[1]) + " ");
            g[1] = first;
            g[1][2] = 8;
            System.out.print(g[0][2] + " " + g.length + " ");
            g[1] = new int[4];
            System.out.print(g[1].length + " " + g[1][3] + " ");
            int[] shared = { 5 };
            int[][] a = { shared, { 1 }, {} };
            shared[0] = 50;
            int[][] none = new int[0][5];
            System.out.print(a[0][0] + " " + a[2].length + " " + none.length + " ");
            double[][] d = { { 1, 'a' } };
            d[0][0] = 3;
            System.out.print(d[0][0] + " " + d[0][1] + " ");
            char[][] c = new char[1][2];
            c[0][0] = 'h';
            boolean[][] b = new boolean[1][1];
            String[][] s = new String[1][2];
            s[0][0] = "ab";
            System.out.print(c[0][0] + " " + b[0][0] + " " + s[0][0].length() + " " + s[0][1] + " ");
            int[][] made = new int[one() + 1][one() + 2];
            made[one()][2] += 5;
            System.out.print(made.length + " " + made[0].length + " " + made[1][2] + " ");
            int[][] one = { { 1 } };
            int[] kept = one[0];
            one[0][0] += swap(one);
            System.out.print(one[0][0] + " " + kept[0] + " ");
            int[][] two = { { 1 } };
            System.out.println(two[0][0] + swap(two) + " " + two[0][0]);
            """, """
            static int one() {
                System.out.print("one ");
                return 1;
            }

            static int swap(int[][] a) {
                a[0] = new int[1];
                a[0][0] = 100;
                return 10;
            }
            """),
        Methods("bad row before the value", "int[][] a = new int[2][2];\na[5][0] = loud();", """
            static int loud() {
                System.out.println("called");
                return 1;
            }
            """),
        Methods("bad element after the value", "int[][] a = new int[2][2];\na[0][5] = loud();", """
            static int loud() {
                System.out.println("called");
                return 1;
            }
            """),
        Body("read past a row", "int[][] g = { { 1 }, {} };\nSystem.out.println(g[1][0]);"),
        Body("compound past a row", "int[][] g = { { 1 } };\nint zero = 0;\ng[0][3] += 1 / zero;"),
        Body("negative row length", "int[][] a = new int[2][-1];"),
        Body("negative row length without rows", "int[][] a = new int[0][-1];"),
        Body("missing row for a new array", "int[][] a = new int[1][1];\na[4] = new int[-1];")
    ];

    /// <summary>Programs that neither Java nor CodeLens may run.</summary>
    private static IEnumerable<Sample> RejectedSamples() =>
    [
        Body("values where rows belong", "int[][] a = { 1, 2 };"),
        Body("rows where values belong", "int[] a = { { 1 } };"),
        Body("a row as a number", "int[][] a = new int[2][2];\nint x = a[0];"),
        Body("compound on a row", "int[][] a = new int[2][2];\na[0] += 1;"),
        Body("increment of a row", "int[][] a = new int[2][2];\na[0]++;"),
        Body("number as a row", "int[][] a = new int[2][2];\na[0] = 5;"),
        Body("wrong rank", "int[][] a = new int[3];"),
        Body("row of another type", "int[][] a = new int[2][2];\ndouble[] d = a[0];"),
        Body("two indexes on one dimension", "int[] a = new int[2];\na[0][0] = 1;"),
        Body("length of a number", "int[] a = new int[2];\nint x = a[0].length;"),
        Body("for-each of numbers over rows", "int[][] a = new int[2][2];\nfor (int x : a) { }"),
        Body("row length never assigned", "int k;\nint[][] a = new int[1][k];"),
        Body("for-each over a String", "String s = \"hi\";\nfor (char c : s) { }"),
        Body("for-each narrowing", "double[] d = { 1 };\nfor (int x : d) { }"),
        Body("for-each without a new variable", "int[] a = { 1 };\nint x;\nfor (x : a) { }"),
        Body("for-each name taken", "int[] a = { 1 };\nfor (int a : a) { }"),
        Body("for-each final changed", "int[] a = { 1 };\nfor (final int x : a) {\n    x = 2;\n}"),
        Body("assigned only in a for-each",
            "int[] a = { 1 };\nint y;\nfor (int x : a) {\n    y = x;\n}\nSystem.out.println(y);"),
        Methods("return only in a for-each", "int[] a = { 1 };\nSystem.out.println(f(a));",
            "static int f(int[] a) {\n    for (int x : a) {\n        return x;\n    }\n}"),
        Body("never assigned", "int x;\nSystem.out.println(x);"),
        Body("assigned on one path", "int n = 1;\nint x;\nif (n > 0) {\n    x = 1;\n}\nSystem.out.println(x);"),
        Body("assigned only in a loop", "int n = 1;\nint x;\nwhile (n < 0) {\n    x = 1;\n}\nSystem.out.println(x);"),
        Body("after an endless loop", "while (true) { }\nSystem.out.println(1);"),
        Body("after break", "while (true) {\n    break;\n    int x = 1;\n}"),
        Body("while false", "while (false) {\n    System.out.println(1);\n}"),
        Body("final changed", "final int x = 1;\nx = 2;"),
        Body("double into int", "int x = 2.5;"),
        Body("declared twice", "int x = 1;\nif (x > 0) {\n    int x = 2;\n}"),
        Body("main parameter name", "int args = 1;"),
        Body("int into char", "int n = 1;\nchar c = n;"),
        Body("long into int", "int x = Math.round(2.5);"),
        Body("choice into int", "int x = true ? 1 : 2.0;"),
        Body("same case twice", "switch (97) {\n    case 97: break;\n    case 'a': break;\n}"),
        Body("case not constant", "int n = 1;\nswitch (1) {\n    case n: break;\n}"),
        Body("no default", "int k = 1;\nint x;\nswitch (k) {\n    case 1: x = 1;\n}\nSystem.out.println(x);"),
        Body("after a switch that never ends", """
            while (true) {
                switch (1) {
                    case 1: continue;
                    default: continue;
                }
                System.out.println(1);
            }
            """),
        Methods("missing return", "System.out.println(f(1));",
            "static int f(int x) {\n    if (x > 0) {\n        return 1;\n    }\n}"),
        Methods("wrong argument count", "f(1, 2);", "static void f(int x) { }"),
        Methods("void used as a value", "int x = f();", "static void f() { }"),
        Methods("constant not narrowed in a call", "f(65);", "static void f(char c) { }"),
        Methods("after return", "f();", "static void f() {\n    return;\n    System.out.println(1);\n}"),
        Methods("variable of main", "int n = 1;\nf();", "static void f() {\n    System.out.println(n);\n}")
    ];

    private static Sample Methods(string name, string body, string methods)
    {
        const string classOpens = "public class Main {";
        var program = JavaSource.Program(body);
        var after = program.IndexOf(classOpens, StringComparison.Ordinal) + classOpens.Length;
        Assert.True(after >= classOpens.Length, "The wrapper no longer starts the class as expected.");
        return new(name, program.Insert(after, "\n" + methods + "\n"));
    }

    private static Sample Body(string name, string body) => new(name, JavaSource.Program(body));

    private static Sample Read(string name, string body, params string[] inputs) =>
        new(name, JavaSource.WithInput(body), inputs);

    [JdkFact]
    public async Task Programs_BehaveAsTheyDoInJava()
    {
        var differences = new List<string>();
        foreach (var sample in LibrarySamples().Concat(BehaviourSamples()))
        {
            var ours = RunCodeLens(sample);
            var java = await RunJavaAsync(sample);

            var exception = ours.Error?.Message.Split(':')[0];
            var same = ours.OutputText == java.Output &&
                (exception is null ? java.ExitCode == 0 : java.Errors.Contains(exception, StringComparison.Ordinal));
            if (!same)
            {
                differences.Add($"{sample.Name}\nCodeLens: {ours.OutputText}{ours.Error?.Message}\n" +
                    $"Java: {java.Output}{java.Errors}");
            }
        }

        Assert.True(differences.Count == 0, string.Join("\n\n", differences));
    }

    [JdkFact]
    public async Task ProgramsCodeLensRejects_AreRejectedByJavaToo()
    {
        var accepted = new List<string>();
        foreach (var sample in RejectedSamples())
        {
            Assert.True(Compiler.Compile(sample.Source).Program is null, $"CodeLens accepts: {sample.Name}");

            if ((await RunJavaAsync(sample)).ExitCode == 0)
            {
                accepted.Add(sample.Name);
            }
        }

        Assert.Empty(accepted);
    }

    private static ExecutionState RunCodeLens(Sample sample)
    {
        var compiled = Compiler.Compile(sample.Source);
        Assert.True(compiled.Program is not null,
            $"{sample.Name}: {string.Join(" ", compiled.Diagnostics.Select(d => d.Message))}");

        var session = new DebugSession(compiled.Program!, ExecutionLimits.Default);
        var inputs = new Queue<string>(sample.Inputs);
        while (session.CanStepForward || (session.CanSubmitInput && inputs.Count > 0))
        {
            if (session.CanSubmitInput)
            {
                session.SubmitInput(inputs.Dequeue());
            }
            else
            {
                session.StepForward();
            }
        }

        return session.Current;
    }

    private static async Task<(int ExitCode, string Output, string Errors)> RunJavaAsync(Sample sample)
    {
        var folder = Directory.CreateTempSubdirectory("codelens-java-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "Main.java"), sample.Source);
            var start = new ProcessStartInfo("java")
            {
                WorkingDirectory = folder.FullName,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false),
                StandardOutputEncoding = Encoding.UTF8
            };
            foreach (var argument in new[]
                { "-Duser.language=en", "-Duser.country=US", "-Dstdout.encoding=UTF-8", "Main.java" })
            {
                start.ArgumentList.Add(argument);
            }

            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            foreach (var line in sample.Inputs)
            {
                await process.StandardInput.WriteAsync(line + "\n");
            }

            process.StandardInput.Close();
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            try
            {
                await process.WaitForExitAsync(limit.Token);
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                throw;
            }

            return (process.ExitCode, (await output).ReplaceLineEndings("\n"), await errors);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
