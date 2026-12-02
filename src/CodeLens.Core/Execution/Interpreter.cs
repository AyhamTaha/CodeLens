using System.Globalization;
using CodeLens.Core.Compilation;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>
/// Executes a compiled program one step at a time. <see cref="Step"/> is a pure function: it reads
/// a state and returns a new one, without changing the old one or touching anything outside.
/// </summary>
/// <remarks>
/// A step first carries out any silent instructions (open or close a scope, jump) and then exactly
/// one visible instruction. Because silent work waits for the next step, a variable declared at
/// the end of a block can still be seen before the block closes.
/// </remarks>
public sealed class Interpreter(ExecutionLimits limits)
{
    private readonly ExpressionEvaluator _evaluator = new(limits);

    public ExecutionState Start(CompiledProgram program)
    {
        var line = NextVisibleLine(program, 0);
        return new ExecutionState
        {
            Status = line is null ? ExecutionStatus.Completed : ExecutionStatus.Ready,
            NextLine = line
        };
    }

    /// <summary>Returns the state after the next step, or the same state if the run is over.</summary>
    public ExecutionState Step(CompiledProgram program, ExecutionState state)
    {
        if (state.Status is ExecutionStatus.Completed or ExecutionStatus.Faulted)
        {
            return state;
        }

        var ready = RunSilentInstructions(program, state) with { Change = null, Written = null, Control = null };
        var instruction = program.Instructions[ready.InstructionPointer];

        if (ready.StepCount >= limits.MaxSteps)
        {
            var error = new Diagnostic(DiagnosticCodes.StepLimitReached,
                string.Create(CultureInfo.InvariantCulture, $"The program was stopped after {limits.MaxSteps:N0} steps."),
                instruction.Span, "It may be repeating forever. Check that every loop can end.");
            return Fault(ready, instruction, error) with { StepCount = ready.StepCount };
        }

        return instruction switch
        {
            DeclareInstruction declare => Declare(program, ready, declare),
            AssignInstruction assign => Assign(program, ready, assign),
            OutputInstruction output => Write(program, ready, output),
            BranchInstruction branch => Branch(program, ready, branch),
            LoopControlInstruction control => LeaveBlocks(program, ready, control),
            _ => throw new InvalidOperationException($"Unknown instruction {instruction.GetType().Name}.")
        };
    }

    /// <summary>
    /// Ends when it reaches a visible instruction. It cannot cycle, because every loop in a
    /// compiled program contains a Branch.
    /// </summary>
    private static ExecutionState RunSilentInstructions(CompiledProgram program, ExecutionState state)
    {
        var pointer = state.InstructionPointer;
        var scopes = state.Scopes;

        while (program.Instructions[pointer] is SilentInstruction silent)
        {
            switch (silent)
            {
                case EnterScopeInstruction enter:
                    scopes = scopes.Add(Scope.Open(enter.Kind));
                    pointer++;
                    break;
                case ExitScopeInstruction:
                    scopes = scopes.RemoveAt(scopes.Count - 1);
                    pointer++;
                    break;
                case JumpInstruction jump:
                    pointer = jump.Target;
                    break;
                default:
                    throw new InvalidOperationException($"Unknown instruction {silent.GetType().Name}.");
            }
        }

        return state with { InstructionPointer = pointer, Scopes = scopes };
    }

    /// <summary>The line of the first visible instruction reached from a position, or null at the end.</summary>
    private static int? NextVisibleLine(CompiledProgram program, int pointer)
    {
        while (pointer < program.Instructions.Length)
        {
            switch (program.Instructions[pointer])
            {
                case JumpInstruction jump:
                    pointer = jump.Target;
                    break;
                case SilentInstruction:
                    pointer++;
                    break;
                case var visible:
                    return visible.Span.Line;
            }
        }

        return null;
    }

    private static ExecutionState MoveTo(CompiledProgram program, ExecutionState state, Instruction executed, int pointer)
    {
        var nextLine = NextVisibleLine(program, pointer);

        return state with
        {
            Status = nextLine is null ? ExecutionStatus.Completed : ExecutionStatus.Paused,
            InstructionPointer = pointer,
            NextLine = nextLine,
            StepCount = state.StepCount + 1,
            ExecutedSpan = executed.Span
        };
    }

    /// <summary>Stops the run. Memory and output stay as they were before the failing instruction.</summary>
    private static ExecutionState Fault(ExecutionState state, Instruction instruction, Diagnostic error) =>
        state with
        {
            Status = ExecutionStatus.Faulted,
            NextLine = instruction.Span.Line,
            StepCount = state.StepCount + 1,
            ExecutedSpan = instruction.Span,
            Error = error
        };

    private EvaluationResult Evaluate(ExecutionState state, Expression expression) =>
        _evaluator.Evaluate(expression, name => state.Find(name)?.Value);

    private ExecutionState Declare(CompiledProgram program, ExecutionState state, DeclareInstruction instruction)
    {
        Value? value = null;
        if (instruction.Initializer is not null)
        {
            var result = Evaluate(state, instruction.Initializer);
            if (result.Error is not null)
            {
                return Fault(state, instruction, result.Error);
            }

            value = result.Value!.WidenTo(instruction.Type.Scalar);
        }

        var innermost = state.Scopes.Count - 1;
        var scope = state.Scopes[innermost].Declare(new Variable(instruction.Name, instruction.Type, value));
        var declared = state with
        {
            Scopes = state.Scopes.SetItem(innermost, scope),
            Change = new VariableChange(instruction.Name, null, value, IsDeclaration: true)
        };

        return MoveTo(program, declared, instruction, state.InstructionPointer + 1);
    }

    private ExecutionState Assign(CompiledProgram program, ExecutionState state, AssignInstruction instruction)
    {
        var result = Evaluate(state, instruction.Value);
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
            var assigned = state with
            {
                Scopes = state.Scopes.SetItem(i, state.Scopes[i].Update(variable with { Value = value })),
                Change = new VariableChange(instruction.Name, variable.Value, value, IsDeclaration: false)
            };

            return MoveTo(program, assigned, instruction, state.InstructionPointer + 1);
        }

        throw new InvalidOperationException($"'{instruction.Name}' was assigned but never declared.");
    }

    private ExecutionState Write(CompiledProgram program, ExecutionState state, OutputInstruction instruction)
    {
        var result = Evaluate(state, instruction.Value);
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

        var written = state with
        {
            Output = state.Output.Add(text),
            OutputLength = state.OutputLength + text.Length,
            Written = text
        };

        return MoveTo(program, written, instruction, state.InstructionPointer + 1);
    }

    private ExecutionState Branch(CompiledProgram program, ExecutionState state, BranchInstruction instruction)
    {
        bool? value = null;
        if (instruction.Condition is not null)
        {
            var result = Evaluate(state, instruction.Condition);
            if (result.Error is not null)
            {
                return Fault(state, instruction, result.Error);
            }

            value = ((BoolValue)result.Value!).Truth;
        }

        var decided = state with { Control = new ControlOutcome(instruction.Kind, value) };
        var target = value == false ? instruction.FalseTarget : state.InstructionPointer + 1;
        return MoveTo(program, decided, instruction, target);
    }

    private static ExecutionState LeaveBlocks(CompiledProgram program, ExecutionState state,
        LoopControlInstruction instruction)
    {
        var left = state with
        {
            Scopes = state.Scopes.RemoveRange(state.Scopes.Count - instruction.ScopesToExit, instruction.ScopesToExit),
            Control = new ControlOutcome(instruction.Kind, null)
        };

        return MoveTo(program, left, instruction, instruction.Target);
    }
}
