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

    /// <summary>What new array elements start as.</summary>
    public static Value DefaultOf(ScalarType type) => type switch
    {
        ScalarType.Int => new IntValue(0),
        ScalarType.Double => new DoubleValue(0),
        ScalarType.Bool => new BoolValue(false),
        _ => new StringValue(string.Empty)
    };

    /// <summary>Applies the only implicit conversion: int to double.</summary>
    public Value WidenTo(ScalarType target) =>
        this is IntValue number && target == ScalarType.Double ? new DoubleValue(number.Number) : this;
}

public sealed record IntValue(int Number) : Value
{
    public override TypeSymbol Type => TypeSymbol.Int;

    public override string ToText() => Number.ToString(CultureInfo.InvariantCulture);
}

public sealed record DoubleValue(double Number) : Value
{
    public override TypeSymbol Type => TypeSymbol.Double;

    public override string ToText() => Number.ToString(CultureInfo.InvariantCulture);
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
