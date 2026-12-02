namespace CodeLens.Core.Execution;

/// <summary>What the last step wrote to memory, for highlighting and explanations.</summary>
public sealed record VariableChange(string Name, Value? OldValue, Value? NewValue, bool IsDeclaration);
