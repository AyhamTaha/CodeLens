using AngleSharp.Dom;
using Bunit;
using CodeLens.Core.Execution;
using CodeLens.Web.Components;
using CodeLens.Web.Layout;
using CodeLens.Web.Library;
using CodeLens.Web.Pages;
using CodeLens.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CodeLens.Web.Tests.Pages;

/// <summary>Where things are on the page, and the choice of theme.</summary>
public sealed class LayoutTests : BunitContext
{
    public LayoutTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(ExecutionLimits.Default);
        Services.AddSingleton(RunSettings.Default);
        Services.AddScoped<WorkspaceController>();
    }

    private static IElement Button(IRenderedComponent<Home> page, string label) =>
        page.FindAll("button").Single(b => b.TextContent.Trim() == label);

    private static int PositionOf(IRenderedComponent<Home> page, string selector)
    {
        var all = page.FindAll("*").ToList();
        var found = page.Find(selector);
        return all.FindIndex(element => element.OuterHtml == found.OuterHtml);
    }

    [Fact]
    public void Explanation_ComesBeforeTheCode()
    {
        var page = Render<Home>();

        Assert.True(PositionOf(page, ".explanation") < PositionOf(page, ".editor-panel"));
    }

    [Fact]
    public void Input_IsNotShownUntilThereIsSomethingToSay()
    {
        var page = Render<Home>();

        Assert.Empty(page.FindAll("#input-title"));
    }

    [Fact]
    public async Task Input_WhenTheProgramAsks_StandsAboveMemory()
    {
        var page = Render<Home>();
        await page.InvokeAsync(() => page.FindComponent<CodeEditor>().Instance.OnTextChanged(
            "import java.util.Scanner;\npublic class Main { public static void main(String[] args) {\n" +
            "Scanner input = new Scanner(System.in);\nint n = input.nextInt();\n} }"));

        for (var i = 0; i < 3; i++)
        {
            Button(page, "Next step").Click();
        }

        Assert.True(PositionOf(page, "#input-title") < PositionOf(page, "#memory-title"));
    }

    [Fact]
    public void Lesson_CanBeFoldedAway()
    {
        var page = Render<Home>();
        Button(page, "Examples and exercises").Click();
        Button(page, CodeExamples.All[0].Title).Click();

        var fold = page.Find(".lesson details.lesson-body");

        Assert.True(fold.HasAttribute("open"));
        Assert.Contains(CodeExamples.All[0].Title, fold.QuerySelector("summary")!.TextContent);
    }

    [Theory]
    [InlineData("dark", "Light theme")]
    [InlineData("light", "Dark theme")]
    public void ThemeButton_NamesTheOtherTheme(string current, string label)
    {
        JSInterop.Setup<string>("codelensTheme.current").SetResult(current);

        var toggle = Render<ThemeToggle>();

        Assert.Equal(label, toggle.Find("button").TextContent.Trim());
    }

    [Fact]
    public void ThemeButton_Pressed_SwitchesAndRenamesItself()
    {
        JSInterop.Setup<string>("codelensTheme.current").SetResult("dark");
        JSInterop.Setup<string>("codelensTheme.toggle").SetResult("light");
        var toggle = Render<ThemeToggle>();

        toggle.Find("button").Click();

        Assert.Equal("Dark theme", toggle.Find("button").TextContent.Trim());
        Assert.Single(JSInterop.Invocations["codelensTheme.toggle"]);
    }
}
