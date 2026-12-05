using System.Collections.Immutable;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>What a step needed an expression for.</summary>
public enum CalculationRole
{
    /// <summary>The value being stored.</summary>
    Value,

    /// <summary>Which array element is meant.</summary>
    Index,

    Condition,

    /// <summary>The value being printed.</summary>
    Printed,

    /// <summary>The value a switch compares with its cases.</summary>
    Selector,

    /// <summary>The length of a new array.</summary>
    Length,

    /// <summary>The length of each row of a new two-dimensional array.</summary>
    RowLength,

    /// <summary>Which row of a two-dimensional array is meant, before a place in it is written.</summary>
    Row,

    /// <summary>One value of a list between braces.</summary>
    Element,

    /// <summary>The array a for-each loop is about to go through.</summary>
    Source,

    /// <summary>The value a method gives back.</summary>
    Returned
}

/// <summary>One part of an expression and the value it gave.</summary>
public sealed record Evaluated(Expression Node, Value Value);

/// <summary>How one expression was worked out, perhaps only up to a call.</summary>
/// <param name="Parts">
/// Every part that was evaluated, except literals, in the order Java evaluates them. A part that was
/// skipped, such as the right side of a decided &amp;&amp;, is not listed.
/// </param>
/// <param name="Result">The value of the whole expression, or null if it failed or is waiting.</param>
public sealed record Calculation(
    CalculationRole Role, Expression Expression, ImmutableArray<Evaluated> Parts, Value? Result)
{
    /// <summary>For a list element: its index in the list.</summary>
    public int Position { get; init; }

    /// <summary>For an element of a list inside a list: the index of that row.</summary>
    public int? ListRow { get; init; }

    /// <summary>The call that has to run before the rest can be worked out.</summary>
    public CallExpression? Waiting { get; init; }
}
