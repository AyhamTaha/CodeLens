namespace CodeLens.Web.Models;

/// <summary>What the input panel asks for.</summary>
/// <param name="VariableName">Where the value goes, or null if it will be thrown away.</param>
/// <param name="Type">The Java type of the value being read.</param>
/// <param name="Reading">What the Scanner method takes from the typed line.</param>
/// <param name="Error">Why the last text was not accepted, or null.</param>
public sealed record InputRequest(
    string? VariableName, string Type, string Reading, string? Error = null, string? Suggestion = null);
