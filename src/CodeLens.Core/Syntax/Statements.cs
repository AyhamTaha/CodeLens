using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Syntax;

public abstract record Statement(SourceSpan Span) : SyntaxNode(Span);

public sealed record DeclarationStatement(
    TypeSyntax Type, string Name, SourceSpan NameSpan, ValueSource? Initializer, SourceSpan Span,
    bool IsFinal = false) : Statement(Span);

/// <summary>Scanner name = new Scanner(System.in);</summary>
public sealed record ScannerStatement(string Name, SourceSpan NameSpan, SourceSpan Span) : Statement(Span);

/// <summary>The left side of an assignment: a variable, or one element when Index is set.</summary>
public sealed record AssignmentTarget(string Name, Expression? Index, SourceSpan Span) : SyntaxNode(Span);

public sealed record AssignmentStatement(
    AssignmentTarget Target, AssignmentOperator Operator, ValueSource Value, SourceSpan Span)
    : Statement(Span);

public sealed record IncrementStatement(AssignmentTarget Target, bool IsDecrement, SourceSpan Span)
    : Statement(Span);

/// <param name="Value">Null for System.out.println() with nothing to write.</param>
/// <param name="AppendsNewLine">True for println, false for print.</param>
public sealed record OutputStatement(Expression? Value, bool AppendsNewLine, SourceSpan Span) : Statement(Span);

public sealed record BlockStatement(IReadOnlyList<Statement> Statements, SourceSpan Span) : Statement(Span);

/// <param name="Else">Either a <see cref="BlockStatement"/> or another <see cref="IfStatement"/>.</param>
public sealed record IfStatement(Expression Condition, BlockStatement Then, Statement? Else, SourceSpan Span)
    : Statement(Span);

public sealed record WhileStatement(Expression Condition, BlockStatement Body, SourceSpan Span) : Statement(Span);

public sealed record DoWhileStatement(BlockStatement Body, Expression Condition, SourceSpan Span) : Statement(Span);

public sealed record ForStatement(
    Statement? Initializer, Expression? Condition, Statement? Update, BlockStatement Body, SourceSpan Span)
    : Statement(Span);

public sealed record BreakStatement(SourceSpan Span) : Statement(Span);

public sealed record ContinueStatement(SourceSpan Span) : Statement(Span);
