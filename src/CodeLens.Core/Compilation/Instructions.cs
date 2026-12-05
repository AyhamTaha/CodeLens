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
/// <param name="IsDeclaration">False when an existing variable is pointed at the new array.</param>
public sealed record NewArrayInstruction(
    string Name, TypeSymbol Type, Expression? Length, ImmutableArray<ValueSource> Elements, bool IsDeclaration,
    SourceSpan Span) : Instruction(Span)
{
    /// <summary>For new int[a][b]: the length of each row.</summary>
    public Expression? RowLength { get; init; }

    /// <summary>Set when the new array goes into an element, as in a[i] = new int[3];</summary>
    public Expression? Index { get; init; }

    public SourceSpan TargetSpan { get; init; }
}

/// <param name="TargetSpan">The "a[i]" part, used to report an index outside the array.</param>
public sealed record AssignElementInstruction(
    string Name, Expression Index, SourceSpan TargetSpan, Expression Value, SourceSpan Span)
    : Instruction(Span)
{
    /// <summary>For a[i][j]: the row a[i], worked out before the place in it.</summary>
    public IndexExpression? Row { get; init; }
}

/// <summary>A call on a line of its own. A call inside a larger statement is part of that statement.</summary>
public sealed record CallInstruction(CallExpression Call, SourceSpan Span) : Instruction(Span);

/// <summary>Leaves a method. In main it ends the program.</summary>
/// <param name="Value">Null in a void method.</param>
/// <param name="IsImplicit">True for the one at the closing brace of a method, which nobody wrote.</param>
public sealed record ReturnInstruction(Expression? Value, bool IsImplicit, SourceSpan Span) : Instruction(Span);

/// <summary>Waits for the user, then stores what was sent.</summary>
/// <param name="Name">Null when the text is thrown away, as by input.nextLine(); on its own.</param>
/// <param name="DeclaredType">Set when the line declares the variable.</param>
/// <param name="Index">Set when the value goes into one array element.</param>
/// <param name="TargetSpan">The name or "a[i]" part, used to report an index outside the array.</param>
public sealed record ReadInputInstruction(
    string? Name, ScannerMethod Method, TypeSymbol? DeclaredType, Expression? Index, SourceSpan TargetSpan,
    SourceSpan Span) : Instruction(Span)
{
    /// <summary>For a[i][j]: the row a[i], worked out before the place in it.</summary>
    public IndexExpression? Row { get; init; }
}

/// <summary>Scanner name = new Scanner(System.in);</summary>
public sealed record CreateScannerInstruction(string Name, SourceSpan Span) : Instruction(Span);

/// <summary>input.close();</summary>
public sealed record CloseScannerInstruction(string Name, SourceSpan Span) : Instruction(Span);

/// <param name="Value">Null when println() only ends the line.</param>
public sealed record OutputInstruction(Expression? Value, bool AppendsNewLine, SourceSpan Span) : Instruction(Span);

/// <summary>Tests a condition: continues with the next instruction if true, otherwise at FalseTarget.</summary>
/// <param name="Condition">Null for a for loop without a condition, which is always true.</param>
public sealed record BranchInstruction(ControlKind Kind, Expression? Condition, int FalseTarget, SourceSpan Span)
    : Instruction(Span);

/// <summary>
/// The header of a for-each loop. It takes the next element into a new variable of the body, or
/// ends the loop when none is left. The first time, it also works out which array to go through.
/// </summary>
/// <param name="ExitTarget">Where to go when no element is left.</param>
public sealed record ForEachInstruction(
    TypeSymbol Type, string Name, Expression Source, int ExitTarget, SourceSpan Span) : Instruction(Span);

/// <summary>Compares the value of a switch with its cases and continues at the one that matches.</summary>
/// <param name="NoMatchTarget">Where to go when no case matches and there is no default.</param>
public sealed record SwitchInstruction(
    Expression Selector, ImmutableArray<SwitchCase> Cases, int NoMatchTarget, SourceSpan Span) : Instruction(Span);

/// <param name="Value">Null for default.</param>
/// <param name="Label">The label as it reads in an explanation, such as "case 2".</param>
/// <param name="Declared">Variables declared above this label, which exist here without a value.</param>
public sealed record SwitchCase(Value? Value, string Label, int Target, ImmutableArray<Variable> Declared);

/// <summary>Running on from one section of a switch into the next, because no break stopped it.</summary>
public sealed record FallThroughInstruction(string Label, SourceSpan Span) : Instruction(Span);

/// <summary>break or continue: closes the blocks inside the loop or switch, then jumps.</summary>
public sealed record LoopControlInstruction(ControlKind Kind, int ScopesToExit, int Target, SourceSpan Span)
    : Instruction(Span);

public sealed record JumpInstruction(int Target, SourceSpan Span) : SilentInstruction(Span);

public sealed record EnterScopeInstruction(ScopeKind Kind, SourceSpan Span) : SilentInstruction(Span);

public sealed record ExitScopeInstruction(SourceSpan Span) : SilentInstruction(Span);
