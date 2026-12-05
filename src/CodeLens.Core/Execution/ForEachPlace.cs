namespace CodeLens.Core.Execution;

/// <summary>
/// Where a for-each loop is. It keeps the array itself, not the variable it was read from, so
/// pointing that variable elsewhere inside the loop changes nothing, as in Java.
/// </summary>
/// <param name="Next">The index of the element the next round takes.</param>
public sealed record ForEachPlace(ArrayReference Array, int Next);
