using Bunit;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Components;
using CodeLens.Web.Pages;
using CodeLens.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CodeLens.Web.Tests.Pages;

/// <summary>What the page shows for char values and for the steps of a switch.</summary>
public sealed class SwitchAndCharTests : BunitContext
{
    public SwitchAndCharTests()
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

    [Theory]
    [InlineData("char c = 'a';", "'a'")]
    [InlineData("char c = '\\n';", "'\\n'")]
    [InlineData("char c = 0;", "'\\u0000'")]
    public async Task AChar_IsShownInSingleQuotes(string source, string shown)
    {
        var page = await StepAsync(source, 2);

        Assert.Equal(shown, page.Find("tbody tr .value").TextContent);
        Assert.Equal("char", page.Find("tbody tr td.muted").TextContent);
    }

    [Theory]
    [InlineData("switch (2) {\ncase 2:\n    break;\n}", "compared the switch value 2 with the cases and continues at case 2.")]
    [InlineData("switch (9) {\ncase 2:\n    break;\ndefault:\n    break;\n}", "so it continues at default.")]
    [InlineData("switch (9) {\ncase 2:\n    break;\n}", "so the switch is skipped.")]
    public async Task ASwitchStep_SaysWhereItGoes(string source, string said)
    {
        var page = await StepAsync(source, 2);

        Assert.Contains(said, page.Markup);
    }

    [Fact]
    public async Task FallingThroughAndBreaking_AreExplained()
    {
        var page = await StepAsync("switch (1) {\ncase 1:\n    int a = 1;\ncase 2:\n    break;\n}", 4);

        Assert.Contains("falls through into case 2", page.Markup);
        Assert.Contains("switch", page.Find("caption").TextContent);

        page.FindAll("button").Single(b => b.TextContent.Trim() == "Next step").Click();

        Assert.Contains("used break to leave the switch.", page.Markup);
    }
}
