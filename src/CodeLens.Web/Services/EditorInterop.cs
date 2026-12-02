using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CodeLens.Web.Services;

/// <summary>The only C# code that talks to the JavaScript editor bundle.</summary>
public sealed class EditorInterop(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _module;
    private IJSObjectReference? _editor;

    public async Task CreateAsync<T>(ElementReference host, string text, bool readOnly, string label,
        DotNetObjectReference<T> callbacks) where T : class
    {
        _module = await js.InvokeAsync<IJSObjectReference>("import", "./js/editor.bundle.js");
        _editor = await _module.InvokeAsync<IJSObjectReference>(
            "createEditor", host, new { text, readOnly, label }, callbacks);
    }

    public ValueTask SetTextAsync(string text) => InvokeAsync("setText", text);

    public ValueTask SetReadOnlyAsync(bool readOnly) => InvokeAsync("setReadOnly", readOnly);

    public ValueTask SetMarkedLinesAsync(int? currentLine, int? errorLine) =>
        InvokeAsync("setMarkedLines", currentLine, errorLine);

    public async ValueTask DisposeAsync()
    {
        if (_editor is not null)
        {
            await _editor.InvokeVoidAsync("destroy");
            await _editor.DisposeAsync();
            _editor = null;
        }

        if (_module is not null)
        {
            await _module.DisposeAsync();
            _module = null;
        }
    }

    private ValueTask InvokeAsync(string method, params object?[] arguments) =>
        _editor?.InvokeVoidAsync(method, arguments) ?? ValueTask.CompletedTask;
}
