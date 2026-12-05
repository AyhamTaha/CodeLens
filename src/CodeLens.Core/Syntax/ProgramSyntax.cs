namespace CodeLens.Core.Syntax;

/// <param name="Statements">The body of main.</param>
public sealed record ProgramSyntax(IReadOnlyList<Statement> Statements)
{
    /// <summary>The static methods of the class other than main, in the order written.</summary>
    public IReadOnlyList<MethodDeclaration> Methods { get; init; } = [];
}
