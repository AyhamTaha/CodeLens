using System.Collections.Immutable;
using CodeLens.Core.Compilation;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>
/// A method that is waiting for a call to return: its variables, and where it will carry on.
/// </summary>
/// <param name="Method">Null for main.</param>
/// <param name="InstructionPointer">The instruction that made the call; it is run again on return.</param>
/// <param name="Known">What that instruction had worked out before the call.</param>
public sealed record CallFrame(
    CompiledMethod? Method, ImmutableList<Scope> Scopes, int InstructionPointer, ImmutableList<Evaluated> Known,
    CallExpression Call);

/// <summary>What a return step did.</summary>
/// <param name="Method">The method that was left.</param>
/// <param name="Value">What it gave back, or null if it is void.</param>
/// <param name="Call">The call returned to, or null for return; in main.</param>
/// <param name="IsImplicit">True when a void method simply reached its closing brace.</param>
public sealed record ReturnOutcome(string Method, Value? Value, CallExpression? Call, bool IsImplicit);
