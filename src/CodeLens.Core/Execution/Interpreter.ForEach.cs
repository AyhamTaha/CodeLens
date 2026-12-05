using CodeLens.Core.Compilation;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>The for-each loop.</summary>
public sealed partial class Interpreter
{
    /// <summary>
    /// One round: takes the next element into a new body scope, or closes the loop. O(1) apart
    /// from working out the array in the first round.
    /// </summary>
    private ExecutionState ForEach(CompiledProgram program, ExecutionState state, ForEachInstruction instruction,
        StepLog log)
    {
        var loop = state.Scopes[^1];
        var place = loop.Place;
        if (place is null)
        {
            var result = Evaluate(program, state, instruction.Source, log, CalculationRole.Source);
            if (result.Value is null)
            {
                return Interrupt(program, state, instruction, result, log);
            }

            place = new ForEachPlace((ArrayReference)result.Value, 0);
        }

        var name = (instruction.Source as NameExpression)?.Name;
        var array = state.ArrayOf(place.Array);
        var round = new ForEachRound(name, place.Array.Object, place.Next, array.Elements.Count);
        var hasElement = place.Next < array.Elements.Count;
        var decided = state with { Control = new ControlOutcome(ControlKind.ForEach, hasElement) { Round = round } };

        if (!hasElement)
        {
            var ended = decided with { Scopes = state.Scopes.RemoveAt(state.Scopes.Count - 1) };
            return MoveTo(program, ended, instruction, instruction.ExitTarget);
        }

        log.Reads.Add(new ElementRead(name ?? string.Empty, place.Next, place.Array.Object));
        var scopes = state.Scopes
            .SetItem(state.Scopes.Count - 1, loop.MoveTo(place with { Next = place.Next + 1 }))
            .Add(Scope.Open(ScopeKind.ForBody));
        var value = array.Elements[place.Next].ConvertTo(instruction.Type.Scalar);
        var taken = AddVariable(decided with { Scopes = scopes },
            new Variable(instruction.Name, instruction.Type, value));
        return MoveTo(program, taken, instruction, state.InstructionPointer + 1);
    }
}
