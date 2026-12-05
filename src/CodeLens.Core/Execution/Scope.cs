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

    private Scope(ScopeKind kind, ImmutableList<Variable> variables, ImmutableDictionary<string, int> positions,
        ForEachPlace? place = null)
    {
        Place = place;
        Kind = kind;
        Variables = variables;
        _positions = positions;
    }

    /// <summary>The outermost scope, before anything is declared.</summary>
    public static Scope Empty { get; } = Open(ScopeKind.Program);

    public ScopeKind Kind { get; }

    public ImmutableList<Variable> Variables { get; }

    /// <summary>For the scope of a for-each loop that has started: where it is in its array.</summary>
    public ForEachPlace? Place { get; }

    public static Scope Open(ScopeKind kind) =>
        new(kind, ImmutableList<Variable>.Empty, ImmutableDictionary.Create<string, int>(StringComparer.Ordinal));

    public Variable? Find(string name) => _positions.TryGetValue(name, out var i) ? Variables[i] : null;

    public Scope Declare(Variable variable) =>
        new(Kind, Variables.Add(variable), _positions.Add(variable.Name, Variables.Count), Place);

    /// <summary>Replaces an already declared variable. O(log n).</summary>
    public Scope Update(Variable variable) =>
        new(Kind, Variables.SetItem(_positions[variable.Name], variable), _positions, Place);

    public Scope MoveTo(ForEachPlace place) => new(Kind, Variables, _positions, place);
}
