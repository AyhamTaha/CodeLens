using CodeLens.Core.Execution;

namespace CodeLens.Web.Services;

/// <summary>
/// Puts the last step into words. Everything it says is read from the execution state,
/// so it cannot disagree with what the interpreter did.
/// </summary>
public static class StepExplainer
{
    private const int MaxQuotedLength = 60;

    public static string Explain(ExecutionState state)
    {
        if (state.Error is { } error)
        {
            return $"Line {error.Span.Line} stopped the program: {error.Message} " +
                "Memory and output show the moment before it. Use Previous to look back.";
        }

        if (state.ExecutedSpan is not { } executed)
        {
            return state.NextLine is { } first
                ? $"The program was checked and is ready. Line {first} runs next."
                : "The program has no statements to run.";
        }

        var next = state.NextLine is { } line ? $"Line {line} runs next." : "The program has finished.";
        return $"Line {executed.Line} {Describe(state)} {next}";
    }

    private static string Describe(ExecutionState state)
    {
        if (state.Control is { } control)
        {
            return DescribeControl(control);
        }

        if (state.Written is { } written)
        {
            return DescribeOutput(written);
        }

        var change = state.Change ?? throw new InvalidOperationException("The step has nothing to describe.");
        var value = change.NewValue is null ? null : ValueFormatter.Format(change.NewValue, MaxQuotedLength);

        if (change.IsDeclaration)
        {
            var type = state.Find(change.Name)!.Type;
            return value is null
                ? $"declared {type} {change.Name}. It has no value yet."
                : $"declared {type} {change.Name} with the value {value}.";
        }

        if (change.OldValue is null)
        {
            return $"gave {change.Name} its first value, {value}.";
        }

        return change.OldValue.Equals(change.NewValue)
            ? $"assigned {change.Name} the value it already had, {value}."
            : $"changed {change.Name} from {ValueFormatter.Format(change.OldValue, MaxQuotedLength)} to {value}.";
    }

    private static string DescribeControl(ControlOutcome control) => (control.Kind, control.ConditionValue) switch
    {
        (ControlKind.If, true) => "checked the if condition: it is true, so its block runs.",
        (ControlKind.If, false) => "checked the if condition: it is false, so its block is skipped.",
        (ControlKind.While, true) => "checked the while condition: it is true, so the loop body runs.",
        (ControlKind.While, false) => "checked the while condition: it is false, so the loop ends.",
        (ControlKind.For, true) => "checked the for condition: it is true, so the loop body runs.",
        (ControlKind.For, false) => "checked the for condition: it is false, so the loop ends.",
        (ControlKind.For, null) => "started a round of a for loop that has no condition.",
        (ControlKind.Break, _) => "used break to leave the loop.",
        (ControlKind.Continue, _) => "used continue to skip the rest of this round.",
        _ => throw new InvalidOperationException($"{control.Kind} cannot be described.")
    };

    private static string DescribeOutput(string written)
    {
        if (written.Length == 0)
        {
            return "wrote nothing, because the text was empty.";
        }

        if (!written.EndsWith('\n'))
        {
            return $"wrote {ValueFormatter.Quote(written, MaxQuotedLength)} to the output.";
        }

        var body = written[..^1];
        return body.Length == 0
            ? "ended the output line."
            : $"printed {ValueFormatter.Quote(body, MaxQuotedLength)} and ended the output line.";
    }
}
