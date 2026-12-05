using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Syntax;

/// <summary>A side-effect free computation.</summary>
/// <param name="Depth">Height of this subtree. The parser limits it so recursion over a tree is safe.</param>
public abstract record Expression(SourceSpan Span, int Depth) : ValueSource(Span);

public sealed record IntLiteralExpression(int Value, SourceSpan Span) : Expression(Span, 1);

public sealed record DoubleLiteralExpression(double Value, SourceSpan Span) : Expression(Span, 1);

public sealed record BoolLiteralExpression(bool Value, SourceSpan Span) : Expression(Span, 1);

public sealed record StringLiteralExpression(string Value, SourceSpan Span) : Expression(Span, 1);

public sealed record CharLiteralExpression(char Value, SourceSpan Span) : Expression(Span, 1);

/// <summary>(type) operand, such as (int) average.</summary>
public sealed record CastExpression(ScalarType Target, Expression Operand, SourceSpan Span)
    : Expression(Span, Operand.Depth + 1);

/// <summary>condition ? whenTrue : whenFalse</summary>
public sealed record ConditionalExpression(
    Expression Condition, Expression WhenTrue, Expression WhenFalse, SourceSpan Span)
    : Expression(Span, Math.Max(Condition.Depth, Math.Max(WhenTrue.Depth, WhenFalse.Depth)) + 1);

/// <summary>A call such as Math.max(a, b).</summary>
public sealed record MathCallExpression(
    MathMethod Method, IReadOnlyList<Expression> Arguments, SourceSpan MethodSpan, SourceSpan Span)
    : Expression(Span, Arguments.Select(a => a.Depth).DefaultIfEmpty(0).Max() + 1);

/// <summary>A call on a String, such as name.charAt(0).</summary>
public sealed record StringCallExpression(
    Expression Target, StringMethod Method, IReadOnlyList<Expression> Arguments, SourceSpan MethodSpan,
    SourceSpan Span)
    : Expression(Span, Math.Max(Target.Depth, Arguments.Select(a => a.Depth).DefaultIfEmpty(0).Max()) + 1);

/// <summary>A call of one of the program's own methods, such as square(n).</summary>
public sealed record CallExpression(
    string Name, SourceSpan NameSpan, IReadOnlyList<Expression> Arguments, SourceSpan Span)
    : Expression(Span, Arguments.Select(a => a.Depth).DefaultIfEmpty(0).Max() + 1);

public sealed record NameExpression(string Name, SourceSpan Span) : Expression(Span, 1);

public sealed record LengthExpression(string ArrayName, SourceSpan Span) : Expression(Span, 1);

public sealed record IndexExpression(string ArrayName, Expression Index, SourceSpan Span)
    : Expression(Span, Index.Depth + 1);

/// <summary>a[i][j]: an element of the row a[i].</summary>
public sealed record RowElementExpression(IndexExpression Row, Expression Index, SourceSpan Span)
    : Expression(Span, Math.Max(Row.Depth, Index.Depth) + 1);

/// <summary>a[i].length</summary>
public sealed record RowLengthExpression(IndexExpression Row, SourceSpan Span) : Expression(Span, Row.Depth + 1);

public sealed record UnaryExpression(UnaryOperator Operator, Expression Operand, SourceSpan Span)
    : Expression(Span, Operand.Depth + 1);

public sealed record BinaryExpression(BinaryOperator Operator, Expression Left, Expression Right, SourceSpan Span)
    : Expression(Span, Math.Max(Left.Depth, Right.Depth) + 1);
