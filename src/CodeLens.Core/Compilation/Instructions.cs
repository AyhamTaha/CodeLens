using System.Collections.Immutable;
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

/// <summary>Creates an array, either of a given length or from a list of elements.</summary>
/// <param name="Length">Set for "new T[n]"; null when Elements lists the contents.</param>
public sealed record DeclareArrayInstruction(
    string Name, TypeSymbol Type, Expression? Length, ImmutableArray<Expression> Elements, SourceSpan Span)
    : Instruction(Span);

/// <param name="TargetSpan">The "a[i]" part, used to report an index outside the array.</param>
public sealed record AssignElementInstruction(
    string Name, Expression Index, SourceSpan TargetSpan, Expression Value, SourceSpan Span)
    : Instruction(Span);

/// <summary>Waits for the user, then stores what was sent.</summary>
/// <param name="DeclaredType">Set when the line declares the variable.</param>
/// <param name="Index">Set when the value goes into one array element.</param>
/// <param name="TargetSpan">The name or "a[i]" part, used to report an index outside the array.</param>
public sealed record ReadInputInstruction(
    string Name, ScannerMethod Method, TypeSymbol? DeclaredType, Expression? Index, SourceSpan TargetSpan,
    SourceSpan Span) : Instruction(Span);

/// <summary>Scanner name = new Scanner(System.in);</summary>
public sealed record CreateScannerInstruction(string Name, SourceSpan Span) : Instruction(Span);

/// <param name="Value">Null when println() only ends the line.</param>
public sealed record OutputInstruction(Expression? Value, bool AppendsNewLine, SourceSpan Span) : Instruction(Span);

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
