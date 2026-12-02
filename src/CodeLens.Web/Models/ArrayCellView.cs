namespace CodeLens.Web.Models;

/// <param name="PreviousValue">Set only when the last step wrote this element.</param>
/// <param name="WasRead">True when the last step read this element.</param>
public sealed record ArrayCellView(string Value, string? PreviousValue = null, bool WasRead = false);
