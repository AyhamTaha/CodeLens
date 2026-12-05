namespace CodeLens.Core.Execution;

/// <summary>An array element whose value was used during a step.</summary>
public sealed record ElementRead(string Array, int Index, int Object);
