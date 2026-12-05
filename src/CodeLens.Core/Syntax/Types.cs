using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Syntax;

public enum ScalarType
{
    Int,
    Double,
    Bool,
    String,
    Char,

    /// <summary>What Math.round of a double gives. It cannot be written in a declaration.</summary>
    Long
}

/// <summary>A type as written in a declaration, for example "int", "double[]" or "int[][]".</summary>
/// <param name="Rank">The pairs of brackets: 0, 1 or 2.</param>
public sealed record TypeSyntax(ScalarType Element, int Rank, SourceSpan Span) : SyntaxNode(Span)
{
    public bool IsArray => Rank > 0;
}
