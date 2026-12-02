using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Compilation;

/// <summary>One operation of the interpreter. A step runs exactly one that is not silent.</summary>
/// <param name="Span">The source it came from, used to highlight the line.</param>
public abstract record Instruction(SourceSpan Span);

/// <summary>Bookkeeping the student does not see as a step of its own.</summary>
public abstract record SilentInstruction(SourceSpan Span) : Instruction(Span);

public sealed record DeclareInstruction(string Name, TypeSymbol Type, Expression? Initializer, SourceSpan Span)
    : Instruction(Span);

public sealed record AssignInstruction(string Name, Expression Value, SourceSpan Span) : Instruction(Span);

public sealed record OutputInstruction(Expression Value, bool AppendsNewLine, SourceSpan Span) : Instruction(Span);

/// <summary>Tests a condition: continues with the next instruction if true, otherwise at FalseTarget.</summary>
/// <param name="Condition">Null for a for loop without a condition, which is always true.</param>
public sealed record BranchInstruction(ControlKind Kind, Expression? Condition, int FalseTarget, SourceSpan Span)
    : Instruction(Span);

/// <summary>break or continue: closes the blocks inside the loop, then jumps.</summary>
public sealed record LoopControlInstruction(ControlKind Kind, int ScopesToExit, int Target, SourceSpan Span)
    : Instruction(Span);

public sealed record JumpInstruction(int Target, SourceSpan Span) : SilentInstruction(Span);

public sealed record EnterScopeInstruction(ScopeKind Kind, SourceSpan Span) : SilentInstruction(Span);

public sealed record ExitScopeInstruction(SourceSpan Span) : SilentInstruction(Span);
