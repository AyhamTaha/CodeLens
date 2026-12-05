using System.Collections.Immutable;
using System.Globalization;
using CodeLens.Core.Compilation;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>Creating arrays and writing their elements.</summary>
public sealed partial class Interpreter
{
    private ExecutionState CreateArray(CompiledProgram program, ExecutionState state,
        NewArrayInstruction instruction, StepLog log)
    {
        var elementType = instruction.Type.Scalar;
        var length = instruction.Elements.Length;

        if (instruction.Length is not null)
        {
            var result = Evaluate(program, state, instruction.Length, log, CalculationRole.Length);
            if (result.Value is null)
            {
                return Interrupt(program, state, instruction, result, log);
            }

            length = result.Value.AsWholeNumber();
        }

        // Checked before anything is allocated.
        if (length < 0 || length > limits.MaxArrayLength)
        {
            return Fault(state, instruction, new Diagnostic(DiagnosticCodes.BadArrayLength,
                length < 0
                    ? string.Create(CultureInfo.InvariantCulture,
                        $"NegativeArraySizeException: an array cannot have {length} elements.")
                    : string.Create(CultureInfo.InvariantCulture,
                        $"An array cannot have {length} elements in CodeLens."),
                instruction.Span,
                string.Create(CultureInfo.InvariantCulture,
                    $"Use a length from 0 to {limits.MaxArrayLength}.")));
        }

        var elements = ImmutableList.CreateBuilder<Value>();
        if (instruction.Length is not null)
        {
            elements.AddRange(Enumerable.Repeat(Value.DefaultOf(elementType), length));
        }
        else
        {
            foreach (var expression in instruction.Elements)
            {
                var result = Evaluate(program, state, expression, log, CalculationRole.Element, elements.Count);
                if (result.Value is null)
                {
                    return Interrupt(program, state, instruction, result, log);
                }

                elements.Add(result.Value.ConvertTo(elementType));
            }
        }

        var allocated = state with { Heap = state.Heap.Add(new ArrayValue(elementType, elements.ToImmutable())) };
        var reference = new ArrayReference(allocated.Heap.Count, elementType);
        var stored = instruction.IsDeclaration
            ? AddVariable(allocated, new Variable(instruction.Name, instruction.Type, reference))
            : StoreVariable(allocated, instruction.Name, reference);
        return MoveTo(program, stored, instruction, state.InstructionPointer + 1);
    }

    /// <summary>
    /// In Java's order: the index, then the value, and only then is the index checked. (In a[i] += v
    /// the value reads a[i] first, so there a bad index is found before v is worked out.)
    /// </summary>
    private ExecutionState AssignElement(CompiledProgram program, ExecutionState state,
        AssignElementInstruction instruction, StepLog log)
    {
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
        if (CheckIndex(state, instruction, instruction.Name, index, instruction.TargetSpan) is { } fault)
        {
            return fault;
        }

        var assigned = StoreElement(state, instruction.Name, index, result.Value);
        return MoveTo(program, assigned, instruction, state.InstructionPointer + 1);
    }

    /// <returns>A faulted state if the array has no such element, otherwise null.</returns>
    private static ExecutionState? CheckIndex(ExecutionState state, Instruction instruction, string name, int index,
        SourceSpan targetSpan)
    {
        var length = ArrayNamed(state, name).Elements.Count;

        return index >= 0 && index < length
            ? null
            : Fault(state, instruction, ExpressionEvaluator.IndexOutOfRange(name, index, length, targetSpan));
    }

    // An array receives its value where it is declared, so it is never unassigned.
    private static ArrayReference ReferenceNamed(ExecutionState state, string name) =>
        (ArrayReference)state.Find(name)!.Value!;

    private static ArrayValue ArrayNamed(ExecutionState state, string name) =>
        state.ArrayOf(ReferenceNamed(state, name));

    /// <summary>Replaces one element, whose index has been checked, and records the change.</summary>
    private static ExecutionState StoreElement(ExecutionState state, string name, int index, Value value)
    {
        var reference = ReferenceNamed(state, name);
        var array = state.ArrayOf(reference);
        var widened = value.ConvertTo(array.ElementType);
        var updated = array with { Elements = array.Elements.SetItem(index, widened) };

        return state with
        {
            Heap = state.Heap.SetItem(reference.Object - 1, updated),
            Change = new VariableChange(name, array.Elements[index], widened, IsDeclaration: false, index)
            {
                Object = reference.Object
            }
        };
    }
}
