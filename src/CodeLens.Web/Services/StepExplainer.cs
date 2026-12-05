using CodeLens.Core.Execution;
using CodeLens.Core.Syntax;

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

        if (state.Pending is { } pending)
        {
            return DescribeRequest(pending, state.NextLine!.Value);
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

        if (state.CreatedScanner is { } scanner)
        {
            return $"created the Scanner {scanner}. It reads the lines you type in the Input panel.";
        }

        if (state.ClosedScanner is { } closed)
        {
            return $"closed the Scanner {closed}. Reading from it after this would stop the program.";
        }

        if (state.Received is { Variable: null } discarded)
        {
            return $"{DescribeReading(state, discarded)} and threw it away. Nothing was stored.";
        }

        if (state.Written is { } written)
        {
            return DescribeOutput(written);
        }

        var change = state.Change ?? throw new InvalidOperationException("The step has nothing to describe.");
        var description = DescribeChange(state, change);
        return state.Received is { } read ? $"{DescribeReading(state, read)} and {description}" : description;
    }

    /// <summary>Says where the text came from, and what the Scanner left behind.</summary>
    private static string DescribeReading(ExecutionState state, InputRecord read)
    {
        var taken = ValueFormatter.Quote(read.Text, MaxQuotedLength);
        var source = (read.FromEarlierLine, read.Text.Length) switch
        {
            (true, 0) => "took the empty rest of the line already typed, without waiting,",
            (true, _) => $"took {taken} from the line already typed, without waiting,",
            (false, 0) => "read your empty line",
            _ => $"read {taken} from your line"
        };

        if (read.Kept is { } kept && read.Text.Length > 1)
        {
            source = $"{source.TrimEnd(',')}, kept only its first character {ValueFormatter.Format(kept)},";
        }

        // Spaces alone are not worth a mention here; the Input panel always shows what is left.
        return string.IsNullOrWhiteSpace(state.InputBuffer)
            ? source
            : $"{source} (still on the line: {ValueFormatter.Quote(state.InputBuffer, MaxQuotedLength)})";
    }

    private static string DescribeRequest(PendingInput pending, int line)
    {
        var wanted = pending.Method switch
        {
            ScannerMethod.NextInt => "a whole number",
            ScannerMethod.NextDouble => "a number",
            ScannerMethod.NextBoolean => "true or false",
            ScannerMethod.Next or ScannerMethod.NextChar => "a word",
            _ => "a line of text"
        };
        var ask = pending.Variable is { } variable
            ? $"Type {wanted} for {WorkspaceViewBuilder.TargetOf(variable, pending.Index)} in the Input panel, " +
                "then press Send."
            : $"Type {wanted} in the Input panel, then press Send. It will be thrown away.";

        return pending.Rejection is { } rejection
            ? $"That input was not accepted: {rejection.Message} Line {line} is still waiting. {ask}"
            : $"Line {line} is waiting for input. {ask}";
    }

    private static string DescribeChange(ExecutionState state, VariableChange change)
    {
        var value = change.NewValue is null ? null : ValueFormatter.Format(change.NewValue, MaxQuotedLength);

        if (change.IsDeclaration)
        {
            var type = state.Find(change.Name)!.Type;
            return change.NewValue switch
            {
                null => $"declared {type} {change.Name}. It has no value yet.",
                ArrayValue array => $"declared {type} {change.Name} with {Count(array)}: {value}.",
                _ => $"declared {type} {change.Name} with the value {value}."
            };
        }

        var target = WorkspaceViewBuilder.TargetOf(change.Name, change.Index);

        if (change.OldValue is null)
        {
            return $"gave {target} its first value, {value}.";
        }

        return change.OldValue.Equals(change.NewValue)
            ? $"assigned {target} the value it already had, {value}."
            : $"changed {target} from {ValueFormatter.Format(change.OldValue, MaxQuotedLength)} to {value}.";
    }

    private static string Count(ArrayValue array) =>
        array.Elements.Count == 1 ? "1 element" : $"{array.Elements.Count} elements";

    private static string DescribeControl(ControlOutcome control) => (control.Kind, control.ConditionValue) switch
    {
        (ControlKind.If, true) => "checked the if condition: it is true, so its block runs.",
        (ControlKind.If, false) => "checked the if condition: it is false, so its block is skipped.",
        (ControlKind.While, true) => "checked the while condition: it is true, so the loop body runs.",
        (ControlKind.While, false) => "checked the while condition: it is false, so the loop ends.",
        (ControlKind.For, true) => "checked the for condition: it is true, so the loop body runs.",
        (ControlKind.For, false) => "checked the for condition: it is false, so the loop ends.",
        (ControlKind.For, null) => "started a round of a for loop that has no condition.",
        (ControlKind.DoWhile, true) => "checked the do-while condition: it is true, so the body runs again.",
        (ControlKind.DoWhile, false) => "checked the do-while condition: it is false, so the loop ends.",
        (ControlKind.Break, _) => "used break to leave the loop.",
        (ControlKind.Continue, _) => "used continue to skip the rest of this round.",
        (ControlKind.Switch, _) => DescribeSwitch(control),
        (ControlKind.SwitchBreak, _) => "used break to leave the switch.",
        (ControlKind.FallThrough, _) =>
            $"was reached without a break, so execution falls through into {control.Label}.",
        _ => throw new InvalidOperationException($"{control.Kind} cannot be described.")
    };

    private static string DescribeSwitch(ControlOutcome control)
    {
        var value = ValueFormatter.Format(control.Selector!, MaxQuotedLength);
        return control.Label switch
        {
            null => $"compared the switch value {value} with the cases: none matches and there is no default, " +
                "so the switch is skipped.",
            "default" => $"compared the switch value {value} with the cases: none matches, so it continues at default.",
            var label => $"compared the switch value {value} with the cases and continues at {label}."
        };
    }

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
