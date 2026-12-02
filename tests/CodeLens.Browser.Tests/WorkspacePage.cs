using Microsoft.Playwright;

namespace CodeLens.Browser.Tests;

/// <summary>One fresh browser tab on the workspace, with the things a student does to it.</summary>
internal sealed class WorkspacePage : IAsyncDisposable
{
    private readonly IBrowserContext _context;
    private readonly List<string> _problems = [];

    private WorkspacePage(IBrowserContext context, IPage page)
    {
        _context = context;
        Page = page;
        page.Console += (_, message) =>
        {
            if (message.Type == "error")
            {
                _problems.Add(message.Text);
            }
        };
        page.PageError += (_, error) => _problems.Add(error);
    }

    public IPage Page { get; }

    /// <summary>Errors the browser reported, including anything the security policy blocked.</summary>
    public IReadOnlyList<string> Problems => _problems;

    public ILocator Editor => Page.GetByRole(AriaRole.Textbox, new() { Name = "Code editor" });

    public ILocator Status => Page.Locator(".status");

    public ILocator Explanation => Page.Locator(".explanation p");

    public ILocator Output => Page.GetByRole(AriaRole.Region, new() { Name = "Program output" });

    public ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    public static async Task<WorkspacePage> OpenAsync(PublishedSite site, int width = 1366, int height = 900,
        string path = "")
    {
        var context = await site.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = height } });
        var page = new WorkspacePage(context, await context.NewPageAsync());
        await page.Page.GotoAsync($"{site.Address}/{path}");
        if (path.Length == 0)
        {
            await page.Editor.WaitForAsync(new() { Timeout = 60_000 });
        }

        return page;
    }

    /// <summary>Replaces the code. The text arrives at once, as a paste would.</summary>
    public async Task WriteAsync(string source)
    {
        await Editor.ClickAsync();
        await Page.Keyboard.PressAsync("Control+a");
        await Page.Keyboard.PressAsync("Delete");
        await Page.Keyboard.InsertTextAsync(source);
    }

    public async Task NextAsync(int times)
    {
        for (var i = 0; i < times; i++)
        {
            await Button("Next step").ClickAsync();
        }
    }

    public ILocator Variable(string name) =>
        Page.Locator("table tbody tr").Filter(new()
        {
            Has = Page.Locator("th", new() { HasTextRegex = new($"^{name}$") })
        });

    public ValueTask DisposeAsync() => new(_context.CloseAsync());
}
