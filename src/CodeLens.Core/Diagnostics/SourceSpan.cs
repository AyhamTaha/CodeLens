namespace CodeLens.Core.Diagnostics;

/// <summary>A location in student source code. Lines and columns start at 1.</summary>
public readonly record struct SourceSpan
{
    public SourceSpan(int line, int column, int length)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(line, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(column, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        Line = line;
        Column = column;
        Length = length;
    }

    public int Line { get; }

    public int Column { get; }

    public int Length { get; }
}
