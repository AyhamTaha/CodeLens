using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Semantics;

/// <param name="Program">Safe to execute only when <see cref="HasErrors"/> is false.</param>
public sealed record CheckResult(ProgramSyntax Program, IReadOnlyList<Diagnostic> Diagnostics)
{
    public bool HasErrors => Diagnostics.Count > 0;

    public SemanticInfo Info { get; init; } = new();
}
