using System.Text;
using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Academic;

/// <summary>
/// Writes docs/academic/EXECUTION_TRACES.md from real runs, and fails if the document no longer
/// matches what the program does. Set CODELENS_WRITE_TRACES=1 to rewrite it, then review the diff.
/// </summary>
public sealed class ExecutionTraceTests
{
    private sealed record Trace(string Title, string Point, string Source, bool ShowInstructions = false,
        params string[] Inputs);

    private static readonly Trace[] Traces =
    [
        new("A for loop",
            "A loop is only conditions and jumps. The loop variable lives in a scope of its own.",
            """
            public class Main {
                public static void main(String[] args) {
                    int total = 0;
                    for (int i = 1; i <= 2; i++) {
                        total += i;
                    }
                    System.out.println(total);
                }
            }
            """, ShowInstructions: true),

        new("Searching an array",
            "The if inside the loop is checked every round, and runs its block only sometimes.",
            """
            public class Main {
                public static void main(String[] args) {
                    int[] values = { 3, 9, 4 };
                    int largest = values[0];
                    for (int i = 1; i < values.length; i++) {
                        if (values[i] > largest) {
                            largest = values[i];
                        }
                    }
                    System.out.println(largest);
                }
            }
            """),

        new("Input: one typed line, two reads",
            "Waiting is a state, not a blocked program. An empty line is not an answer and not a step. " +
            "What the first read leaves on the line is used by the second, which does not wait.",
            """
            import java.util.Scanner;

            public class Main {
                public static void main(String[] args) {
                    Scanner input = new Scanner(System.in);
                    int width = input.nextInt();
                    int height = input.nextInt();
                    System.out.println(width * height);
                }
            }
            """, Inputs: ["", "4 5"]),

        new("A method that calls itself",
            "Each call has its own n. The caller waits, and its line is finished after the call returns.",
            """
            public class Main {
                static int factorial(int n) {
                    if (n <= 1) {
                        return 1;
                    }
                    return n * factorial(n - 1);
                }

                public static void main(String[] args) {
                    int result = factorial(3);
                    System.out.println(result);
                }
            }
            """),

        new("Two names, one array",
            "Assigning an array variable, or passing it to a method, copies the reference and not the elements.",
            """
            public class Main {
                static void addOne(int[] values) {
                    values[0]++;
                }

                public static void main(String[] args) {
                    int[] a = { 1, 2 };
                    int[] b = a;
                    addOne(b);
                    System.out.println(a[0]);
                }
            }
            """),

        new("A runtime error",
            "The failing step changes nothing, so Previous shows the moment before it.",
            """
            public class Main {
                public static void main(String[] args) {
                    int[] a = { 1, 2 };
                    for (int i = 0; i <= a.length; i++) {
                        System.out.println(a[i]);
                    }
                }
            }
            """)
    ];

    [Fact]
    public void Document_ShowsWhatTheProgramsReallyDo()
    {
        var path = Path.Combine(RepositoryRoot(), "docs", "academic", "EXECUTION_TRACES.md");
        var expected = Render();

        if (Environment.GetEnvironmentVariable("CODELENS_WRITE_TRACES") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, expected);
        }

