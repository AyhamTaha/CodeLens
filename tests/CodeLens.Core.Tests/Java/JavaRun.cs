using CodeLens.Core.Compilation;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Execution;

namespace CodeLens.Core.Tests.Java;

/// <summary>Runs a program to its end, answering reads with the given lines.</summary>
internal static class JavaRun
{
    public static ExecutionState Run(string source, params string[] lines)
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

    public static string Output(string source, params string[] lines)
    {
        var state = Run(source, lines);
        Assert.Null(state.Error);
        Assert.Equal(ExecutionStatus.Completed, state.Status);
        return state.OutputText;
    }

    public static string[] Codes(string source) =>
        [.. Compiler.Compile(source).Diagnostics.Select(d => d.Code)];
}
