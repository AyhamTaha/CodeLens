using System.Collections.Immutable;
using System.Globalization;
using CodeLens.Core.Compilation;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>Creating arrays and writing their elements.</summary>
public sealed partial class Interpreter
{
    /// <summary>
    /// Creates one array, or an array of rows and the new rows. Everything is worked out and checked
    /// before anything is allocated.
    /// </summary>
    private ExecutionState CreateArray(CompiledProgram program, ExecutionState state,
        NewArrayInstruction instruction, StepLog log)
    {
        // a[i] = new int[n]; works out i before the new array, as Java does.
        int? target = null;
        if (instruction.Index is not null)
        {
            var position = Evaluate(program, state, instruction.Index, log, CalculationRole.Index);
            if (position.Value is null)
            {
                return Interrupt(program, state, instruction, position, log);
            }

            target = position.Value.AsWholeNumber();
        }

        var (contents, stopped) = instruction.Length is null
            ? ReadList(program, state, instruction, log)
            : ReadLengths(program, state, instruction, log);
        if (contents is null)
        {
            return stopped!;
        }

        var type = instruction.Type;
        var (allocated, reference) = Allocate(state, type, contents);
        if (allocated.HeapElements > limits.MaxHeapElements)
        {
            return TooManyElements(state, instruction, string.Create(CultureInfo.InvariantCulture,
                    $"The program created arrays with more than {limits.MaxHeapElements:N0} elements during this run."),
                "Every array is kept so that Previous can return to it. Create arrays before a loop, not inside it.");
        }

        ExecutionState stored;
        if (target is { } index)
        {
            if (CheckIndex(state, instruction, instruction.Name, ReferenceNamed(state, instruction.Name), index,
                    instruction.TargetSpan) is { } fault)
            {
                return fault;
            }

            stored = StoreElement(allocated, instruction.Name, null, index, reference);
        }
        else
        {
            stored = instruction.IsDeclaration
                ? AddVariable(allocated, new Variable(instruction.Name, type, reference))
                : StoreVariable(allocated, instruction.Name, reference);
        }

        return MoveTo(program, stored, instruction, state.InstructionPointer + 1);
    }

    /// <summary>One element of a new array: a value, or the contents of a row that is also new.</summary>
    private sealed record NewElement(Value? Value, IReadOnlyList<Value>? Row = null);

    /// <summary>The contents of new T[a] or new T[a][b].</summary>
    private (IReadOnlyList<NewElement>? Contents, ExecutionState? Stopped) ReadLengths(CompiledProgram program,
        ExecutionState state, NewArrayInstruction instruction, StepLog log)
    {
        var first = Evaluate(program, state, instruction.Length!, log, CalculationRole.Length);
        if (first.Value is null)
        {
            return (null, Interrupt(program, state, instruction, first, log));
        }

        var length = first.Value.AsWholeNumber();
        int? rowLength = null;
        if (instruction.RowLength is not null)
        {
            var second = Evaluate(program, state, instruction.RowLength, log, CalculationRole.RowLength);
            if (second.Value is null)
            {
                return (null, Interrupt(program, state, instruction, second, log));
            }

            rowLength = second.Value.AsWholeNumber();
        }

        if (CheckLength(state, instruction, length) is { } badLength)
        {
            return (null, badLength);
        }

        var value = Value.DefaultOf(instruction.Type.Scalar);
        if (rowLength is not { } width)
        {
            return ([.. Enumerable.Repeat(new NewElement(value), length)], null);
        }

        if (CheckLength(state, instruction, width) is { } badRow)
        {
            return (null, badRow);
        }

        if (CheckSize(state, instruction, length * width) is { } tooLarge)
        {
            return (null, tooLarge);
        }

        // Each row is a new array of its own.
        return ([.. Enumerable.Range(0, length).Select(_ => new NewElement(null, [.. Enumerable.Repeat(value, width)]))],
            null);
    }

