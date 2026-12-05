using CodeLens.Core.Execution;

namespace CodeLens.Core.Semantics;

/// <summary>What a declared name stands for.</summary>
/// <param name="Type">Null for a name that holds no value: a Scanner, or the args of main.</param>
internal sealed record Symbol(TypeSymbol? Type, bool IsFinal = false, bool IsScanner = false, Value? Constant = null);
