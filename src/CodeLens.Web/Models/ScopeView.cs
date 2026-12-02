namespace CodeLens.Web.Models;

public sealed record ScopeView(string Name, IReadOnlyList<VariableView> Variables);
