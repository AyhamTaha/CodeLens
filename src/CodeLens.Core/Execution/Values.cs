using System.Collections.Immutable;
using System.Globalization;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>A value while a program runs. Values are immutable, so saved states can share them.</summary>
public abstract record Value
{
    public abstract TypeSymbol Type { get; }

    /// <summary>The text that print would show.</summary>
    public abstract string ToText();

    /// <summary>What new array elements start as, as in Java.</summary>
    public static Value DefaultOf(ScalarType type) => type switch
    {
        ScalarType.Int => new IntValue(0),
        ScalarType.Double => new DoubleValue(0),
        ScalarType.Bool => new BoolValue(false),
        ScalarType.Char => new CharValue('\0'),
        _ => NullValue.Instance
    };

    /// <summary>
    /// The value as the target type, by Java's rules for a cast. Widening happens on its own; a
    /// narrowing one is only reached through a cast, a compound assignment or a constant.
    /// </summary>
    public Value ConvertTo(ScalarType target) => (this, target) switch
    {
        (IntValue number, ScalarType.Double) => new DoubleValue(number.Number),
        (IntValue number, ScalarType.Char) => new CharValue(unchecked((char)number.Number)),
        (DoubleValue number, ScalarType.Int) => new IntValue(ToIntAsJava(number.Number)),
        (DoubleValue number, ScalarType.Char) => new CharValue(unchecked((char)ToIntAsJava(number.Number))),
        (CharValue character, ScalarType.Int) => new IntValue(character.Character),
        (CharValue character, ScalarType.Double) => new DoubleValue(character.Character),
        (CharValue character, ScalarType.Long) => new LongValue(character.Character),
        (IntValue number, ScalarType.Long) => new LongValue(number.Number),
        (DoubleValue number, ScalarType.Long) => new LongValue(ToLongAsJava(number.Number)),
        (LongValue number, ScalarType.Int) => new IntValue(unchecked((int)number.Number)),
        (LongValue number, ScalarType.Char) => new CharValue(unchecked((char)number.Number)),
        (LongValue number, ScalarType.Double) => new DoubleValue(number.Number),
        _ => this
    };

    private static long ToLongAsJava(double number) =>
        double.IsNaN(number) ? 0
        : number >= long.MaxValue ? long.MaxValue
        : number <= long.MinValue ? long.MinValue
        : (long)number;

    /// <summary>The number of an int, or the code of a char.</summary>
    internal int AsWholeNumber() => this switch
    {
        IntValue number => number.Number,
        CharValue character => character.Character,
        _ => throw new InvalidOperationException($"{Type} is not a whole number.")
    };

    /// <summary>Java's (int) of a double: the fraction is dropped, the extremes are the limits, NaN is 0.</summary>
    private static int ToIntAsJava(double number) =>
        double.IsNaN(number) ? 0
        : number >= int.MaxValue ? int.MaxValue
        : number <= int.MinValue ? int.MinValue
        : (int)number;
}

public sealed record IntValue(int Number) : Value
{
    public override TypeSymbol Type => TypeSymbol.Int;

    public override string ToText() => Number.ToString(CultureInfo.InvariantCulture);
}

/// <summary>A 64-bit whole number, which only Math.round of a double produces.</summary>
public sealed record LongValue(long Number) : Value
{
    public override TypeSymbol Type => TypeSymbol.Long;

    public override string ToText() => Number.ToString(CultureInfo.InvariantCulture);
}

public sealed record CharValue(char Character) : Value
{
    public override TypeSymbol Type => TypeSymbol.Char;

    public override string ToText() => Character.ToString();
}

public sealed record DoubleValue(double Number) : Value
{
    public override TypeSymbol Type => TypeSymbol.Double;

    public override string ToText() => JavaDouble.ToText(Number);
}

public sealed record BoolValue(bool Truth) : Value
{
    public override TypeSymbol Type => TypeSymbol.Bool;

    public override string ToText() => Truth ? "true" : "false";
}

/// <summary>
/// A String. Two values with the same text are equal as records, but Java's == asks whether they are
/// one object, which here is whether they are the same instance. Immutable states share instances, so
/// a value copied from variable to variable stays the same object.
/// </summary>
public sealed record StringValue(string Text) : Value
{
    /// <summary>The object that "" in a program stands for.</summary>
    public static StringValue Empty { get; } = new(string.Empty);

    public override TypeSymbol Type => TypeSymbol.String;

    public override string ToText() => Text;
}

/// <summary>What the elements of a new String array hold in Java.</summary>
public sealed record NullValue : Value
{
    private NullValue()
    {
    }

    public static NullValue Instance { get; } = new();

    public override TypeSymbol Type => TypeSymbol.String;

    public override string ToText() => "null";
}

/// <summary>
/// What an array variable holds, as in Java: not the elements but which array is meant. Two
/// variables with an equal reference share one array, and == compares exactly this.
/// </summary>
/// <param name="Object">The number of the array in <see cref="ExecutionState.Heap"/>, from 1.</param>
/// <param name="ElementType">The type of the single values, also for an array of arrays.</param>
/// <param name="Rank">2 for an array whose elements are references to rows.</param>
public sealed record ArrayReference(int Object, ScalarType ElementType, int Rank = 1) : Value
{
    public override TypeSymbol Type => new(ElementType, Rank);

    public override string ToText() => string.Create(CultureInfo.InvariantCulture, $"array #{Object}");
}

/// <summary>The contents of one array. It lives in the heap; variables hold references to it.</summary>
public sealed record ArrayValue(ScalarType ElementType, ImmutableList<Value> Elements, int Rank = 1) : Value
{
    public override TypeSymbol Type => new(ElementType, Rank);

    public override string ToText() => "{ " + string.Join(", ", Elements.Select(element => element.ToText())) + " }";

    // Records compare lists by reference; two arrays with the same contents should be equal.
    public bool Equals(ArrayValue? other) =>
        other is not null && ElementType == other.ElementType && Rank == other.Rank
        && Elements.SequenceEqual(other.Elements);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(ElementType);
        foreach (var element in Elements)
        {
            hash.Add(element);
        }

        return hash.ToHashCode();
    }
}
