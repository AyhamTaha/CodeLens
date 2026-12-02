using Microsoft.JSInterop;

namespace CodeLens.Web.Services;

/// <summary>The only C# code that talks to the keyboard shortcut script.</summary>
public sealed class ShortcutInterop(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _module;
    private IJSObjectReference? _listener;

    public async Task ListenAsync<T>(DotNetObjectReference<T> callbacks) where T : class
    {
        _module = await js.InvokeAsync<IJSObjectReference>("import", "./js/shortcuts.js");
        _listener = await _module.InvokeAsync<IJSObjectReference>("listen", callbacks);
    }

    public async ValueTask DisposeAsync()
    {
        if (_listener is not null)
        {
            await _listener.InvokeVoidAsync("dispose");
            await _listener.DisposeAsync();
            _listener = null;
        }

        if (_module is not null)
        {
            await _module.DisposeAsync();
            _module = null;
        }
    }
}
