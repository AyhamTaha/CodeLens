using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Web.Tests.Services;

internal static class TestRuns
{
    /// <summary>The state of a correct program after a number of steps.</summary>
    public static ExecutionState After(string source, int steps)
    {
        var compiled = Wrapped.Compile(source);
        Assert.Empty(compiled.Diagnostics);

        var session = new DebugSession(compiled.Program!, ExecutionLimits.Default);
        for (var i = 0; i < steps; i++)
        {
            session.StepForward();
        }

        return session.Current;
    }
}
