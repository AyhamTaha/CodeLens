using System.Collections.Immutable;
using System.Globalization;
using CodeLens.Core.Compilation;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>
/// Calls and returns. A statement that needs a method is not finished in one step: the step enters
/// the method, and the statement is run again after the return, with the returned value known.
/// The frames are data in the state, so deep recursion never deepens the C# call stack.
/// </summary>
public sealed partial class Interpreter
{
    private static ImmutableArray<Instruction> CodeOf(CompiledProgram program, CompiledMethod? method) =>
        method?.Instructions ?? program.Instructions;

    private static Dictionary<Expression, Value>? KnownValues(ExecutionState state)
    {
        if (state.Known.IsEmpty)
        {
            return null;
        }

        // By identity: two calls written the same way are still two calls.
        var known = new Dictionary<Expression, Value>(ReferenceEqualityComparer.Instance);
        foreach (var part in state.Known)
        {
            known[part.Node] = part.Value;
        }

        return known;
    }

    /// <summary>What happens when an expression gives no value: the run fails, or a method starts.</summary>
    private ExecutionState Interrupt(CompiledProgram program, ExecutionState state, Instruction instruction,
        EvaluationResult result, StepLog log) =>
        result.Call is { } request
            ? Enter(program, state, instruction, request, log)
            : Fault(state, instruction, result.Error!);

    private ExecutionState Enter(CompiledProgram program, ExecutionState state, Instruction instruction,
        CallRequest request, StepLog log)
    {
        if (state.Callers.Count >= limits.MaxCallDepth)
        {
            return Fault(state, instruction, new Diagnostic(DiagnosticCodes.StackOverflow,
                string.Create(CultureInfo.InvariantCulture,
                    $"StackOverflowError: more than {limits.MaxCallDepth} calls are waiting for each other."),
                request.Call.Span, "Check that the method can stop calling itself."));
        }

        var method = program.Methods[request.Call.Name];
        var scope = Scope.Open(ScopeKind.Method);
        var arguments = ImmutableArray.CreateBuilder<Value>(request.Arguments.Length);
        for (var i = 0; i < method.Parameters.Length; i++)
        {
            var parameter = method.Parameters[i];
            var value = request.Arguments[i].ConvertTo(parameter.Type.Scalar);
            arguments.Add(value);
            scope = scope.Declare(new Variable(parameter.Name, parameter.Type, value));
        }

        // Values taken in earlier steps of the same instruction are still needed. The step takes
        // them again, so only the ones not yet known are added.
        var known = state.Known;
        foreach (var part in log.Taken)
        {
            if (log.Known?.ContainsKey(part.Node) != true)
            {
                known = known.Add(part);
            }
        }

        var frame = new CallFrame(state.Method, state.Scopes, state.InstructionPointer, known, request.Call);
        var entered = state with
        {
            Method = method,
            Callers = state.Callers.Add(frame),
            Scopes = [scope],
            Called = request with { Arguments = arguments.MoveToImmutable() }
        };

        return MoveTo(program, entered, instruction, 0);
    }

    /// <summary>A call that is a whole statement. It is only run once: the return moves past it.</summary>
    private ExecutionState CallOnItsOwn(CompiledProgram program, ExecutionState state, CallInstruction instruction,
        StepLog log)
    {
        var result = Evaluate(program, state, instruction.Call, log, CalculationRole.Value);

        // The call itself has no value known yet, so evaluating it always asks for the method.
        return Interrupt(program, state, instruction, result, log);
    }

    private ExecutionState Return(CompiledProgram program, ExecutionState state, ReturnInstruction instruction,
        StepLog log)
    {
        Value? value = null;
        if (instruction.Value is not null)
        {
            var result = Evaluate(program, state, instruction.Value, log, CalculationRole.Returned);
            if (result.Value is null)
            {
                return Interrupt(program, state, instruction, result, log);
            }

            value = result.Value;
        }

        // return; in main ends the program.
        if (state.Callers.IsEmpty)
        {
            var ended = state with { Returned = new ReturnOutcome("main", null, null, IsImplicit: false) };
            return MoveTo(program, ended, instruction, program.Instructions.Length);
        }

        var left = state.Method!;
        if (value is not null)
        {
            value = value.ConvertTo(left.ReturnType!.Value.Scalar);
        }

        var frame = state.Callers[^1];
        var returned = state with
        {
            Method = frame.Method,
            Callers = state.Callers.RemoveAt(state.Callers.Count - 1),
            Scopes = frame.Scopes,
            Returned = new ReturnOutcome(left.Name, value, frame.Call, instruction.IsImplicit)
        };

        var caller = CodeOf(program, frame.Method)[frame.InstructionPointer];

        // A call on a line of its own has nothing more to do.
        if (caller is CallInstruction statement && ReferenceEquals(statement.Call, frame.Call))
        {
            return MoveTo(program, returned, instruction, frame.InstructionPointer + 1);
        }

        var resumed = MoveTo(program, returned, instruction, frame.InstructionPointer);
        return resumed with { Known = value is null ? frame.Known : frame.Known.Add(new Evaluated(frame.Call, value)) };
    }
}
