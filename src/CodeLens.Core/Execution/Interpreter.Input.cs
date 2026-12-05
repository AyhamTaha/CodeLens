using CodeLens.Core.Compilation;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>
/// Reading works like Java's Scanner: the user sends whole lines, and the program takes words or
/// the rest of a line from them. A reading step finishes at once when the current line still holds
/// what it needs. Otherwise <see cref="Step"/> stops and asks, and <see cref="ProvideInput"/>
/// finishes the step with the new line. Neither of them waits.
/// </summary>
public sealed partial class Interpreter
{
    private ExecutionState RequestInput(CompiledProgram program, ExecutionState state,
        ReadInputInstruction instruction, StepLog log)
    {
        RowPlace? row = null;
        if (instruction.Row is not null)
        {
            var (found, stopped) = FindRow(program, state, instruction, instruction.Row, log);
            if (found is null)
            {
                return stopped!;
            }

            row = found;
        }

        int? index = null;
        if (instruction.Index is not null)
        {
            var position = Evaluate(program, state, instruction.Index, log, CalculationRole.Index);
            if (position.Value is null)
            {
                return Interrupt(program, state, instruction, position, log);
            }

            index = position.Value.AsWholeNumber();
        }

        if (state.ScannerClosed)
        {
            return Fault(state, instruction, new Diagnostic(DiagnosticCodes.ScannerClosed,
                "IllegalStateException: Scanner closed.", instruction.Span,
                "Call close() only after the last time you read."));
        }

        var (token, remaining) = ScannerText.Take(state.InputBuffer, instruction.Method);
        if (token is not null)
        {
            return Complete(program, state with { InputBuffer = remaining }, instruction, row, index, token,
                fromEarlierLine: true);
        }

        return state with
        {
            Status = ExecutionStatus.WaitingForInput,
            NextLine = instruction.Span.Line,
            InputBuffer = null,
            Pending = new PendingInput(instruction.Name, instruction.Method, index) { Row = row }
        };
    }

    /// <summary>Closing also drops what was typed but not read. Closing twice does nothing, as in Java.</summary>
    private static ExecutionState CloseScanner(CompiledProgram program, ExecutionState state,
        CloseScannerInstruction instruction) =>
        MoveTo(program, state with { ScannerClosed = true, ClosedScanner = instruction.Name, InputBuffer = null },
            instruction, state.InstructionPointer + 1);

    /// <summary>
    /// Gives the waiting program one line. Returns the same state if nothing was asked. A line with
    /// nothing on it leaves a program that wants a word still waiting, as in Java.
    /// </summary>
    public ExecutionState ProvideInput(CompiledProgram program, ExecutionState state, string line)
    {
        if (state.Status != ExecutionStatus.WaitingForInput)
        {
            return state;
        }

        var instruction = (ReadInputInstruction)program.Instructions[state.InstructionPointer];
        var pending = state.Pending!;

        if (line.Length > limits.MaxStringLength)
        {
            return Refuse(state, ScannerText.TooLong(line, limits, instruction.Span));
        }

        var (token, remaining) = ScannerText.Take(line, instruction.Method);
        if (token is null)
        {
            return Refuse(state, ScannerText.Nothing(instruction.Span));
        }

        return Complete(program, state with { Pending = null, InputBuffer = remaining }, instruction, pending.Row,
            pending.Index, token, fromEarlierLine: false);
    }

    private static ExecutionState Refuse(ExecutionState state, Diagnostic why) =>
        state with { Pending = state.Pending! with { Rejection = why } };

    /// <summary>Turns the text taken into a value, stores it, and ends the step.</summary>
    private ExecutionState Complete(CompiledProgram program, ExecutionState state, ReadInputInstruction instruction,
        RowPlace? row, int? index, string token, bool fromEarlierLine)
    {
        var parsed = ScannerText.Parse(token, instruction.Method, instruction.Span);
        if (parsed.Error is not null)
        {
            return Fault(state, instruction, parsed.Error);
        }

        // Java reads first and checks the index afterwards.
        if (index is { } element)
        {
            var (shown, array) = Written(state, instruction.Name!, row);
            if (CheckIndex(state, instruction, shown, array, element, instruction.TargetSpan) is { } fault)
            {
                return fault;
            }
        }

        var value = parsed.Value!;
        var record = new InputRecord(instruction.Name, index, token, instruction.Span.Line, fromEarlierLine)
        {
            Row = row?.Number,
            Kept = value as CharValue
        };
        var answered = state with { Inputs = state.Inputs.Add(record), Received = record };

        var stored = instruction.Name is not { } name
            ? answered
            : instruction.DeclaredType is { } type
                ? AddVariable(answered, new Variable(name, type, value.ConvertTo(type.Scalar)))
                : index is { } at
                    ? StoreElement(answered, name, row, at, value)
                    : StoreVariable(answered, name, value);

        var completed = MoveTo(program, stored, instruction, state.InstructionPointer + 1);
        return CountStoredText(state, completed, instruction);
    }
}
