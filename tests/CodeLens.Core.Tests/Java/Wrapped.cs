using CodeLens.Core.Compilation;
using CodeLens.Core.Execution;
using CodeLens.Core.Parsing;
using CodeLens.Core.Semantics;

namespace CodeLens.Core.Tests.Java;

/// <summary>
/// Lets a test write only the statements of main. Source that already has its own class is used
/// as it is.
/// </summary>
internal static class Wrapped
{
    public static string Source(string source)
    {
        if (IsWholeProgram(source))
        {
            return source;
        }

        return source.Contains("input.", StringComparison.Ordinal)
            ? JavaSource.WithInput(source)
            : JavaSource.Program(source);
    }

    private static bool IsWholeProgram(string source)
    {
        var start = source.TrimStart();
        return start.StartsWith("import ", StringComparison.Ordinal)
            || start.StartsWith("public class ", StringComparison.Ordinal)
            || start.StartsWith("class ", StringComparison.Ordinal);
    }

    public static ParseResult Parse(string source, ExecutionLimits? limits = null) =>
        Parser.Parse(JavaSource.Program(source), limits);

    public static CheckResult Check(string source, ExecutionLimits? limits = null) =>
        ProgramChecker.Check(Source(source), limits);

    public static CompileResult Compile(string source, ExecutionLimits? limits = null) =>
        Compiler.Compile(Source(source), limits);
}
