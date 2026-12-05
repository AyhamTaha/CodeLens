using System.Globalization;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;
using CodeLens.Web.Models;

namespace CodeLens.Web.Services;

/// <summary>Turns engine data into what the panels draw. A pure function.</summary>
public static class WorkspaceViewBuilder
{
    /// <param name="state">The state being shown, or null when no run has been prepared.</param>
    /// <param name="calculations">How the last step worked out its expressions, if known.</param>
    public static WorkspaceView Build(ExecutionState? state, IReadOnlyList<Diagnostic> compileErrors, bool isRunning,
        IReadOnlyList<Calculation>? calculations = null)
    {
        if (state is null)
        {
            return compileErrors.Count == 0
                ? new WorkspaceView { Status = RunStatus.NotStarted }
                : new WorkspaceView
                {
                    Status = RunStatus.HasErrors,
                    ErrorLine = compileErrors[0].Span.Line,
                    Diagnostics = compileErrors,
                    Explanation = "The program was not run. Fix the problems listed above, then press Next step."
                };
        }

        return new WorkspaceView
        {
            Status = StatusOf(state.Status, isRunning),
            StepNumber = state.StepCount,
            CurrentLine = state.Error is null ? state.NextLine : null,
            ErrorLine = state.Error?.Span.Line,
            Diagnostics = state.Error is null ? [] : [state.Error],
            Explanation = StepExplainer.Explain(state),
            Calculations = CalculationDescriber.Describe(calculations ?? [], state),
            Scopes = ScopesOf(state.Scopes, inCall: !state.Callers.IsEmpty, state.Change),
            RunningMethod = state.Callers.IsEmpty ? null : state.Method!.Name,
            Waiting = WaitingOf(state),
            Arrays = HeapViewBuilder.ArraysOf(state),
            HiddenArrays = HeapViewBuilder.HiddenArraysOf(state),
            Texts = HeapViewBuilder.TextsOf(state),
            Input = RequestOf(state),
            InputHistory = state.Inputs
                .Select(input => new InputEntryView(input.Line,
                    TargetOfInput(input.Variable, input.Index, input.Row),
                    ValueFormatter.Quote(input.Text), input.FromEarlierLine)
                {
                    Kept = input.Kept is { } kept && input.Text.Length > 1 ? ValueFormatter.Format(kept) : null
                })
                .ToList(),
            LeftOnLine = state.InputBuffer is { } left ? ValueFormatter.Quote(left) : null,
            Output = state.OutputText
        };
    }

    private static RunStatus StatusOf(ExecutionStatus status, bool isRunning) => status switch
    {
        ExecutionStatus.Completed => RunStatus.Completed,
        ExecutionStatus.Faulted => RunStatus.RuntimeError,
        ExecutionStatus.WaitingForInput => RunStatus.WaitingForInput,
        _ when isRunning => RunStatus.Running,
        ExecutionStatus.Ready => RunStatus.Ready,
        _ => RunStatus.Paused
    };

    private static InputRequest? RequestOf(ExecutionState state) => state.Pending is { } pending
        ? new InputRequest(
            TargetOfInput(pending.Variable, pending.Index, pending.Row?.Number),
            new TypeSymbol(TypeRead(pending.Method)).ToString(),
            ReadingOf(pending.Method),
            pending.Rejection?.Message,
            pending.Rejection?.Suggestion)
        : null;

    private static ScalarType TypeRead(ScannerMethod method) => method switch
    {
        ScannerMethod.NextInt => ScalarType.Int,
        ScannerMethod.NextDouble => ScalarType.Double,
        ScannerMethod.NextBoolean => ScalarType.Bool,
        ScannerMethod.NextChar => ScalarType.Char,
        _ => ScalarType.String
    };

    private static string ReadingOf(ScannerMethod method) => method switch
    {
        ScannerMethod.NextInt => "nextInt() takes the next word of the line as a whole number.",
        ScannerMethod.NextDouble => "nextDouble() takes the next word of the line as a number.",
        ScannerMethod.NextBoolean => "nextBoolean() takes the next word of the line: true or false.",
        ScannerMethod.Next => "next() takes the next word of the line, up to a space.",
        ScannerMethod.NextChar => "next().charAt(0) takes the next word of the line and keeps its first character.",
        _ => "nextLine() takes the whole rest of the line, spaces included."
    };

    private static string? TargetOfInput(string? variable, int? index, int? row) =>
        variable is null ? null : TargetOf(variable, index, row);

    /// <summary>How a variable or element is written in code.</summary>
    /// <param name="row">For a[row][index].</param>
    public static string TargetOf(string variable, int? index, int? row = null) => (index, row) switch
    {
        (null, _) => variable,
        (_, null) => string.Create(CultureInfo.InvariantCulture, $"{variable}[{index}]"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{variable}[{row}][{index}]")
    };

    private static List<ScopeView> ScopesOf(IEnumerable<Scope> scopes, bool inCall, VariableChange? change) =>
        scopes
            .Where(scope => scope.Variables.Count > 0)
            .Select(scope => new ScopeView(
                NameOf(scope.Kind, inCall),
                scope.Variables.Select(variable => View(variable, change)).ToList()))
            .ToList();

    /// <summary>The methods waiting for a call, the nearest caller first.</summary>
    private static List<FrameView> WaitingOf(ExecutionState state) => state.Callers
        .Reverse()
        .Select(frame => new FrameView(frame.Method?.Name ?? "main", frame.Call.Span.Line,
            ScopesOf(frame.Scopes, inCall: true, change: null)))
        .ToList();

    /// <param name="inCall">
    /// Whether the call stack is drawn. Each frame is then headed by its method's name, and the
    /// method's own table is called "variables".
    /// </param>
    private static string NameOf(ScopeKind kind, bool inCall) => kind switch
    {
        ScopeKind.Program => inCall ? "variables" : "main",
        ScopeKind.Method => "variables",
        ScopeKind.IfBlock => "if block",
        ScopeKind.ElseBlock => "else block",
        ScopeKind.WhileBody => "while body",
        ScopeKind.DoBody => "do body",
        ScopeKind.SwitchBlock => "switch",
        ScopeKind.ForLoop => "for loop",
        ScopeKind.ForBody => "for body",
        _ => throw new InvalidOperationException($"{kind} has no name.")
    };

    private static string PlaceOf(int index, int? row) => row is null
        ? index.ToString(CultureInfo.InvariantCulture)
        : string.Create(CultureInfo.InvariantCulture, $"[{row}][{index}]");

    private static VariableView View(Variable variable, VariableChange? change) => new(
        variable.Name,
        variable.Type.ToString(),
        variable.Value is null ? null : ValueFormatter.Format(variable.Value),
        change?.Name == variable.Name ? Note(change) : null);

    private static string Note(VariableChange change) => change switch
    {
        { IsDeclaration: true } => "new",
        { Index: { } index } => $"element {PlaceOf(index, change.Row)} " +
            (change.OldValue!.Equals(change.NewValue) ? "assigned, same value" : "changed"),
        { OldValue: null } => "first value",
        _ when change.OldValue.Equals(change.NewValue) => "assigned, same value",
        _ => $"changed, was {ValueFormatter.Format(change.OldValue)}"
    };
}
