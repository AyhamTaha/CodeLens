namespace CodeLens.Web.Models;

/// <param name="Value">Formatted value, or null when the variable is unassigned.</param>
/// <param name="PreviousValue">Set only when the last step changed this variable.</param>
public sealed record VariableView(string Name, string Type, string? Value, string? PreviousValue = null);
