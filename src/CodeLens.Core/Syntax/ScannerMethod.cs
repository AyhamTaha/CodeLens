namespace CodeLens.Core.Syntax;

/// <summary>The Scanner methods of the subset.</summary>
public enum ScannerMethod
{
    NextInt,
    NextDouble,
    NextBoolean,

    /// <summary>next(): one word.</summary>
    Next,

    /// <summary>nextLine(): the rest of the current line.</summary>
    NextLine
}
