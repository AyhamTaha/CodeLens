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

/// <summary>A type as written in a declaration, for example "int" or "double[]".</summary>
public sealed record TypeSyntax(ScalarType Element, bool IsArray, SourceSpan Span) : SyntaxNode(Span);
