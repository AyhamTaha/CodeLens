using System.Collections.Immutable;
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
public sealed partial class Interpreter(ExecutionLimits limits)
{
    private readonly ExpressionEvaluator _evaluator = new(limits);

    public ExecutionState Start(CompiledProgram program)
    {
        var line = NextVisibleLine(program.Instructions, 0);
        return new ExecutionState
        {
            Status = line is null ? ExecutionStatus.Completed : ExecutionStatus.Ready,
            NextLine = line
        };
    }

    /// <summary>Returns the state after the next step, or the same state if the run is over.</summary>
    /// <param name="calculations">
    /// If given, receives how each expression of the step was worked out. The history does not keep
    /// this: because a step is pure, it can be repeated to find out.
    /// </param>
    public ExecutionState Step(CompiledProgram program, ExecutionState state,
        ICollection<Calculation>? calculations = null)
    {
        if (state.Status is ExecutionStatus.Completed or ExecutionStatus.Faulted
            or ExecutionStatus.WaitingForInput)
        {
            return state;
        }

        var code = CodeOf(program, state.Method);
        var ready = RunSilentInstructions(code, state) with
        {
            Change = null,
            Reads = [],
            Written = null,
            Control = null,
            Received = null,
            CreatedScanner = null,
            ClosedScanner = null,
            Called = null,
            Returned = null
        };
        var instruction = code[ready.InstructionPointer];

        if (ready.StepCount >= limits.MaxSteps)
        {
            var error = new Diagnostic(DiagnosticCodes.StepLimitReached,
                string.Create(CultureInfo.InvariantCulture, $"The program was stopped after {limits.MaxSteps:N0} steps."),
                instruction.Span, "It may be repeating forever. Check that every loop can end.");
            return Fault(ready, instruction, error) with { StepCount = ready.StepCount };
        }

        var log = new StepLog([], calculations, KnownValues(ready));
        var next = instruction switch
        {
            CallInstruction call => CallOnItsOwn(program, ready, call, log),
            ReturnInstruction result => Return(program, ready, result, log),
            DeclareInstruction declare => Declare(program, ready, declare, log),
            NewArrayInstruction array => CreateArray(program, ready, array, log),
            AssignInstruction assign => Assign(program, ready, assign, log),
            AssignElementInstruction element => AssignElement(program, ready, element, log),
            ReadInputInstruction read => RequestInput(program, ready, read, log),
            CreateScannerInstruction scanner => MoveTo(program, ready with { CreatedScanner = scanner.Name }, scanner,
                ready.InstructionPointer + 1),
            CloseScannerInstruction close => CloseScanner(program, ready, close),
            OutputInstruction output => Write(program, ready, output, log),
            BranchInstruction branch => Branch(program, ready, branch, log),
            ForEachInstruction each => ForEach(program, ready, each, log),
            SwitchInstruction choice => Switch(program, ready, choice, log),
            FallThroughInstruction fall => MoveTo(program,
                ready with { Control = new ControlOutcome(ControlKind.FallThrough, null) { Label = fall.Label } },
                fall, ready.InstructionPointer + 1),
            LoopControlInstruction control => LeaveBlocks(program, ready, control),
            _ => throw new InvalidOperationException($"Unknown instruction {instruction.GetType().Name}.")
        };

        if (next.Error is not null)
        {
            return next;
        }

        next = next with { Reads = [.. log.Reads.Distinct()] };

        // A reading step counts its own stored text, because it can also be finished by ProvideInput.
        return instruction is ReadInputInstruction ? next : CountStoredText(ready, next, instruction);
    }

