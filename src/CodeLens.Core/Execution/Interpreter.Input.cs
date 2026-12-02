using CodeLens.Core.Compilation;
using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Execution;

/// <summary>
/// A reading line runs in two parts. <see cref="Step"/> stops in the middle of it and asks;
/// <see cref="ProvideInput"/> finishes it with the answer. Neither of them waits.
/// </summary>
public sealed partial class Interpreter
{
    /// <summary>
    /// Stores the user's text and completes the step. Text of the wrong kind leaves the program
    /// waiting, with the reason in the request. Returns the same state if nothing was asked.
    /// </summary>
    public ExecutionState ProvideInput(CompiledProgram program, ExecutionState state, string text)
    {
        if (state.Status != ExecutionStatus.WaitingForInput)
        {
            return state;
        }

        var instruction = (ReadInputInstruction)program.Instructions[state.InstructionPointer];
        var pending = state.Pending!;

        var parsed = InputParser.Parse(text, instruction.InputType, limits, instruction.Span);
        if (parsed.Error is not null)
        {
            return state with { Pending = pending with { Rejection = parsed.Error } };
        }

        var record = new InputRecord(instruction.Name, pending.Index, text, instruction.Span.Line);
        var answered = state with { Pending = null, Inputs = state.Inputs.Add(record), Received = record };
        var value = parsed.Value!;

        var stored = instruction.DeclaredType is { } type
            ? AddVariable(answered, new Variable(instruction.Name, type, value.WidenTo(type.Scalar)))
            : pending.Index is { } index
                ? StoreElement(answered, instruction.Name, index, value)
                : StoreVariable(answered, instruction.Name, value);

        var completed = MoveTo(program, stored, instruction, state.InstructionPointer + 1);
        return CountStoredText(state with { Pending = null }, completed, instruction);
    }

    /// <summary>Asks for a value. An index is checked first, so nobody types a value that has no place.</summary>
    private ExecutionState RequestInput(ExecutionState state, ReadInputInstruction instruction,
        List<ElementRead> reads)
    {
        int? index = null;
        if (instruction.Index is not null)
        {
            var position = FindElement(state, instruction, instruction.Name, instruction.Index,
                instruction.TargetSpan, reads, out var found);
            if (position is not null)
            {
                return position;
            }

            index = found;
        }

        return state with
        {
            Status = ExecutionStatus.WaitingForInput,
            NextLine = instruction.Span.Line,
            Pending = new PendingInput(instruction.Name, instruction.InputType, index)
        };
    }
}
