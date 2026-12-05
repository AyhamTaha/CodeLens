namespace CodeLens.Web.Models;

/// <summary>How one expression of the last step was worked out.</summary>
/// <param name="Title">What the expression was for.</param>
/// <param name="Lines">The expression, rewritten once for each part that was worked out.</param>
/// <param name="Notes">Things about Java that the lines alone do not say.</param>
public sealed record CalculationView(string Title, IReadOnlyList<string> Lines, IReadOnlyList<string> Notes);
