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

    /// <returns>The saved marks; none if nothing was saved or it cannot be read.</returns>
    public async ValueTask<string[]> LoadSolvedAsync()
    {
        try
        {
            return await js.InvokeAsync<string[]?>("codelensWork.loadSolved") ?? [];
        }
        catch (JSException)
        {
            return [];
        }
    }

    /// <returns>Whether the browser kept them.</returns>
    public async ValueTask<bool> SaveSolvedAsync(string[] ids)
    {
        try
        {
            // As one argument, not one argument for each id.
            return await js.InvokeAsync<bool>("codelensWork.saveSolved", new object[] { ids });
        }
        catch (JSException)
        {
            return false;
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
