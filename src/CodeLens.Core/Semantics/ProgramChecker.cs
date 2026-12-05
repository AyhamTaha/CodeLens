using CodeLens.Core.Execution;
using CodeLens.Core.Parsing;

namespace CodeLens.Core.Semantics;

/// <summary>Everything that happens before a program may run: lexing, parsing and type checking.</summary>
public static class ProgramChecker
{
    public static CheckResult Check(string source, ExecutionLimits? limits = null)
    {
        var parsed = Parser.Parse(source, limits);

        // A tree with missing statements would produce misleading messages, so stop at syntax errors.
        var info = new SemanticInfo();
        var diagnostics = parsed.HasErrors ? parsed.Diagnostics : SemanticAnalyzer.Analyze(parsed.Program, info);

        return new CheckResult(parsed.Program, diagnostics) { Info = info };
    }
}
