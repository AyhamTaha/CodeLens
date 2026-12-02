using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Lexing;

/// <param name="Text">The source text, except for string literals where it is the unescaped value.</param>
public sealed record Token(TokenKind Kind, string Text, SourceSpan Span);
