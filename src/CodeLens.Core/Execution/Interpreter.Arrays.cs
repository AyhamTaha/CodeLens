using System.Collections.Immutable;
using System.Globalization;
using CodeLens.Core.Compilation;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>Creating arrays and writing their elements.</summary>
public sealed partial class Interpreter
{
    private ExecutionState DeclareArray(CompiledProgram program, ExecutionState state,
        DeclareArrayInstruction instruction, List<ElementRead> reads)
    {
        var elementType = instruction.Type.Scalar;
        var length = instruction.Elements.Length;

        if (instruction.Length is not null)
        {
            var result = Evaluate(state, instruction.Length, reads);
            if (result.Error is not null)
            {
                return Fault(state, instruction, result.Error);
            }

            length = ((IntValue)result.Value!).Number;
        }

        // Checked before anything is allocated.
        if (length < 1 || length > limits.MaxArrayLength)
        {
            return Fault(state, instruction, new Diagnostic(DiagnosticCodes.BadArrayLength,
                string.Create(CultureInfo.InvariantCulture, $"An array cannot have {length} elements."),
                instruction.Span,
                string.Create(CultureInfo.InvariantCulture,
                    $"An array has from 1 to {limits.MaxArrayLength} elements.")));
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
                var result = Evaluate(state, expression, reads);
                if (result.Error is not null)
                {
                    return Fault(state, instruction, result.Error);
                }

                elements.Add(result.Value!.WidenTo(elementType));
            }
        }

        var array = new ArrayValue(elementType, elements.ToImmutable());
        var declared = AddVariable(state, new Variable(instruction.Name, instruction.Type, array));
        return MoveTo(program, declared, instruction, state.InstructionPointer + 1);
    }

    private ExecutionState AssignElement(CompiledProgram program, ExecutionState state,
        AssignElementInstruction instruction, List<ElementRead> reads)
    {
        var fault = FindElement(state, instruction, instruction.Name, instruction.Index,
            instruction.TargetSpan, reads, out var index);
        if (fault is not null)
        {
            return fault;
        }

        var result = Evaluate(state, instruction.Value, reads);
        if (result.Error is not null)
        {
            return Fault(state, instruction, result.Error);
        }

        var assigned = StoreElement(state, instruction.Name, index, result.Value!);
        return MoveTo(program, assigned, instruction, state.InstructionPointer + 1);
    }

    /// <summary>Works out which element "name[position]" means.</summary>
    /// <returns>A faulted state if there is no such element, otherwise null.</returns>
    private ExecutionState? FindElement(ExecutionState state, Instruction instruction, string name,
        Expression position, SourceSpan targetSpan, List<ElementRead> reads, out int index)
    {
        index = 0;
        var result = Evaluate(state, position, reads);
        if (result.Error is not null)
        {
            return Fault(state, instruction, result.Error);
        }

        index = ((IntValue)result.Value!).Number;
        var length = ArrayNamed(state, name).Elements.Count;

        return index >= 0 && index < length
            ? null
            : Fault(state, instruction, ExpressionEvaluator.IndexOutOfRange(name, index, length, targetSpan));
    }

    // An array receives its value where it is declared, so it is never unassigned.
    private static ArrayValue ArrayNamed(ExecutionState state, string name) => (ArrayValue)state.Find(name)!.Value!;

    /// <summary>Replaces one element, which FindElement has already checked, and records the change.</summary>
    private static ExecutionState StoreElement(ExecutionState state, string name, int index, Value value)
    {
        var array = ArrayNamed(state, name);
        var widened = value.WidenTo(array.ElementType);
        var updated = array with { Elements = array.Elements.SetItem(index, widened) };

        return Store(state, state.Find(name)! with { Value = updated }) with
        {
            Change = new VariableChange(name, array.Elements[index], widened, IsDeclaration: false, index)
        };
    }
}