        Assert.True(File.Exists(path), "docs/academic/EXECUTION_TRACES.md is missing.");
        Assert.Equal(expected, File.ReadAllText(path).Replace("\r\n", "\n"));
    }

    private static string Render()
    {
        var text = new StringBuilder();
        text.Append("# Execution traces\n\n");
        text.Append("Written by `ExecutionTraceTests` from real runs; do not edit it by hand. The \"What happened\"\n");
        text.Append("column is the sentence the application shows. Memory is shown after the step: the variables\n");
        text.Append("(by method while a call is being run), then each array in the heap, by its number.\n");

        for (var number = 0; number < Traces.Length; number++)
        {
            Append(text, number + 1, Traces[number]);
        }

        return text.ToString();
    }

    private static void Append(StringBuilder text, int number, Trace trace)
    {
        var source = trace.Source.Replace("\r\n", "\n");
        var program = Wrapped.Compile(source).Program;
        Assert.NotNull(program);

        text.Append($"\n## {number}. {trace.Title}\n\n{trace.Point}\n\n```\n");
        var lines = source.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            text.Append($"{i + 1}  {lines[i]}\n");
        }

        text.Append("```\n");
        if (trace.ShowInstructions)
        {
            AppendInstructions(text, source, program);
        }

        text.Append("\n| Step | What happened | Memory | Output so far |\n|---|---|---|---|\n");

        var session = new DebugSession(program, ExecutionLimits.Default);
        var inputs = new Queue<string>(trace.Inputs);
        AppendRow(text, session.Current);
        while (session.CanStepForward || (session.CanSubmitInput && inputs.Count > 0))
        {
            if (session.CanSubmitInput)
            {
                var typed = inputs.Dequeue();
                session.SubmitInput(typed);
                AppendRow(text, session.Current, $"Typed `{typed}`. ");
            }
            else
            {
                session.StepForward();
                AppendRow(text, session.Current);
            }
        }
    }

    private static void AppendInstructions(StringBuilder text, string source, CompiledProgram program)
    {
        text.Append("\nThe compiled instructions. Scope and jump instructions are silent: they are not steps.\n\n");
        text.Append("| # | Line | Instruction |\n|---|---|---|\n");

        for (var i = 0; i < program.Instructions.Length; i++)
        {
            var instruction = program.Instructions[i];
            var code = instruction is SilentInstruction
                ? string.Empty
                : $" `{source.Substring(instruction.Span.Offset, instruction.Span.Length)}`";
            var description = instruction switch
            {
                EnterScopeInstruction enter => $"open scope ({enter.Kind})",
                ExitScopeInstruction => "close scope",
                JumpInstruction jump => $"jump to {jump.Target}",
                BranchInstruction branch => $"test{code}; if false go to {branch.FalseTarget}",
                ForEachInstruction each => $"next element{code}; if none is left go to {each.ExitTarget}",
                DeclareInstruction => $"declare{code}",
                AssignInstruction => $"assign{code}",
                OutputInstruction => $"output{code}",
                CreateScannerInstruction => $"create the Scanner{code}",
                ReadInputInstruction => $"read{code}",
                _ => instruction.GetType().Name
            };
            text.Append($"| {i} | {instruction.Span.Line} | {Cell(description)} |\n");
        }
    }

    private static void AppendRow(StringBuilder text, ExecutionState state, string before = "")
    {
        var view = WorkspaceViewBuilder.Build(state, [], isRunning: false);
        // With calls, each method's variables follow its name, the running method first.
        var frames = view.RunningMethod is null
            ? [Variables(view.Scopes)]
            : view.Waiting
                .Select(frame => InFrame($"{frame.Method} (waiting)", frame.Scopes))
                .Prepend(InFrame(view.RunningMethod, view.Scopes));
        var arrays = view.Arrays.Select(array =>
            $"{array.Label} = {{ {string.Join(", ", array.Cells.Select(cell => cell.Value))} }}");
        var memory = string.Join("; ", frames.Append(string.Join(", ", arrays)).Where(part => part.Length > 0));
        var output = state.OutputText.TrimEnd('\n').Replace("\n", " / ");

        text.Append($"| {state.StepCount} | {Cell(before + view.Explanation)} | {Cell(memory)} | {Cell(output)} |\n");
    }

    private static string Variables(IEnumerable<ScopeView> scopes) => string.Join(", ", scopes
        .SelectMany(scope => scope.Variables)
        .Select(variable => $"{variable.Name} = {variable.Value ?? "unassigned"}"));

    private static string InFrame(string method, IEnumerable<ScopeView> scopes)
    {
        var variables = Variables(scopes);
        return $"{method}: {(variables.Length == 0 ? "no variables" : variables)}";
    }

    private static string Cell(string text) => text.Replace("|", "\\|");

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "CodeLens.slnx")))
        {
            folder = folder.Parent;
        }

        Assert.NotNull(folder);
        return folder.FullName;
    }
}
