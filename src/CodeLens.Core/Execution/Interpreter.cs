using System.Globalization;
using CodeLens.Core.Compilation;
using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Execution;

/// <summary>
/// Executes one instruction at a time. <see cref="Step"/> is a pure function: it reads a state
/// and returns a new one, without changing the old one or touching anything outside.
/// </summary>
public sealed class Interpreter(ExecutionLimits limits)
{
    private readonly ExpressionEvaluator _evaluator = new(limits);

    public ExecutionState Start(CompiledProgram program) => program.Instructions.IsEmpty
        ? new ExecutionState { Status = ExecutionStatus.Completed }
        : new ExecutionState { Status = ExecutionStatus.Ready, NextLine = program.Instructions[0].Span.Line };

    /// <summary>Returns the state after the next instruction, or the same state if the run is over.</summary>
    public ExecutionState Step(CompiledProgram program, ExecutionState state)
    {
        if (state.Status is ExecutionStatus.Completed or ExecutionStatus.Faulted)
        {
            return state;
        }

        var instruction = program.Instructions[state.InstructionPointer];

        if (state.StepCount >= limits.MaxSteps)
        {
            return Fault(state, instruction, new Diagnostic(DiagnosticCodes.StepLimitReached,
                string.Create(CultureInfo.InvariantCulture, $"The program was stopped after {limits.MaxSteps:N0} steps."),
                instruction.Span,
                "It may be repeating forever. Check that every loop can end."), state.StepCount);
        }

        var next = instruction switch
        {
            DeclareInstruction declare => Declare(state, declare),
            AssignInstruction assign => Assign(state, assign),
            OutputInstruction output => Write(state, output),
            _ => throw new InvalidOperationException($"Unknown instruction {instruction.GetType().Name}.")
        };

        return next.Status == ExecutionStatus.Faulted ? next : MoveOn(program, next, instruction);
    }

    private static ExecutionState MoveOn(CompiledProgram program, ExecutionState state, Instruction executed)
    {
        var pointer = state.InstructionPointer + 1;
        var finished = pointer >= program.Instructions.Length;

        return state with
        {
            Status = finished ? ExecutionStatus.Completed : ExecutionStatus.Paused,
            InstructionPointer = pointer,
            NextLine = finished ? null : program.Instructions[pointer].Span.Line,
            StepCount = state.StepCount + 1,
            ExecutedSpan = executed.Span
        };
    }

    /// <summary>Stops the run. Memory and output stay as they were before the failing instruction.</summary>
    private static ExecutionState Fault(ExecutionState state, Instruction instruction, Diagnostic error, int steps) =>
        state with
        {
            Status = ExecutionStatus.Faulted,
            NextLine = instruction.Span.Line,
            StepCount = steps,
            ExecutedSpan = instruction.Span,
            Change = null,
            Written = null,
            Error = error
        };

    private static ExecutionState Fault(ExecutionState state, Instruction instruction, Diagnostic error) =>
        Fault(state, instruction, error, state.StepCount + 1);

    private ExecutionState Declare(ExecutionState state, DeclareInstruction instruction)
    {
        Value? value = null;
        if (instruction.Initializer is not null)
        {
            var result = _evaluator.Evaluate(instruction.Initializer, name => state.Find(name)?.Value);
            if (result.Error is not null)
            {
                return Fault(state, instruction, result.Error);
            }

            value = result.Value!.WidenTo(instruction.Type.Scalar);
        }

        var innermost = state.Scopes.Count - 1;
        var scope = state.Scopes[innermost].Declare(new Variable(instruction.Name, instruction.Type, value));

        return state with
        {
            Scopes = state.Scopes.SetItem(innermost, scope),
            Change = new VariableChange(instruction.Name, null, value, IsDeclaration: true),
            Written = null
        };
    }

    private ExecutionState Assign(ExecutionState state, AssignInstruction instruction)
    {
        var result = _evaluator.Evaluate(instruction.Value, name => state.Find(name)?.Value);
        if (result.Error is not null)
        {
            return Fault(state, instruction, result.Error);
        }

        // The type checker guarantees that exactly one visible scope declares the name.
        for (var i = state.Scopes.Count - 1; i >= 0; i--)
        {
            if (state.Scopes[i].Find(instruction.Name) is not { } variable)
            {
                continue;
            }

            var value = result.Value!.WidenTo(variable.Type.Scalar);
            return state with
            {
                Scopes = state.Scopes.SetItem(i, state.Scopes[i].Update(variable with { Value = value })),
                Change = new VariableChange(instruction.Name, variable.Value, value, IsDeclaration: false),
                Written = null
            };
        }

        throw new InvalidOperationException($"'{instruction.Name}' was assigned but never declared.");
    }

    private ExecutionState Write(ExecutionState state, OutputInstruction instruction)
    {
        var result = _evaluator.Evaluate(instruction.Value, name => state.Find(name)?.Value);
        if (result.Error is not null)
        {
            return Fault(state, instruction, result.Error);
        }

        var text = result.Value!.ToText() + (instruction.AppendsNewLine ? "\n" : string.Empty);
        if (state.OutputLength + text.Length > limits.MaxOutputLength)
        {
            return Fault(state, instruction, new Diagnostic(DiagnosticCodes.TooMuchOutput,
                string.Create(CultureInfo.InvariantCulture,
                    $"The program printed more than {limits.MaxOutputLength:N0} characters."),
                instruction.Span));
        }

        return state with
        {
            Output = state.Output.Add(text),
            OutputLength = state.OutputLength + text.Length,
            Change = null,
            Written = text
        };
    }
}
