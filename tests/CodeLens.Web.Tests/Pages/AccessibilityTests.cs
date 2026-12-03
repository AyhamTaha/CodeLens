using AngleSharp.Dom;
using Bunit;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Components;
using CodeLens.Web.Models;
using CodeLens.Web.Pages;
using CodeLens.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace CodeLens.Web.Tests.Pages;

/// <summary>Working from the keyboard, and what a screen reader is told.</summary>
public sealed class AccessibilityTests : BunitContext
{
    public AccessibilityTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(ExecutionLimits.Default);
        // Long enough that a run is still going when the test looks at the page.
        Services.AddSingleton(new RunSettings(TimeSpan.FromMinutes(1)));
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

    private static Task PressAsync(IRenderedComponent<Home> page, string command)
    {
        var shortcuts = page.FindComponent<KeyboardShortcuts>();
        // Not awaited by the caller's thread for a run, which only ends when it is stopped.
        return page.InvokeAsync(() => { _ = shortcuts.Instance.OnShortcut(command); });
    }

    [Fact]
    public async Task Shortcuts_NextAndPrevious_StepTheProgram()
    {
        var page = await RenderWithAsync("int a = 1;\nint b = 2;");
        var editor = page.FindComponent<CodeEditor>();

        await PressAsync(page, "next");
        await PressAsync(page, "next");
        Assert.Equal(2, editor.Instance.CurrentLine);

        await PressAsync(page, "previous");
        Assert.Equal(1, editor.Instance.CurrentLine);
    }

    [Fact]
    public async Task Shortcuts_Toggle_RunsThenPauses()
    {
        var page = await RenderWithAsync("int a = 1;");

        await PressAsync(page, "toggle");
        Assert.Contains("Running", page.Find("[role=status]").TextContent);

        await PressAsync(page, "toggle");
        // No step has run yet, so stopping leaves the program ready.
        Assert.Contains("Ready", page.Find("[role=status]").TextContent);
    }

    [Fact]
    public async Task Shortcuts_UnknownCommand_ChangesNothing()
    {
        var page = await RenderWithAsync("int a = 1;");

        await PressAsync(page, "delete");

        Assert.Contains("Not started", page.Find("[role=status]").TextContent);
    }

    [Theory]
    [InlineData("Run", "Control+Enter")]
    [InlineData("Pause", "Control+Enter")]
    [InlineData("Previous", "F9")]
    [InlineData("Next step", "F10")]
    public void Toolbar_Button_NamesItsKey(string label, string key)
    {
        var page = Render<Home>();

        Assert.Equal(key, Button(page, label).GetAttribute("aria-keyshortcuts"));
        Assert.Contains("F10", page.Find(".keys").TextContent);
    }

    [Fact]
    public async Task Announcements_WhileRunning_AreSilenced()
    {
        var page = await RenderWithAsync("System.out.println(1);");
        Assert.All(page.FindAll("[aria-live]"), element => Assert.Equal("polite", element.GetAttribute("aria-live")));

        Button(page, "Run").Click();

        Assert.All(page.FindAll("[aria-live]"), element => Assert.Equal("off", element.GetAttribute("aria-live")));

        Button(page, "Pause").Click();

        Assert.All(page.FindAll("[aria-live]"), element => Assert.Equal("polite", element.GetAttribute("aria-live")));
    }

    [Fact]
    public void Speed_IsALabelledChoiceStartingAtNormal()
    {
        var page = Render<Home>();

        var select = page.Find("select#run-speed");

        Assert.Equal("Speed", page.Find("label[for=run-speed]").TextContent.Trim());
        Assert.Equal(["Slow", "Normal", "Fast"], select.QuerySelectorAll("option").Select(o => o.TextContent.Trim()));
        Assert.Equal(nameof(RunSpeed.Normal), select.GetAttribute("value"));
    }

    [Fact]
    public void Speed_WhenChanged_IsKept()
    {
        var page = Render<Home>();

        page.Find("select#run-speed").Change(nameof(RunSpeed.Fast));

        Assert.Equal(RunSpeed.Fast, page.FindComponent<ExecutionToolbar>().Instance.Speed);
    }

    [Theory]
    [InlineData(RunSpeed.Slow, 1200)]
    [InlineData(RunSpeed.Normal, 600)]
    [InlineData(RunSpeed.Fast, 200)]
    public void DelayFor_Speed_ScalesTheStepDelay(RunSpeed speed, int milliseconds)
    {
        Assert.Equal(TimeSpan.FromMilliseconds(milliseconds), RunSettings.Default.DelayFor(speed));
    }

    [Fact]
    public void Library_Escape_ClosesTheList()
    {
        var page = Render<Home>();
        Button(page, "Examples and exercises").Click();

        page.Find(".library").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Empty(page.FindAll("#library-list"));
        Assert.Equal("false", Button(page, "Examples and exercises").GetAttribute("aria-expanded"));
    }
}
