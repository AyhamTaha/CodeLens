using CodeLens.Core.Syntax;

namespace CodeLens.Core.Semantics;

/// <summary>The type of a variable or value, for example int, double[] or int[][].</summary>
/// <param name="Rank">0 for a single value, 1 for an array, 2 for an array of arrays.</param>
public readonly record struct TypeSymbol(ScalarType Scalar, int Rank = 0)
{
    public bool IsArray => Rank > 0;

    /// <summary>The type of one element of an array.</summary>
    public TypeSymbol Element => IsArray
        ? new(Scalar, Rank - 1)
        : throw new InvalidOperationException($"{this} has no elements.");

    public static TypeSymbol Of(TypeSyntax type) => new(type.Element, type.Rank);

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
    } + Brackets(Rank);

    private static string Brackets(int rank) => rank switch
    {
        0 => string.Empty,
        1 => "[]",
        _ => "[][]"
    };
}
