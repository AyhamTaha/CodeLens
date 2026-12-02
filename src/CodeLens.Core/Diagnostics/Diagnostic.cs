namespace CodeLens.Core.Diagnostics;

/// <summary>A problem found in student code, reported as data rather than thrown.</summary>
/// <param name="Code">Stable identifier, for example "CL0001".</param>
/// <param name="Message">Plain-language description of what went wrong.</param>
/// <param name="Span">Where it happened.</param>
/// <param name="Suggestion">Optional hint on how to fix it.</param>
public sealed record Diagnostic(string Code, string Message, SourceSpan Span, string? Suggestion = null)
{
    public override string ToString()
    {
        var text = $"Line {Span.Line}, column {Span.Column}: {Message} ({Code})";
        return Suggestion is null ? text : $"{text} {Suggestion}";
    }
}
