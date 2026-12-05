using System.Collections.Immutable;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>Exactly one of the three is set.</summary>
/// <param name="Call">A method that has to run before the expression can be finished.</param>
public sealed record EvaluationResult(Value? Value, Diagnostic? Error, CallRequest? Call = null);

/// <summary>A call whose arguments have been worked out and whose method has not run yet.</summary>
public sealed record CallRequest(CallExpression Call, ImmutableArray<Value> Arguments)
{
    public string Method => Call.Name;
}
