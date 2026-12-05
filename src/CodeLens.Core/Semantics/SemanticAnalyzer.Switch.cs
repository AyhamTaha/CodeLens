using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Semantics;

public sealed partial class SemanticAnalyzer
{
    private int _switchDepth;

    /// <summary>
    /// The whole body of a switch is one block, as in Java: a name declared under one case is
    /// visible, though perhaps without a value, under the cases below it.
    /// </summary>
    private void CheckSwitch(SwitchStatement statement)
    {
        var selector = TypeOf(statement.Selector);
        if (selector is { } type && type != TypeSymbol.Int && type != TypeSymbol.Char && type != TypeSymbol.String)
        {
            Report(DiagnosticCodes.SwitchSelector,
                $"A switch works with an int, a char or a String, not {type.WithArticle()}.",
                statement.Selector.Span, "Use if and else for other kinds of conditions.");
            selector = null;
        }

        _scopes.Push();
        _switchDepth++;
        var values = new HashSet<Value>();
        var hasDefault = false;

        foreach (var section in statement.Sections)
        {
            foreach (var label in section.Labels)
            {
                if (label.Value is not null)
                {
                    CheckCase(label, label.Value, selector, values);
                }
                else if (hasDefault)
                {
                    Report(DiagnosticCodes.DuplicateCase, "A switch can have only one default.", label.Span,
                        "Remove one of them.");
                }
                else
                {
                    hasDefault = true;
                }
            }

            foreach (var inner in section.Statements)
            {
                CheckStatement(inner);
            }
        }

        _switchDepth--;
        _scopes.Pop();
    }

    private void CheckCase(SwitchLabel label, Expression expression, TypeSymbol? selector, HashSet<Value> values)
    {
        if (TypeOf(expression) is not { } type || selector is not { } wanted)
        {
            return;
        }

        if (!wanted.Accepts(type) && !IsCharConstant(wanted, type, expression))
        {
            Report(DiagnosticCodes.TypeMismatch,
                $"This switch is on {wanted.WithArticle()}, so a case cannot be {type.WithArticle()}.",
                expression.Span, "Give the case a value of the same type as the switch.");
            return;
        }

        if (ConstantOf(expression) is not { } constant)
        {
            Report(DiagnosticCodes.CaseNotConstant, "A case needs a value that is known before the program runs.",
                expression.Span, "Write a value such as 1 or 'a', or a final variable given such a value.");
            return;
        }

        var value = constant.ConvertTo(wanted.Scalar);
        if (!values.Add(value))
        {
            Report(DiagnosticCodes.DuplicateCase, "This case value is already used above.", expression.Span,
                "Every case needs a different value.");
            return;
        }

        _info.CaseValues[label] = value;
    }
}
