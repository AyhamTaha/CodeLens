using System.Collections.Immutable;
using CodeLens.Core.Execution;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Compilation;

/// <summary>
/// A checked program: a flat list of instructions for main and one for each other method. An
/// instruction pointer is an index into the list of the method that is running.
/// </summary>
public sealed record CompiledProgram(ImmutableArray<Instruction> Instructions)
{
    public IReadOnlyDictionary<string, CompiledMethod> Methods { get; init; } =
        ImmutableDictionary<string, CompiledMethod>.Empty;

    /// <summary>The object of each expression whose text is known before the run.</summary>
    public IReadOnlyDictionary<Expression, StringValue> StringConstants { get; init; } =
        ImmutableDictionary<Expression, StringValue>.Empty;

    /// <summary>The type each ?: of the program gives.</summary>
    public IReadOnlyDictionary<ConditionalExpression, TypeSymbol> ConditionalTypes { get; init; } =
        ImmutableDictionary<ConditionalExpression, TypeSymbol>.Empty;
}
