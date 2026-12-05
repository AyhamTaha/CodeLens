using System.Collections.Immutable;
using CodeLens.Core.Compilation;
using CodeLens.Core.Execution;

namespace CodeLens.Core.Checking;

/// <summary>
/// Runs a program once for each test case and compares what it prints. It uses the same
/// interpreter and limits as stepping, but keeps no history.
/// </summary>
public static class SolutionChecker
{
    public static CheckReport Check(string source, IReadOnlyList<TestCase> cases, ExecutionLimits limits)
    {
        var compiled = Compiler.Compile(source, limits);
        if (compiled.Program is null)
        {
            return new CheckReport([.. compiled.Diagnostics], []);
        }

        var interpreter = new Interpreter(limits);
        return new CheckReport([], [.. cases.Select(test => Run(interpreter, compiled.Program, test))]);
    }

    private static CaseResult Run(Interpreter interpreter, CompiledProgram program, TestCase test)
    {
        var state = interpreter.Start(program);
        var used = 0;

        // The step limit ends every program; a line that is not accepted uses up that line.
        while (true)
        {
            switch (state.Status)
            {
                case ExecutionStatus.Ready or ExecutionStatus.Paused:
                    state = interpreter.Step(program, state);
                    break;
                case ExecutionStatus.WaitingForInput when used < test.Inputs.Length:
                    state = interpreter.ProvideInput(program, state, test.Inputs[used++]);
                    break;
                case ExecutionStatus.WaitingForInput:
                    return new CaseResult(test, CaseOutcome.NeededMoreInput, state.OutputText, null);
                case ExecutionStatus.Faulted:
                    return new CaseResult(test, CaseOutcome.Stopped, state.OutputText, state.Error);
                default:
                    var same = Lines(state.OutputText).SequenceEqual(Lines(test.ExpectedOutput));
                    return new CaseResult(test, same ? CaseOutcome.Passed : CaseOutcome.WrongOutput,
                        state.OutputText, null);
            }
        }
    }

    /// <summary>The lines that count: without spaces at their ends, and without empty lines at the end.</summary>
    private static ImmutableArray<string> Lines(string output)
    {
        var lines = output.Split('\n').Select(line => line.TrimEnd()).ToList();
        while (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return [.. lines];
    }
}
