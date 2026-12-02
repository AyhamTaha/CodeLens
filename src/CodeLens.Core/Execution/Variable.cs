using CodeLens.Core.Semantics;

namespace CodeLens.Core.Execution;

/// <param name="Value">Null while the variable is unassigned.</param>
public sealed record Variable(string Name, TypeSymbol Type, Value? Value);