    /// <summary>The contents of a list between braces, worked out from left to right.</summary>
    private (IReadOnlyList<NewElement>? Contents, ExecutionState? Stopped) ReadList(CompiledProgram program,
        ExecutionState state, NewArrayInstruction instruction, StepLog log)
    {
        var rows = instruction.Elements.OfType<ArrayListSource>().ToList();
        foreach (var length in rows.Select(row => row.Elements.Count).Prepend(instruction.Elements.Length))
        {
            if (CheckLength(state, instruction, length) is { } badLength)
            {
                return (null, badLength);
            }
        }

        if (instruction.Type.Rank == 2 && CheckSize(state, instruction, rows.Sum(row => row.Elements.Count))
                is { } tooLarge)
        {
            return (null, tooLarge);
        }

        var scalar = instruction.Type.Scalar;
        var contents = new List<NewElement>();
        foreach (var source in instruction.Elements)
        {
            if (source is not ArrayListSource row)
            {
                var result = Evaluate(program, state, (Expression)source, log, CalculationRole.Element, contents.Count);
                if (result.Value is null)
                {
                    return (null, Interrupt(program, state, instruction, result, log));
                }

                contents.Add(new NewElement(result.Value.ConvertTo(scalar)));
                continue;
            }

            var values = new List<Value>();
            foreach (var element in row.Elements)
            {
                var result = Evaluate(program, state, (Expression)element, log, CalculationRole.Element,
                    values.Count, contents.Count);
                if (result.Value is null)
                {
                    return (null, Interrupt(program, state, instruction, result, log));
                }

                values.Add(result.Value.ConvertTo(scalar));
            }

            contents.Add(new NewElement(null, values));
        }

        return (contents, null);
    }

    /// <summary>Adds the array to the heap, and after it its new rows, which take the next numbers.</summary>
    private static (ExecutionState State, ArrayReference Reference) Allocate(ExecutionState state, TypeSymbol type,
        IReadOnlyList<NewElement> contents)
    {
        var reference = new ArrayReference(state.Heap.Count + 1, type.Scalar, type.Rank);
        var elements = ImmutableList.CreateBuilder<Value>();
        var rows = new List<ArrayValue>();
        foreach (var element in contents)
        {
            if (element.Row is { } values)
            {
                rows.Add(new ArrayValue(type.Scalar, [.. values]));
                elements.Add(new ArrayReference(reference.Object + rows.Count, type.Scalar));
            }
            else
            {
                elements.Add(element.Value!);
            }
        }

        var array = new ArrayValue(type.Scalar, elements.ToImmutable(), type.Rank);
        return (state with
        {
            Heap = state.Heap.Add(array).AddRange(rows),
            HeapElements = state.HeapElements + array.Elements.Count + rows.Sum(row => row.Elements.Count)
        }, reference);
    }

    private ExecutionState? CheckLength(ExecutionState state, Instruction instruction, int length) =>
        length >= 0 && length <= limits.MaxArrayLength
            ? null
            : TooManyElements(state, instruction, length < 0
                    ? string.Create(CultureInfo.InvariantCulture,
                        $"NegativeArraySizeException: an array cannot have {length} elements.")
                    : string.Create(CultureInfo.InvariantCulture,
                        $"An array cannot have {length} elements in CodeLens."),
                string.Create(CultureInfo.InvariantCulture, $"Use a length from 0 to {limits.MaxArrayLength}."));

    private ExecutionState? CheckSize(ExecutionState state, Instruction instruction, int elements) =>
        elements <= limits.MaxArrayElements
            ? null
            : TooManyElements(state, instruction, string.Create(CultureInfo.InvariantCulture,
                    $"An array cannot have {elements:N0} elements in all of its rows together in CodeLens."),
                string.Create(CultureInfo.InvariantCulture,
                    $"Use at most {limits.MaxArrayElements:N0} elements in all."));

