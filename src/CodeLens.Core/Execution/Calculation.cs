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

    /// <summary>One value of a list between braces.</summary>
    Element
}

/// <summary>One part of an expression and the value it gave.</summary>
public sealed record Evaluated(Expression Node, Value Value);

/// <summary>How one expression was worked out.</summary>
/// <param name="Parts">
/// Every part that was evaluated, except literals, in the order Java evaluates them. A part that was
/// skipped, such as the right side of a decided &amp;&amp;, is not listed.
/// </param>
/// <param name="Result">The value of the whole expression, or null if working it out failed.</param>
public sealed record Calculation(
    CalculationRole Role, Expression Expression, ImmutableArray<Evaluated> Parts, Value? Result)
{
    /// <summary>For a list element: its index in the list.</summary>
    public int Position { get; init; }
}
