namespace CodeLens.Web.Models;

/// <summary>One accepted input, as listed in the input panel.</summary>
public sealed record InputEntryView(int Line, string Target, string Text);
