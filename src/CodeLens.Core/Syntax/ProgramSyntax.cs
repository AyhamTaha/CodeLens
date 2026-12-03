namespace CodeLens.Core.Syntax;

/// <param name="Statements">The body of main.</param>
public sealed record ProgramSyntax(IReadOnlyList<Statement> Statements);
