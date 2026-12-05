using System.Collections.Immutable;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Compilation;

/// <summary>A checked program as a flat list. The instruction pointer is an index into it.</summary>
public sealed record CompiledProgram(ImmutableArray<Instruction> Instructions)
{
    /// <summary>The type each ?: of the program gives.</summary>
    public IReadOnlyDictionary<ConditionalExpression, TypeSymbol> ConditionalTypes { get; init; } =
        ImmutableDictionary<ConditionalExpression, TypeSymbol>.Empty;
}
