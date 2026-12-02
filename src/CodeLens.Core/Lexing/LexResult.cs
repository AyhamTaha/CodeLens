using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Lexing;

/// <param name="Tokens">Always ends with an <see cref="TokenKind.EndOfFile"/> token.</param>
public sealed record LexResult(IReadOnlyList<Token> Tokens, IReadOnlyList<Diagnostic> Diagnostics);
