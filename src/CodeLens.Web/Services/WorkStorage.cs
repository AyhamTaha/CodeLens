using CodeLens.Web.Models;
using Microsoft.JSInterop;

namespace CodeLens.Web.Services;

/// <summary>The only C# code that talks to the storage script.</summary>
public sealed class WorkStorage(IJSRuntime js)
{
    /// <returns>What was saved, or null if there is nothing or it cannot be read.</returns>
    public async ValueTask<SavedWork?> LoadAsync()
    {
        try
        {
            return await js.InvokeAsync<SavedWork?>("codelensWork.load");
        }
        catch (JSException)
        {
            return null;
        }
    }

    /// <returns>Whether the browser kept it.</returns>
    public async ValueTask<bool> SaveAsync(SavedWork work)
    {
        try
        {
            return await js.InvokeAsync<bool>("codelensWork.save", work);
        }
        catch (JSException)
        {
            return false;
        }
    }
}
