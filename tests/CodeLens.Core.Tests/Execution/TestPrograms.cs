using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Execution;

internal static class TestPrograms
{
    public static CompiledProgram Compile(string source)
    {
        var result = Wrapped.Compile(source);
        Assert.Empty(result.Diagnostics);
        return result.Program!;
    }

    public static DebugSession Debug(string source, ExecutionLimits? limits = null) =>
        new(Compile(source), limits ?? ExecutionLimits.Default);

    public static ExecutionState RunToEnd(this DebugSession session)
    {
        while (session.CanStepForward)
        {
            session.StepForward();
        }

        return session.Current;
    }

    private static string Show(ExecutionState state, Value? value) =>
        value is ArrayReference array ? state.ArrayOf(array).ToText() : value?.ToText() ?? "?";

    /// <summary>One state as a line of text: status, next line, variables and output.</summary>
    public static string Describe(this ExecutionState state)
    {
        var variables = string.Join(", ", state.Scopes
            .SelectMany(scope => scope.Variables)
            .Select(v => $"{v.Type} {v.Name}={Show(state, v.Value)}"));
        var next = state.NextLine?.ToString() ?? "-";
        var error = state.Error is null ? string.Empty : $" error={state.Error.Code}";

        return $"{state.Status} next={next} [{variables}] out=\"{state.OutputText.Replace("\n", "\\n")}\"{error}";
    }
}