    /// <summary>
    /// Ends when it reaches a visible instruction. It cannot cycle, because every loop in a
    /// compiled program contains a Branch or a ForEach.
    /// </summary>
    private static ExecutionState RunSilentInstructions(ImmutableArray<Instruction> code, ExecutionState state)
    {
        var pointer = state.InstructionPointer;
        var scopes = state.Scopes;

        while (code[pointer] is SilentInstruction silent)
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
    private static int? NextVisibleLine(ImmutableArray<Instruction> code, int pointer)
    {
        while (pointer < code.Length)
        {
            switch (code[pointer])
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
        var nextLine = NextVisibleLine(CodeOf(program, state.Method), pointer);

        return state with
        {
            Status = nextLine is null ? ExecutionStatus.Completed : ExecutionStatus.Paused,
            InstructionPointer = pointer,
            NextLine = nextLine,
            StepCount = state.StepCount + 1,
            ExecutedSpan = executed.Span,
            Known = []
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

    private EvaluationResult Evaluate(CompiledProgram program, ExecutionState state, Expression expression,
        StepLog log, CalculationRole role, int position = 0, int? listRow = null)
    {
        // The parts are needed to explain the step, and to carry on after a call.
        var parts = log.Calculations is null && program.Methods.Count == 0 ? null : new List<Evaluated>();
        var result = _evaluator.Evaluate(expression, name => state.Find(name)?.Value, log.Reads,
            program.ConditionalTypes, parts, state.Heap, log.Known, program.StringConstants);

        if (parts is not null)
        {
            log.Taken.AddRange(parts.Where(part =>
                part.Node is CallExpression or IndexExpression or RowElementExpression));
        }

        // A literal on its own leaves nothing to explain.
        if (log.Calculations is not null && (parts!.Count > 0 || result.Error is not null))
        {
            log.Calculations.Add(new Calculation(role, expression, [.. parts], result.Value)
            {
                Position = position,
                ListRow = listRow,
                Waiting = result.Call?.Call
            });
        }

        return result;
    }

    /// <summary>What one step notes while it evaluates expressions.</summary>
    /// <param name="Known">The values the instruction had already taken before this step.</param>
    private sealed record StepLog(
        List<ElementRead> Reads, ICollection<Calculation>? Calculations,
        IReadOnlyDictionary<Expression, Value>? Known)
    {
        /// <summary>The calls and elements this step used, kept if a call interrupts it.</summary>
        public List<Evaluated> Taken { get; } = [];
    }

    private ExecutionState Declare(CompiledProgram program, ExecutionState state, DeclareInstruction instruction,
        StepLog log)
    {
        Value? value = null;
        if (instruction.Initializer is not null)
        {
            var result = Evaluate(program, state, instruction.Initializer, log, CalculationRole.Value);
            if (result.Value is null)
            {
                return Interrupt(program, state, instruction, result, log);
            }

            value = result.Value.ConvertTo(instruction.Type.Scalar);
        }

        var declared = AddVariable(state, new Variable(instruction.Name, instruction.Type, value));
        return MoveTo(program, declared, instruction, state.InstructionPointer + 1);
    }

    /// <summary>Declares a variable in the innermost scope.</summary>
    private static ExecutionState AddVariable(ExecutionState state, Variable variable)
    {
        var innermost = state.Scopes.Count - 1;
        return state with
        {
            Scopes = state.Scopes.SetItem(innermost, state.Scopes[innermost].Declare(variable)),
            Change = new VariableChange(variable.Name, null, variable.Value, IsDeclaration: true)
        };
    }

    /// <summary>Replaces a variable in whichever open scope declares it.</summary>
    private static ExecutionState Store(ExecutionState state, Variable variable)
    {
        // The type checker guarantees that exactly one visible scope declares the name.
        for (var i = state.Scopes.Count - 1; i >= 0; i--)
        {
            if (state.Scopes[i].Find(variable.Name) is not null)
            {
                return state with { Scopes = state.Scopes.SetItem(i, state.Scopes[i].Update(variable)) };
            }
        }

        throw new InvalidOperationException($"'{variable.Name}' was assigned but never declared.");
    }

    /// <summary>Gives a declared variable a new value and records the change.</summary>
    private static ExecutionState StoreVariable(ExecutionState state, string name, Value value)
    {
        var variable = state.Find(name)!;
        var widened = value.ConvertTo(variable.Type.Scalar);

        return Store(state, variable with { Value = widened }) with
        {
            Change = new VariableChange(name, variable.Value, widened, IsDeclaration: false)
        };
    }

    private ExecutionState Assign(CompiledProgram program, ExecutionState state, AssignInstruction instruction,
        StepLog log)
    {
        var result = Evaluate(program, state, instruction.Value, log, CalculationRole.Value);
        if (result.Value is null)
        {
            return Interrupt(program, state, instruction, result, log);
        }

        var assigned = StoreVariable(state, instruction.Name, result.Value);
        return MoveTo(program, assigned, instruction, state.InstructionPointer + 1);
    }

    private ExecutionState Write(CompiledProgram program, ExecutionState state, OutputInstruction instruction,
        StepLog log)
    {
        var shown = string.Empty;
        if (instruction.Value is not null)
        {
            var result = Evaluate(program, state, instruction.Value, log, CalculationRole.Printed);
            if (result.Value is null)
            {
                return Interrupt(program, state, instruction, result, log);
            }

            shown = result.Value.ToText();
        }

        var text = shown + (instruction.AppendsNewLine ? "\n" : string.Empty);
        if (state.OutputLength + text.Length > limits.MaxOutputLength)
        {
            return Fault(state, instruction, new Diagnostic(DiagnosticCodes.TooMuchOutput,
                string.Create(CultureInfo.InvariantCulture,
                    $"The program printed more than {limits.MaxOutputLength:N0} characters."),
                instruction.Span, "Check whether a loop prints more often than you meant."));
        }

        var written = state with
        {
            Output = state.Output.Add(text),
            OutputLength = state.OutputLength + text.Length,
            Written = text
        };

        return MoveTo(program, written, instruction, state.InstructionPointer + 1);
    }

    private ExecutionState Branch(CompiledProgram program, ExecutionState state, BranchInstruction instruction,
        StepLog log)
    {
        bool? value = null;
        if (instruction.Condition is not null)
        {
            var result = Evaluate(program, state, instruction.Condition, log, CalculationRole.Condition);
            if (result.Value is null)
            {
                return Interrupt(program, state, instruction, result, log);
            }

            value = ((BoolValue)result.Value).Truth;
        }

        var decided = state with { Control = new ControlOutcome(instruction.Kind, value) };
        var target = value == false ? instruction.FalseTarget : state.InstructionPointer + 1;
        return MoveTo(program, decided, instruction, target);
    }

    private ExecutionState Switch(CompiledProgram program, ExecutionState state, SwitchInstruction instruction,
        StepLog log)
    {
        var result = Evaluate(program, state, instruction.Selector, log, CalculationRole.Selector);
        if (result.Value is null)
        {
            return Interrupt(program, state, instruction, result, log);
        }

        var value = result.Value;
        if (value is NullValue)
        {
            return Fault(state, instruction, new Diagnostic(DiagnosticCodes.NullText,
                "NullPointerException: the String of this switch is null.", instruction.Span,
                "Give the element a value before you use it, for example \"\"."));
        }

        var chosen = instruction.Cases.FirstOrDefault(c => value.Equals(c.Value))
            ?? instruction.Cases.FirstOrDefault(c => c.Value is null);

        // Jumping past a declaration leaves the variable in the block, without a value.
        var scopes = state.Scopes;
        foreach (var variable in chosen?.Declared ?? [])
        {
            scopes = scopes.SetItem(scopes.Count - 1, scopes[^1].Declare(variable));
        }

        var decided = state with
        {
            Scopes = scopes,
            Control = new ControlOutcome(ControlKind.Switch, null) { Label = chosen?.Label, Selector = value }
        };
        return MoveTo(program, decided, instruction, chosen?.Target ?? instruction.NoMatchTarget);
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
