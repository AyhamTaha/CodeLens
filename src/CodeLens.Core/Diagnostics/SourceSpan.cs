namespace CodeLens.Core.Diagnostics;

/// <summary>A location in student source code. Lines and columns start at 1.</summary>
public readonly record struct SourceSpan
{
    public SourceSpan(int line, int column, int length, int offset = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(line, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(column, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);

        Line = line;
        Column = column;
        Length = length;
        Offset = offset;
    }

    public int Line { get; }

    public int Column { get; }

    /// <summary>Number of characters covered. May continue onto later lines.</summary>
    public int Length { get; }

    /// <summary>Position of the first character, counted from the start of the source.</summary>
    public int Offset { get; }

    /// <summary>The span from the start of this one to the end of <paramref name="last"/>.</summary>
    public SourceSpan Through(SourceSpan last) =>
        new(Line, Column, Math.Max(Length, last.Offset + last.Length - Offset), Offset);
}
