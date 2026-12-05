namespace CodeLens.Web.Models;

/// <summary>An array in the heap.</summary>
/// <param name="Label">The number variables refer to it by, such as "#1".</param>
/// <param name="UsedBy">The variables that refer to it.</param>
public sealed record ArrayView(
    string Label, string ElementType, IReadOnlyList<string> UsedBy, IReadOnlyList<ArrayCellView> Cells);
