namespace CodeLens.Core.Execution;

/// <summary>
/// Resource limits that keep student programs bounded.
/// The default values are the ones listed in docs/LANGUAGE_SPECIFICATION.md, section 9.
/// </summary>
public sealed record ExecutionLimits
{
    public static ExecutionLimits Default { get; } = new();

    public int MaxSourceLength { get; init; } = 10_000;

    public int MaxNestingDepth { get; init; } = 64;

    public int MaxSteps { get; init; } = 5_000;

    public int MaxArrayLength { get; init; } = 100;

    /// <summary>The single values one new two-dimensional array may hold.</summary>
    public int MaxArrayElements { get; init; } = 1_000;

    /// <summary>
    /// The elements of all arrays one run may create, because none is removed. One-dimensional
    /// arrays cannot reach it within the step limit.
    /// </summary>
    public int MaxHeapElements { get; init; } = 500_000;

    /// <summary>How many calls may be waiting for each other at once.</summary>
    public int MaxCallDepth { get; init; } = 100;

    public int MaxStringLength { get; init; } = 1_000;

    public int MaxOutputLength { get; init; } = 10_000;

    /// <summary>All the text one run may store, because the history keeps every state.</summary>
    public int MaxStoredTextLength { get; init; } = 1_000_000;
}
