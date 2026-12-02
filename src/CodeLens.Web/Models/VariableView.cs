namespace CodeLens.Web.Models;

/// <param name="Value">Formatted value, or null when the variable is unassigned.</param>
/// <param name="ChangeNote">Set only when the last step wrote this variable, e.g. "changed, was 4".</param>
public sealed record VariableView(string Name, string Type, string? Value, string? ChangeNote = null);
