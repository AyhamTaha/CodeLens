using System.Collections.Immutable;

namespace CodeLens.Core.Execution;

/// <summary>
/// The variables of one block: a list that keeps declaration order for display, and a dictionary
/// from name to position for lookup. Both are immutable, so a change creates a new Scope that
/// shares almost all of its memory with the old one.
/// </summary>
public sealed class Scope
{
    private readonly ImmutableDictionary<string, int> _positions;

    private Scope(ImmutableList<Variable> variables, ImmutableDictionary<string, int> positions)
    {
        Variables = variables;
        _positions = positions;
    }

    public static Scope Empty { get; } =
        new(ImmutableList<Variable>.Empty, ImmutableDictionary.Create<string, int>(StringComparer.Ordinal));

    public ImmutableList<Variable> Variables { get; }

    public Variable? Find(string name) => _positions.TryGetValue(name, out var i) ? Variables[i] : null;

    public Scope Declare(Variable variable) =>
        new(Variables.Add(variable), _positions.Add(variable.Name, Variables.Count));

    /// <summary>Replaces an already declared variable. O(log n).</summary>
    public Scope Update(Variable variable) =>
        new(Variables.SetItem(_positions[variable.Name], variable), _positions);
}
