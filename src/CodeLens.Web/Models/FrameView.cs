namespace CodeLens.Web.Models;

/// <summary>A method on the call stack that waits for a call to return.</summary>
/// <param name="Line">The line of the call it waits for.</param>
public sealed record FrameView(string Method, int Line, IReadOnlyList<ScopeView> Scopes);
