using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Syntax;

/// <summary>
/// Anything that can appear on the right of "=". Only <see cref="Expression"/> may be nested
/// inside other expressions, so the type system itself keeps input and array creation out of them.
/// </summary>
public abstract record ValueSource(SourceSpan Span) : SyntaxNode(Span);

/// <summary>A Scanner call such as input.nextInt(). The program may pause here waiting for the user.</summary>
public sealed record InputSource(ScannerMethod Method, string Scanner, SourceSpan ScannerSpan, SourceSpan Span)
    : ValueSource(Span);

/// <param name="RowLength">Set for new int[a][b]: the length of each of the a rows.</param>
public sealed record NewArraySource(
    ScalarType ElementType, Expression Length, SourceSpan Span, Expression? RowLength = null) : ValueSource(Span)
{
    public int Rank => RowLength is null ? 1 : 2;
}

/// <summary>Values between braces. In a two-dimensional list, a row may be another such list.</summary>
public sealed record ArrayListSource(IReadOnlyList<ValueSource> Elements, SourceSpan Span) : ValueSource(Span);
