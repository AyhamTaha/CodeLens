using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Syntax;

public abstract record Statement(SourceSpan Span) : SyntaxNode(Span);

public sealed record DeclarationStatement(
    TypeSyntax Type, string Name, SourceSpan NameSpan, ValueSource? Initializer, SourceSpan Span,
    bool IsFinal = false) : Statement(Span);

/// <summary>Scanner name = new Scanner(System.in);</summary>
public sealed record ScannerStatement(string Name, SourceSpan NameSpan, SourceSpan Span) : Statement(Span);

/// <summary>input.nextLine(); on its own: the text is read and thrown away.</summary>
public sealed record DiscardInputStatement(InputSource Input, SourceSpan Span) : Statement(Span);

/// <summary>input.close();</summary>
public sealed record CloseScannerStatement(string Scanner, SourceSpan ScannerSpan, SourceSpan Span) : Statement(Span);

/// <summary>The left side of an assignment: a variable, or one element when Index is set.</summary>
public sealed record AssignmentTarget(string Name, Expression? Index, SourceSpan Span) : SyntaxNode(Span)
{
    /// <summary>For a[i][j]: the row a[i]. Index is then the place j in that row.</summary>
    public IndexExpression? Row { get; init; }
}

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

/// <summary>for (int x : values): runs the body once for each element of an array.</summary>
/// <param name="HeaderSpan">From for to the closing parenthesis, which is what each round runs.</param>
public sealed record ForEachStatement(
    TypeSyntax Type, string Name, SourceSpan NameSpan, Expression Source, BlockStatement Body,
    SourceSpan HeaderSpan, SourceSpan Span, bool IsFinal = false) : Statement(Span);

public sealed record ForStatement(
    Statement? Initializer, Expression? Condition, Statement? Update, BlockStatement Body, SourceSpan Span)
    : Statement(Span);

public sealed record SwitchStatement(Expression Selector, IReadOnlyList<SwitchSection> Sections, SourceSpan Span)
    : Statement(Span);

/// <summary>The labels written together, and the statements up to the next label.</summary>
public sealed record SwitchSection(IReadOnlyList<SwitchLabel> Labels, IReadOnlyList<Statement> Statements);

/// <param name="Value">Null for default.</param>
public sealed record SwitchLabel(Expression? Value, SourceSpan Span) : SyntaxNode(Span);

/// <summary>A call on a line of its own, such as show(values); a returned value is dropped.</summary>
public sealed record CallStatement(CallExpression Call, SourceSpan Span) : Statement(Span);

/// <param name="Value">Null for return; on its own.</param>
public sealed record ReturnStatement(Expression? Value, SourceSpan Span) : Statement(Span);

public sealed record Parameter(TypeSyntax Type, string Name, SourceSpan NameSpan) : SyntaxNode(NameSpan);

/// <summary>A static method of the program.</summary>
/// <param name="ReturnType">Null for void.</param>
/// <param name="Span">From the first word to the closing brace.</param>
/// <param name="ClosingBrace">Where a void method returns when it runs to its end.</param>
public sealed record MethodDeclaration(
    string Name, SourceSpan NameSpan, TypeSyntax? ReturnType, IReadOnlyList<Parameter> Parameters,
    BlockStatement Body, SourceSpan ClosingBrace, SourceSpan Span) : SyntaxNode(Span);

public sealed record BreakStatement(SourceSpan Span) : Statement(Span);

public sealed record ContinueStatement(SourceSpan Span) : Statement(Span);
