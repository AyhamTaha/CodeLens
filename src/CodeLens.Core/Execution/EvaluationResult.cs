using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Execution;

/// <summary>Exactly one of the two is set.</summary>
public sealed record EvaluationResult(Value? Value, Diagnostic? Error);
