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
        _ => NullValue.Instance
    };

    /// <summary>
    /// The value as stored in a variable of the target type: an int widens to double. A double
    /// reaches an int only through a compound assignment such as +=, which casts as Java does.
    /// </summary>
    public Value ConvertTo(ScalarType target) => (this, target) switch
    {
        (IntValue number, ScalarType.Double) => new DoubleValue(number.Number),
        (DoubleValue number, ScalarType.Int) => new IntValue(ToIntAsJava(number.Number)),
        _ => this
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

public sealed record StringValue(string Text) : Value
{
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

public sealed record ArrayValue(ScalarType ElementType, ImmutableList<Value> Elements) : Value
{
    public override TypeSymbol Type => new(ElementType, IsArray: true);

    public override string ToText() => "{ " + string.Join(", ", Elements.Select(element => element.ToText())) + " }";

    // Records compare lists by reference; two arrays with the same contents should be equal.
    public bool Equals(ArrayValue? other) =>
        other is not null && ElementType == other.ElementType && Elements.SequenceEqual(other.Elements);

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
