using CodeLens.Core.Syntax;

namespace CodeLens.Core.Semantics;

/// <summary>The type of a variable or value, for example int or double[].</summary>
public readonly record struct TypeSymbol(ScalarType Scalar, bool IsArray = false)
{
    public static TypeSymbol Int { get; } = new(ScalarType.Int);

    public static TypeSymbol Double { get; } = new(ScalarType.Double);

    public static TypeSymbol Bool { get; } = new(ScalarType.Bool);

    public static TypeSymbol String { get; } = new(ScalarType.String);

    public static TypeSymbol Char { get; } = new(ScalarType.Char);

    public static TypeSymbol Long { get; } = new(ScalarType.Long);

    /// <summary>As in Java, a char is a number too: the code of the character.</summary>
    public bool IsNumeric =>
        !IsArray && Scalar is ScalarType.Int or ScalarType.Double or ScalarType.Char or ScalarType.Long;

    /// <summary>True for the types that an index or an array length may have.</summary>
    public bool IsWholeNumber => !IsArray && Scalar is ScalarType.Int or ScalarType.Char;

    /// <summary>True when a value of <paramref name="source"/> may be stored in this type.</summary>
    public bool Accepts(TypeSymbol source) =>
        this == source || (this == Int && source == Char) || (this == Long && source.IsWholeNumber) ||
        (this == Double && source.IsNumeric);

    /// <summary>The type as it reads in a sentence: "an int", "a double[]".</summary>
    public string WithArticle() => (Scalar == ScalarType.Int ? "an " : "a ") + ToString();

    /// <summary>The type as Java writes it.</summary>
    public override string ToString() => Scalar switch
    {
        ScalarType.Int => "int",
        ScalarType.Double => "double",
        ScalarType.Bool => "boolean",
        ScalarType.Char => "char",
        ScalarType.Long => "long",
        _ => "String"
    } + (IsArray ? "[]" : string.Empty);
}
