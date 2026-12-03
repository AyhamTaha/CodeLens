using CodeLens.Core.Tests.Java;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace CodeLens.Browser.Tests;

/// <summary>
/// The demonstration of docs/academic/DEMO_SCRIPT.md, scene by scene in one tab, as it is
/// presented. If a scene changes, change the script too.
/// </summary>
[Collection(SiteCollection.Name)]
public sealed class DemoScriptTests(PublishedSite site)
{
    private static readonly LocatorAssertionsToContainTextOptions Patient = new() { Timeout = 30_000 };

    [BrowserFact]
    public async Task Demo_AllScenes_ShowWhatTheScriptSays()
    {
        await using var demo = await WorkspacePage.OpenAsync(site);

        await StepThroughTheSearch(demo);
        await FindARuntimeError(demo);
        await AskAndAnswer(demo);
        await ReportMistakesBeforeRunning(demo);
        await StayWithinLimits(demo);
        await ShowTextAsText(demo);

        Assert.Empty(demo.Problems);
    }

    private static async Task StepThroughTheSearch(WorkspacePage demo)
    {
        await LoadAsync(demo, "Finding the largest value");

        await demo.NextAsync(6);
        await Expect(demo.Explanation).ToContainTextAsync("checked the if condition: it is true");
        await Expect(demo.Page.Locator(".cells .cell.read")).ToHaveCountAsync(1);

        await demo.NextAsync(1);
        await Expect(demo.Explanation).ToContainTextAsync("changed largest from 12 to 45");

        await demo.Button("Previous").ClickAsync();
        await Expect(demo.Variable("largest").Locator(".value")).ToHaveTextAsync("12");
    }

    private static async Task FindARuntimeError(WorkspacePage demo)
    {
        await LoadAsync(demo, "One step past the end");
        await demo.Page.GetByLabel("Speed").SelectOptionAsync("Fast");

        await demo.Button("Run").ClickAsync();
        await Expect(demo.Status).ToContainTextAsync("Runtime error", Patient);
        await Expect(demo.Page.Locator(".problems")).ToContainTextAsync("Index 3 is outside the array 'a' of length 3.");

        await demo.Button("Previous").ClickAsync();
        await Expect(demo.Variable("i").Locator(".value")).ToHaveTextAsync("3");
        await Expect(demo.Page.Locator(".problems")).ToHaveCountAsync(0);
    }

    private static async Task AskAndAnswer(WorkspacePage demo)
    {
        await LoadAsync(demo, "Ask and answer");
        var box = demo.Page.Locator("#program-input");

        await demo.Button("Run").ClickAsync();
        await Expect(demo.Status).ToContainTextAsync("Waiting for input", Patient);
        await box.FillAsync("Sam");
        await box.PressAsync("Enter");

        await Expect(demo.Page.Locator("label[for=program-input]")).ToContainTextAsync("age", Patient);
        await box.PressAsync("Enter");
        await Expect(demo.Page.Locator("#program-input-error")).ToContainTextAsync("Java keeps waiting");

        await box.FillAsync("19");
        await box.PressAsync("Enter");
        await Expect(demo.Output).ToContainTextAsync("Sam will be 20 next year.", Patient);
    }

    private static async Task ReportMistakesBeforeRunning(WorkspacePage demo)
    {
        await demo.WriteAsync(JavaSource.Program("int total = 0;\ntotl += 1;"));
        await demo.NextAsync(1);

        await Expect(demo.Page.Locator(".problems")).ToContainTextAsync("Did you mean 'total'?");
    }

    private static async Task StayWithinLimits(WorkspacePage demo)
    {
        await demo.WriteAsync(JavaSource.Program("String s = \"ab\";\nwhile (true) {\n    s += s;\n}"));

        await demo.Button("Run").ClickAsync();

        await Expect(demo.Status).ToContainTextAsync("Runtime error", Patient);
        await Expect(demo.Page.Locator(".problems")).ToContainTextAsync("longer than 1,000 characters");
    }

    private static async Task ShowTextAsText(WorkspacePage demo)
    {
        await demo.WriteAsync(JavaSource.Program("System.out.println(\"<img src=x onerror=alert(1)>\");"));

        await demo.NextAsync(2);

        await Expect(demo.Output).ToContainTextAsync("<img src=x onerror=alert(1)>");
        await Expect(demo.Page.Locator("main img")).ToHaveCountAsync(0);
    }

    private static async Task LoadAsync(WorkspacePage demo, string title)
    {
        await demo.Button("Examples and exercises").ClickAsync();
        await demo.Button(title).ClickAsync();

        // Asked only when the editor holds code that was typed.
        var replace = demo.Button("Replace my code");
        if (await replace.IsVisibleAsync())
        {
            await replace.ClickAsync();
        }

        await Expect(demo.Page.Locator("#lesson-title")).ToContainTextAsync(title);
    }
}
