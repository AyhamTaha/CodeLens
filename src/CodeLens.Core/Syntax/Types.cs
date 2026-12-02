using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Syntax;

public enum ScalarType
{
    Int,
    Double,
    Bool,
    String
}

/// <summary>A type as written in a declaration, for example "int" or "double[]".</summary>
public sealed record TypeSyntax(ScalarType Element, bool IsArray, SourceSpan Span) : SyntaxNode(Span);
