namespace CodeLens.Core.Diagnostics;

/// <summary>Collects diagnostics, keeping only the first few so a broken file cannot flood the screen.</summary>
public sealed class DiagnosticBag
{
    public const int Capacity = 20;

    private readonly List<Diagnostic> _items = [];

    public void Report(string code, string message, SourceSpan span, string? suggestion = null) =>
        Add(new Diagnostic(code, message, span, suggestion));

    public void Add(Diagnostic diagnostic)
    {
        if (_items.Count < Capacity)
        {
            _items.Add(diagnostic);
        }
    }

    public IReadOnlyList<Diagnostic> ToSortedList() =>
        _items.OrderBy(d => d.Span.Line).ThenBy(d => d.Span.Column).ToList();
}
