namespace CodeLens.Core.Execution;

/// <summary>Which block a scope belongs to.</summary>
public enum ScopeKind
{
    Program,
    IfBlock,
    ElseBlock,
    WhileBody,

    /// <summary>The variables declared in a for header. The body has its own scope inside it.</summary>
    ForLoop,
    ForBody,
    DoBody,
    SwitchBlock
}
