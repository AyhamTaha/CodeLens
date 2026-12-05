namespace CodeLens.Web.Models;

/// <summary>One String object, drawn once however many variables refer to it.</summary>
/// <param name="Text">The text, quoted.</param>
/// <param name="UsedBy">The variables and array elements that refer to it.</param>
public sealed record TextObjectView(string Text, IReadOnlyList<string> UsedBy);
