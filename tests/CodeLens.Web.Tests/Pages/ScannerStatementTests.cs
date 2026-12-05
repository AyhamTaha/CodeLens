using Bunit;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Components;
using CodeLens.Web.Pages;
using CodeLens.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CodeLens.Web.Tests.Pages;

/// <summary>What the page says about input.nextLine(); and input.close();</summary>
public sealed class ScannerStatementTests : BunitContext
{
    public ScannerStatementTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(ExecutionLimits.Default);
        Services.AddSingleton(new RunSettings(TimeSpan.FromMilliseconds(1)));
        Services.AddScoped<WorkspaceController>();
    }

    private async Task<IRenderedComponent<Home>> StepAsync(string source, int times)
    {
        var page = Render<Home>();
        var editor = page.FindComponent<CodeEditor>();
        await page.InvokeAsync(() => editor.Instance.OnTextChanged(Wrapped.Source(source)));
        for (var i = 0; i < times; i++)
        {
            page.FindAll("button").Single(b => b.TextContent.Trim() == "Next step").Click();
        }

        return page;
    }

    private static void Send(IRenderedComponent<Home> page, string line)
    {
        page.Find("#program-input").Change(line);
        page.Find("form").Submit();
    }

    [Fact]
    public async Task ALoneNextLine_AsksForALineAndSaysItIsThrownAway()
    {
        var page = await StepAsync("input.nextLine();", 3);
        Assert.Contains("read and thrown away", page.Find("label[for=program-input]").TextContent);
        Assert.Contains("will be thrown away", page.Markup);

        Send(page, "junk");

        Assert.Contains("from your line and threw it away. Nothing was stored.", page.Markup);
        Assert.Contains("\"junk\"", page.Find(".input-history").TextContent);
        Assert.Contains("thrown away", page.Find(".input-history").TextContent);
    }

    [Fact]
    public async Task ALoneNextLine_AfterNextInt_ShowsWhatItRemoved()
    {
        var page = await StepAsync("int a = input.nextInt();\ninput.nextLine();", 3);
        Send(page, "3 4");

        page.FindAll("button").Single(b => b.TextContent.Trim() == "Next step").Click();

        Assert.Contains("from the line already typed, without waiting, and threw it away", page.Markup);
        Assert.Empty(page.FindAll(".left-on-line"));
    }

    [Fact]
    public async Task TheListOfValuesRead_KeepsItsWordsApart()
    {
        var page = await StepAsync("int a = input.nextInt();\ninput.nextLine();", 3);
        Send(page, "3");
        page.FindAll("button").Single(b => b.TextContent.Trim() == "Next step").Click();

        var entries = page.FindAll(".input-history li")
            .Select(entry => string.Join(' ', entry.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));

        Assert.Equal(["Line 1: a read \"3\"", "Line 2: \"\" was read and thrown away (already typed)"], entries);
    }

    [Fact]
    public async Task ReadingACharacter_SaysWhichPartOfTheWordIsKept()
    {
        var page = await StepAsync("char c = input.next().charAt(0);", 3);
        Assert.Contains("(char)", page.Find("label[for=program-input]").TextContent);
        Assert.Contains("keeps its first character", page.Find("#program-input-reading").TextContent);
        Assert.Contains("Type a word for c", page.Markup);

        Send(page, "yes");

        Assert.Contains("read \"yes\" from your line, kept only its first character 'y', and",
            page.Find(".explanation p").TextContent);
        Assert.Contains("read \"yes\" and kept 'y'", Words(page.Find(".input-history li")));
    }

    [Fact]
    public async Task ReadingAOneCharacterWord_MentionsNoLoss()
    {
        var page = await StepAsync("char c = input.next().charAt(0);", 3);

        Send(page, "y");

        Assert.DoesNotContain("kept", page.Markup);
    }

    private static string Words(AngleSharp.Dom.IElement element) =>
        string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    [Fact]
    public async Task Close_IsExplained()
    {
        var page = await StepAsync("input.close();", 3);

        Assert.Contains("closed the Scanner input", page.Markup);
    }
}
