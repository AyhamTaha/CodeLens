namespace CodeLens.Core.Execution;

/// <summary>One accepted input.</summary>
/// <param name="Text">What was sent, before it was turned into a value.</param>
/// <param name="Line">The line that asked for it.</param>
public sealed record InputRecord(string Variable, int? Index, string Text, int Line);
