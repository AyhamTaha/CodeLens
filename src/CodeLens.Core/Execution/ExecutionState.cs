using System.Collections.Immutable;
using CodeLens.Core.Compilation;
using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Execution;

/// <summary>
/// Everything about a running program at one moment. It is immutable: a step produces a new
/// state, so keeping old ones is all that Previous Step needs.
/// </summary>
public sealed record ExecutionState
{
    public required ExecutionStatus Status { get; init; }

    /// <summary>Index of the next instruction. After a fault, the one that failed.</summary>
    public int InstructionPointer { get; init; }

    /// <summary>The line to highlight: next to run, or the failing one. Null when completed.</summary>
    public int? NextLine { get; init; }

    public int StepCount { get; init; }

    /// <summary>Open blocks of the running method, outermost first. There is always at least one.</summary>
    public ImmutableList<Scope> Scopes { get; init; } = [Scope.Empty];

    /// <summary>The running method, or null while main runs.</summary>
    public CompiledMethod? Method { get; init; }

    /// <summary>The methods waiting for a call to return, main first.</summary>
    public ImmutableList<CallFrame> Callers { get; init; } = [];

    /// <summary>
    /// What the next instruction has already worked out, if it was interrupted by a call: the
    /// values of its calls that have returned and of the elements it had read before them.
    /// </summary>
    public ImmutableList<Evaluated> Known { get; init; } = [];

    /// <summary>The call the last step made, or null.</summary>
    public CallRequest? Called { get; init; }

    /// <summary>The return the last step made, or null.</summary>
    public ReturnOutcome? Returned { get; init; }

    /// <summary>
    /// Every array created so far; the array numbered n is at position n - 1. None is removed, so a
    /// reference stays valid in every later state.
    /// </summary>
    public ImmutableList<ArrayValue> Heap { get; init; } = [];

    public ArrayValue ArrayOf(ArrayReference reference) => Heap[reference.Object - 1];

    /// <summary>The elements of all arrays in <see cref="Heap"/> together.</summary>
    public int HeapElements { get; init; }

    /// <summary>The pieces written so far, in order.</summary>
    public ImmutableList<string> Output { get; init; } = [];

    public int OutputLength { get; init; }

    /// <summary>The characters of text all steps so far have stored in memory.</summary>
    public int StoredTextLength { get; init; }

    /// <summary>The source of the last step, or null before the first.</summary>
    public SourceSpan? ExecutedSpan { get; init; }

    public VariableChange? Change { get; init; }

    /// <summary>The array elements the last step used, each listed once, in the order first read.</summary>
    public ImmutableList<ElementRead> Reads { get; init; } = [];

    /// <summary>The text the last step added to the output, or null if it was not an output step.</summary>
    public string? Written { get; init; }

    /// <summary>What the last step decided, or null if it was not a condition, break or continue.</summary>
    public ControlOutcome? Control { get; init; }

    /// <summary>The request being waited on, or null when the program is not waiting.</summary>
    public PendingInput? Pending { get; init; }

    /// <summary>Every input accepted so far, in order.</summary>
    public ImmutableList<InputRecord> Inputs { get; init; } = [];

    /// <summary>The input the last step stored, or null if it did not read.</summary>
    public InputRecord? Received { get; init; }

    /// <summary>
    /// What the Scanner has not yet taken from the last typed line, or null when that line is used up.
    /// An empty text means only its end of line is left, which nextLine() would read.
    /// </summary>
    public string? InputBuffer { get; init; }

    /// <summary>The name of the Scanner the last step created, or null.</summary>
    public string? CreatedScanner { get; init; }

    /// <summary>True after input.close(). Reading again stops the program, as in Java.</summary>
    public bool ScannerClosed { get; init; }

    /// <summary>The name of the Scanner the last step closed, or null.</summary>
    public string? ClosedScanner { get; init; }

    public Diagnostic? Error { get; init; }

    public string OutputText => string.Concat(Output);

    public Variable? Find(string name)
    {
        for (var i = Scopes.Count - 1; i >= 0; i--)
        {
            if (Scopes[i].Find(name) is { } variable)
            {
                return variable;
            }
        }

        return null;
    }
}
