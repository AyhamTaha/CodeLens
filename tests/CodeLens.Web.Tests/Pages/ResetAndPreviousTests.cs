using AngleSharp.Dom;
using Bunit;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Components;
using CodeLens.Web.Pages;
using CodeLens.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CodeLens.Web.Tests.Pages;

/// <summary>Going back, and starting again, as the whole page shows it.</summary>
public sealed class ResetAndPreviousTests : BunitContext
{
    public ResetAndPreviousTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(ExecutionLimits.Default);
        Services.AddSingleton(RunSettings.Default);
        Services.AddScoped<WorkspaceController>();
    }

    private async Task<IRenderedComponent<Home>> RenderWithAsync(string source)
    {
        var page = Render<Home>();
        await page.InvokeAsync(() => page.FindComponent<CodeEditor>().Instance.OnTextChanged(Wrapped.Source(source)));
        return page;
    }

    private static IElement Button(IRenderedComponent<Home> page, string label) =>
        page.FindAll("button").Single(b => b.TextContent.Trim() == label);

    private static void Click(IRenderedComponent<Home> page, string label, int times = 1)
    {
        for (var i = 0; i < times; i++)
        {
            Button(page, label).Click();
        }
    }

    private static string Status(IRenderedComponent<Home> page) => page.Find("[role=status]").TextContent;

    [Fact]
    public async Task Previous_FromARuntimeError_RemovesItAndNextBringsItBack()
    {
        var page = await RenderWithAsync("int x = 0;\nSystem.out.println(1 / x);");
        var editor = page.FindComponent<CodeEditor>();
        Click(page, "Next step", 3);
        Assert.Equal(2, editor.Instance.ErrorLine);

        Click(page, "Previous");

        Assert.Null(editor.Instance.ErrorLine);
        Assert.Equal(2, editor.Instance.CurrentLine);
        Assert.DoesNotContain("Problems", page.Markup);

        Click(page, "Next step");

        Assert.Equal(2, editor.Instance.ErrorLine);
        Assert.Contains("an int cannot be divided by zero", page.Markup);
    }

    [Fact]
    public async Task Reset_AfterARuntimeError_StartsAgain()
    {
        var page = await RenderWithAsync("System.out.println(\"a\");\nSystem.out.println(1 / 0);");
        Click(page, "Next step", 3);

        Click(page, "Reset");

        Assert.Contains("Ready", Status(page));
        Assert.Equal(1, page.FindComponent<CodeEditor>().Instance.CurrentLine);
        Assert.Null(page.FindComponent<CodeEditor>().Instance.ErrorLine);
        Assert.Contains("Nothing printed yet.", page.Markup);
        Assert.True(Button(page, "Previous").HasAttribute("disabled"));
        Assert.True(Button(page, "Reset").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Reset_WithTextTypedButNotSent_LeavesTheNextRequestEmpty()
    {
        var page = await RenderWithAsync("int n = input.nextInt();");
        Click(page, "Next step", 3);
        page.Find("#program-input").Change("12");

        Click(page, "Reset");
        Click(page, "Next step", 2);

        Assert.Equal(string.Empty, page.Find("#program-input").GetAttribute("value") ?? string.Empty);
    }

    /// <summary>Otherwise Next only replays the old answer, and nothing short of editing asks again.</summary>
    [Fact]
    public async Task Reset_AfterSteppingBackToTheStart_AsksForInputAgain()
    {
        var page = await RenderWithAsync("int n = input.nextInt();");
        Click(page, "Next step", 3);
        page.Find("#program-input").Change("4");
        await page.Find("form").SubmitAsync();
        Click(page, "Previous", 2);
        Assert.True(Button(page, "Previous").HasAttribute("disabled"));

        Assert.False(Button(page, "Reset").HasAttribute("disabled"));
        Click(page, "Reset");
        Click(page, "Next step", 2);

        Assert.Contains("Waiting for input", Status(page));
    }

    [Fact]
    public async Task Next_WithMoreProblemsThanCanBeListed_SaysSo()
    {
        var page = await RenderWithAsync(string.Join('\n', Enumerable.Repeat("break;", 25)));

        Click(page, "Next step");

        Assert.Contains("At most 20 problems are listed at a time", page.Markup);
    }
}
