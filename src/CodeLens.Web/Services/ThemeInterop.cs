using Microsoft.JSInterop;

namespace CodeLens.Web.Services;

/// <summary>The only C# code that talks to the theme script.</summary>
public sealed class ThemeInterop(IJSRuntime js)
{
    /// <returns>"light" or "dark".</returns>
    public ValueTask<string> CurrentAsync() => js.InvokeAsync<string>("codelensTheme.current");

    /// <returns>The theme now in use.</returns>
    public ValueTask<string> ToggleAsync() => js.InvokeAsync<string>("codelensTheme.toggle");
}
