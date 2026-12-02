namespace CodeLens.Web.Models;

/// <summary>What the input panel asks for.</summary>
/// <param name="Error">Why the last text was not accepted, or null.</param>
public sealed record InputRequest(string VariableName, string Type, string? Error = null, string? Suggestion = null);
