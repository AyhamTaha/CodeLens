namespace CodeLens.Core.Execution;

/// <summary>The row a[i] of a two-dimensional array, found before a place in it is written.</summary>
/// <param name="Number">The index i.</param>
/// <param name="Array">The row that was there, which a later call in the statement cannot change.</param>
public sealed record RowPlace(int Number, ArrayReference Array);
