using System.Collections.Immutable;
using System.Globalization;
using CodeLens.Core.Compilation;
using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Execution;

/// <summary>The two instructions that write arrays.</summary>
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
        var position = Evaluate(state, instruction.Index, reads);
        if (position.Error is not null)
        {
            return Fault(state, instruction, position.Error);
        }

        // An array receives its value where it is declared, so it is never unassigned.
        var variable = state.Find(instruction.Name)!;
        var array = (ArrayValue)variable.Value!;
        var index = ((IntValue)position.Value!).Number;

        if (index < 0 || index >= array.Elements.Count)
        {
            return Fault(state, instruction, ExpressionEvaluator.IndexOutOfRange(
                instruction.Name, index, array.Elements.Count, instruction.TargetSpan));
        }

        var result = Evaluate(state, instruction.Value, reads);
        if (result.Error is not null)
        {
            return Fault(state, instruction, result.Error);
        }

        var value = result.Value!.WidenTo(array.ElementType);
        var updated = array with { Elements = array.Elements.SetItem(index, value) };
        var assigned = Store(state, variable with { Value = updated }) with
        {
            Change = new VariableChange(instruction.Name, array.Elements[index], value, IsDeclaration: false, index)
        };

        return MoveTo(program, assigned, instruction, state.InstructionPointer + 1);
    }
}
