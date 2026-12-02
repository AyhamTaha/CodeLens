using System.Collections.Immutable;

namespace CodeLens.Core.Compilation;

/// <summary>A checked program as a flat list. The instruction pointer is an index into it.</summary>
public sealed record CompiledProgram(ImmutableArray<Instruction> Instructions);
