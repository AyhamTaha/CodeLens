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

    /// <summary>
    /// Each expression whose text is known before the program runs, with its object. Java makes one
    /// object for each such text, however often it is written.
    /// </summary>
    public Dictionary<Expression, StringValue> StringConstants { get; } = new(ReferenceEqualityComparer.Instance);

    private readonly Dictionary<string, StringValue> _pool =
        new(StringComparer.Ordinal) { [string.Empty] = StringValue.Empty };

    /// <summary>The one object for a constant text.</summary>
    public StringValue Intern(string text)
    {
        if (!_pool.TryGetValue(text, out var value))
        {
            _pool[text] = value = new StringValue(text);
        }

        return value;
    }

    /// <summary>The value of each case label, as the type of its switch.</summary>
    public Dictionary<SwitchLabel, Value> CaseValues { get; } = new(ReferenceEqualityComparer.Instance);
}
