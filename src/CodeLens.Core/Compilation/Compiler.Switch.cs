using System.Collections.Immutable;
using CodeLens.Core.Execution;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Compilation;

/// <summary>
/// A switch becomes one instruction that picks where to continue, followed by the statements of all
/// its sections in order, so that running on into the next case needs no jump at all.
/// </summary>
public sealed partial class Compiler
{
    private void LowerSwitch(SwitchStatement statement)
    {
        var context = new LoopContext(_scopeDepth, IsSwitch: true);
        OpenScope(ScopeKind.SwitchBlock, statement.Span);
        var dispatch = Emit(new SwitchInstruction(statement.Selector, [], Unknown, statement.Selector.Span));

        _loops.Push(context);
        var cases = ImmutableArray.CreateBuilder<SwitchCase>();
        var declared = ImmutableArray<Variable>.Empty;
        for (var i = 0; i < statement.Sections.Count; i++)
        {
            var section = statement.Sections[i];

            // Only code running on from the section above passes here; a chosen case starts below it.
            if (i > 0 && statement.Sections[i - 1].Statements.Count > 0)
            {
                var label = section.Labels[0];
                Emit(new FallThroughInstruction(TextOf(label), label.Span));
            }

            foreach (var label in section.Labels)
            {
                cases.Add(new SwitchCase(
                    label.Value is null ? null : _info.CaseValues[label], TextOf(label), _instructions.Count,
                    declared));
            }

            foreach (var inner in section.Statements)
            {
                Lower(inner);
                if (inner is DeclarationStatement declaration)
                {
                    var type = new TypeSymbol(declaration.Type.Element, declaration.Type.IsArray);
                    declared = declared.Add(new Variable(declaration.Name, type, null));
                }
            }
        }

        _loops.Pop();
        var end = _instructions.Count;
        CloseScope(statement.Span);

        _instructions[dispatch] = new SwitchInstruction(
            statement.Selector, cases.ToImmutable(), end, statement.Selector.Span);
        PatchLoopControls(context, continueTarget: Unknown, breakTarget: _instructions.Count);
    }

    private string TextOf(SwitchLabel label) => label.Value is null ? "default" : _info.CaseValues[label] switch
    {
        CharValue character => $"case '{character.Character}'",
        StringValue text => $"case \"{Diagnostics.Excerpt.Of(text.Text)}\"",
        var value => "case " + value.ToText()
    };
}
