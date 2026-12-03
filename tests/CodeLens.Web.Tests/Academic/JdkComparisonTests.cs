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
            .Concat(Exercises.All.Select(e => new Sample($"solution {e.Id}", e.Solution, [.. e.SampleInputs])))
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
        Read("input before bounds", "int[] a = new int[2];\na[5] = input.nextInt();", "1")
    ];

    /// <summary>Programs that neither Java nor CodeLens may run.</summary>
    private static IEnumerable<Sample> RejectedSamples() =>
    [
        Body("never assigned", "int x;\nSystem.out.println(x);"),
        Body("assigned on one path", "int n = 1;\nint x;\nif (n > 0) {\n    x = 1;\n}\nSystem.out.println(x);"),
        Body("assigned only in a loop", "int n = 1;\nint x;\nwhile (n < 0) {\n    x = 1;\n}\nSystem.out.println(x);"),
        Body("after an endless loop", "while (true) { }\nSystem.out.println(1);"),
        Body("after break", "while (true) {\n    break;\n    int x = 1;\n}"),
        Body("while false", "while (false) {\n    System.out.println(1);\n}"),
        Body("final changed", "final int x = 1;\nx = 2;"),
        Body("double into int", "int x = 2.5;"),
        Body("declared twice", "int x = 1;\nif (x > 0) {\n    int x = 2;\n}"),
        Body("main parameter name", "int args = 1;")
    ];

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
                StandardInputEncoding = new UTF8Encoding(false)
            };
            foreach (var argument in new[] { "-Duser.language=en", "-Duser.country=US", "Main.java" })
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
