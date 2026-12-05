using Bunit;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Components;
using CodeLens.Web.Pages;
using CodeLens.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CodeLens.Web.Tests.Pages;

/// <summary>The panel that shows how the last step worked out its expressions.</summary>
public sealed class CalculationPanelTests : BunitContext
{
    public CalculationPanelTests()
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
            Click(page, "Next step");
        }

        return page;
    }

    private static void Click(IRenderedComponent<Home> page, string button) =>
        page.FindAll("button").Single(b => b.TextContent.Trim() == button).Click();

    [Fact]
    public async Task TheStages_AreListedInOrderUnderTheirTitle()
    {
        var page = await StepAsync("int i = 0;\nif (i < 5) { }", 3);

        Assert.Equal("Condition", page.Find(".calculations h3").TextContent);
        Assert.Equal(["i < 5", "0 < 5", "true"],
            page.FindAll(".calculations li code").Select(line => line.TextContent));
    }

    [Fact]
    public async Task Notes_AreShownUnderTheLines()
    {
        var page = await StepAsync("double d = 7 / 2;", 2);

        Assert.Contains("both are whole numbers", page.Find(".calculations").TextContent);
    }

    [Fact]
    public async Task TextTypedByTheStudent_IsNeverTreatedAsMarkup()
    {
        var page = await StepAsync("String s = \"<b>x</b>\";\nSystem.out.println(s + 1);", 3);

        Assert.Empty(page.FindAll(".calculations b"));
        Assert.Contains("<b>x</b>", page.Find(".calculations").TextContent);
    }

    [Fact]
    public async Task ThePanel_FollowsPreviousAndHidesWhenThereIsNothingToShow()
    {
        var page = await StepAsync("int a = 1 + 1;\nSystem.out.println(\"hi\");", 3);
        Assert.Empty(page.FindAll(".calculations"));

        Click(page, "Previous");

        Assert.Single(page.FindAll(".calculations"));
    }
}