    private static ExecutionState TooManyElements(ExecutionState state, Instruction instruction, string message,
        string suggestion) =>
        Fault(state, instruction,
            new Diagnostic(DiagnosticCodes.BadArrayLength, message, instruction.Span, suggestion));

    /// <summary>
    /// In Java's order: the row if there is one, the index, then the value, and only then is the
    /// index checked. (In a[i] += v the value reads a[i] first, so there a bad index is found before
    /// v is worked out.)
    /// </summary>
    private ExecutionState AssignElement(CompiledProgram program, ExecutionState state,
        AssignElementInstruction instruction, StepLog log)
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

        var position = Evaluate(program, state, instruction.Index, log, CalculationRole.Index);
        if (position.Value is null)
        {
            return Interrupt(program, state, instruction, position, log);
        }

        var result = Evaluate(program, state, instruction.Value, log, CalculationRole.Value);
        if (result.Value is null)
        {
            return Interrupt(program, state, instruction, result, log);
        }

        var index = position.Value.AsWholeNumber();
        var (name, array) = Written(state, instruction.Name, row);
        if (CheckIndex(state, instruction, name, array, index, instruction.TargetSpan) is { } fault)
        {
            return fault;
        }

        var assigned = StoreElement(state, instruction.Name, row, index, result.Value);
        return MoveTo(program, assigned, instruction, state.InstructionPointer + 1);
    }

    /// <summary>Works out the row a[i], which also checks i.</summary>
    private (RowPlace? Row, ExecutionState? Stopped) FindRow(CompiledProgram program, ExecutionState state,
        Instruction instruction, IndexExpression row, StepLog log)
    {
        var result = Evaluate(program, state, row, log, CalculationRole.Row);
        if (result.Value is null)
        {
            return (null, Interrupt(program, state, instruction, result, log));
        }

        // The value of i again, which cannot fail now: its calls have returned and nothing changed.
        var number = _evaluator.Evaluate(row.Index, name => state.Find(name)?.Value,
            conditionalTypes: program.ConditionalTypes, heap: state.Heap, known: log.Known,
            constants: program.StringConstants).Value!;
        return (new RowPlace(number.AsWholeNumber(), (ArrayReference)result.Value), null);
    }

    /// <summary>The array a place is in, and what to call it.</summary>
    private static (string Name, ArrayReference Array) Written(ExecutionState state, string name, RowPlace? row) =>
        row is null
            ? (name, ReferenceNamed(state, name))
            : (string.Create(CultureInfo.InvariantCulture, $"{name}[{row.Number}]"), row.Array);

    /// <returns>A faulted state if the array has no such element, otherwise null.</returns>
    private static ExecutionState? CheckIndex(ExecutionState state, Instruction instruction, string name,
        ArrayReference array, int index, SourceSpan targetSpan)
    {
        var length = state.ArrayOf(array).Elements.Count;

        return index >= 0 && index < length
            ? null
            : Fault(state, instruction, ExpressionEvaluator.IndexOutOfRange(name, index, length, targetSpan));
    }

    // An array receives its value where it is declared, so it is never unassigned.
    private static ArrayReference ReferenceNamed(ExecutionState state, string name) =>
        (ArrayReference)state.Find(name)!.Value!;

    /// <summary>Replaces one element, whose index has been checked, and records the change.</summary>
    private static ExecutionState StoreElement(ExecutionState state, string name, RowPlace? row, int index,
        Value value)
    {
        var reference = Written(state, name, row).Array;
        var array = state.ArrayOf(reference);
        var widened = value.ConvertTo(array.ElementType);
        var updated = array with { Elements = array.Elements.SetItem(index, widened) };

        return state with
        {
            Heap = state.Heap.SetItem(reference.Object - 1, updated),
            Change = new VariableChange(name, array.Elements[index], widened, IsDeclaration: false, index)
            {
                Object = reference.Object,
                Row = row?.Number
            }
        };
    }
}
