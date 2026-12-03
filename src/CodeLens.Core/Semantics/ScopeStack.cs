namespace CodeLens.Core.Semantics;

/// <summary>
/// The variables visible at one point of the program: one dictionary per open block.
/// Lookup walks from the innermost block outwards, O(depth), and depth is limited by the parser.
/// </summary>
internal sealed class ScopeStack
{
    private readonly List<Dictionary<string, Symbol>> _scopes = [new(StringComparer.Ordinal)];

    private readonly HashSet<string> _ended = new(StringComparer.Ordinal);

    public IEnumerable<string> VisibleNames => _scopes.SelectMany(scope => scope.Keys);

    public void Push() => _scopes.Add(new(StringComparer.Ordinal));

    public void Pop()
    {
        _ended.UnionWith(_scopes[^1].Keys);
        _scopes.RemoveAt(_scopes.Count - 1);
    }

    /// <summary>True if some block that is now closed declared the name.</summary>
    public bool WasDeclaredInEndedBlock(string name) => _ended.Contains(name);

    public Symbol? Find(string name)
    {
        for (var i = _scopes.Count - 1; i >= 0; i--)
        {
            if (_scopes[i].TryGetValue(name, out var symbol))
            {
                return symbol;
            }
        }

        return null;
    }

    /// <summary>Returns false when the name is already visible; like Java, a local name cannot be hidden.</summary>
    public bool TryDeclare(string name, Symbol symbol) =>
        Find(name) is null && _scopes[^1].TryAdd(name, symbol);
}
