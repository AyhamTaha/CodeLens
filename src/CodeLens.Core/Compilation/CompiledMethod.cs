using System.Collections.Immutable;
using CodeLens.Core.Semantics;

namespace CodeLens.Core.Compilation;

public sealed record MethodParameter(string Name, TypeSymbol Type);

/// <param name="ReturnType">Null for a void method.</param>
/// <param name="Instructions">Ends with the return of the closing brace; jump targets are positions in it.</param>
public sealed record CompiledMethod(
    string Name, ImmutableArray<MethodParameter> Parameters, TypeSymbol? ReturnType,
    ImmutableArray<Instruction> Instructions);
