namespace CodeLens.Web.Models;

public sealed record ArrayView(string Name, string ElementType, IReadOnlyList<ArrayCellView> Cells);
