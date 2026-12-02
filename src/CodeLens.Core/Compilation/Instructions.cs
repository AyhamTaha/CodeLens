using CodeLens.Core.Diagnostics;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Compilation;

/// <summary>One thing the interpreter does in one step.</summary>
/// <param name="Span">The source it came from, used to highlight the line.</param>
public abstract record Instruction(SourceSpan Span);

public sealed record DeclareInstruction(string Name, TypeSymbol Type, Expression? Initializer, SourceSpan Span)
    : Instruction(Span);

public sealed record AssignInstruction(string Name, Expression Value, SourceSpan Span) : Instruction(Span);

public sealed record OutputInstruction(Expression Value, bool AppendsNewLine, SourceSpan Span) : Instruction(Span);
