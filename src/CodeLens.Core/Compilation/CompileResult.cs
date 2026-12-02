using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Compilation;

/// <param name="Program">Null whenever there are diagnostics.</param>
public sealed record CompileResult(CompiledProgram? Program, IReadOnlyList<Diagnostic> Diagnostics);
