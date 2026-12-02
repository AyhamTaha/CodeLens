using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Parsing;

/// <param name="Program">
/// Contains only the statements that parsed. It must not be executed when there are errors.
/// </param>
public sealed record ParseResult(ProgramSyntax Program, IReadOnlyList<Diagnostic> Diagnostics)
{
    public bool HasErrors => Diagnostics.Count > 0;
}
