namespace CodeLens.Core.Execution;

/// <summary>What the last step wrote to memory, for highlighting and explanations.</summary>
/// <param name="Index">Set when one array element was written. The values are then the element's.</param>
public sealed record VariableChange(
    string Name, Value? OldValue, Value? NewValue, bool IsDeclaration, int? Index = null)
{
    /// <summary>The number of the array that was written into, when one element changed.</summary>
    public int? Object { get; init; }

    /// <summary>For an element of a two-dimensional array: the row, and Index is the place in it.</summary>
    public int? Row { get; init; }
}
