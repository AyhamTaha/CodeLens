using System.Globalization;
using CodeLens.Core.Compilation;
using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Execution;

/// <summary>
/// Bounds the memory of the history. Every state is kept, so what matters is not how much text the
/// program holds now but how much it has stored in all of its steps together.
/// </summary>
public sealed partial class Interpreter
{
    /// <summary>Adds the text a completed step stored to the total, or stops the run.</summary>
    /// <param name="before">The state the step started from, kept if the total is too large.</param>
    private ExecutionState CountStoredText(ExecutionState before, ExecutionState after, Instruction instruction)
    {
        var added = after.Change?.NewValue is { } value ? TextLength(value) : 0;
        for (var i = before.Heap.Count; i < after.Heap.Count; i++)
        {
            added += after.Heap[i].Elements.Sum(TextLength);
        }

        // The arguments of a call and a returned value are texts the step may have built.
        if (after.Called is { } call)
        {
            added += call.Arguments.Sum(TextLength);
        }

        if (after.Returned?.Value is { } returned)
        {
            added += TextLength(returned);
        }

        var total = before.StoredTextLength + added;

        if (added == 0 || total <= limits.MaxStoredTextLength)
        {
            return after with { StoredTextLength = total };
        }

        return Fault(before, instruction, new Diagnostic(DiagnosticCodes.TooMuchStoredText,
            string.Create(CultureInfo.InvariantCulture,
                $"The program stored more than {limits.MaxStoredTextLength:N0} characters of text during this run."),
            instruction.Span,
            "Every step is remembered so that Previous can return to it. Store long text fewer times."));
    }

    /// <summary>
    /// Numbers, booleans and references have a fixed small size; only text is counted. The text of a
    /// new array is counted when the array is created, not each time a variable is pointed at it.
    /// </summary>
    private static int TextLength(Value value) => value is StringValue text ? text.Text.Length : 0;
}
