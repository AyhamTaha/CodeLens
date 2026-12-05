using CodeLens.Core.Execution;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Semantics;

/// <summary>
/// What the checker works out about single nodes and the later stages need. Nodes are looked up by
/// identity, because two equal pieces of source in different places can have different types.
/// </summary>
public sealed class SemanticInfo
{
    /// <summary>The type each ?: gives, so that the chosen value can be widened to it.</summary>
    public Dictionary<ConditionalExpression, TypeSymbol> ConditionalTypes { get; } =
        new(ReferenceEqualityComparer.Instance);

    /// <summary>The value of each case label, as the type of its switch.</summary>
    public Dictionary<SwitchLabel, Value> CaseValues { get; } = new(ReferenceEqualityComparer.Instance);
}
