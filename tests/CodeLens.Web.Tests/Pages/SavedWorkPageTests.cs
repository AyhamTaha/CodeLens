using Bunit;
using CodeLens.Core.Execution;
using CodeLens.Web.Components;
using CodeLens.Web.Models;
using CodeLens.Web.Pages;
using CodeLens.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CodeLens.Web.Tests.Pages;

/// <summary>The page keeps the code through the browser's storage, here played by bUnit.</summary>
public sealed class SavedWorkPageTests : BunitContext
{
    private const string Load = "codelensWork.load";
    private const string Save = "codelensWork.save";

    public SavedWorkPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(ExecutionLimits.Default);
        Services.AddSingleton(RunSettings.Default);
        Services.AddScoped<WorkspaceController>();
    }

    private static Task Type(IRenderedComponent<Home> page, string text) =>
        page.InvokeAsync(() => page.FindComponent<CodeEditor>().Instance.OnTextChanged(text));

    [Fact]
    public void Open_WithSavedCode_ShowsIt()
    {
        JSInterop.Setup<SavedWork?>(Load).SetResult(new SavedWork("class Mine {}", null));

        var page = Render<Home>();

        page.WaitForAssertion(() =>
            Assert.Equal("class Mine {}", page.FindComponent<CodeEditor>().Instance.Text));
    }

    [Fact]
    public void Open_WithNothingSaved_SavesNothing()
    {
        var save = JSInterop.Setup<bool>(Save, _ => true).SetResult(true);

        Render<Home>();

        Assert.Empty(save.Invocations);
    }

    [Fact]
    public async Task Type_SavesTheCodeAndSaysSo()
    {
        var save = JSInterop.Setup<bool>(Save, _ => true).SetResult(true);
        var page = Render<Home>();

        await Type(page, "class Typed {}");

        var saved = Assert.Single(save.Invocations);
        Assert.Equal(new SavedWork("class Typed {}", null), saved.Arguments[0]);
        page.WaitForAssertion(() => Assert.Contains("saved in this browser", page.Find(".saved-note").TextContent));
    }

    [Fact]
    public async Task Step_WithoutChangingTheCode_DoesNotSaveAgain()
    {
        var save = JSInterop.Setup<bool>(Save, _ => true).SetResult(true);
        var page = Render<Home>();
        await Type(page, "public class Main { public static void main(String[] args) { int a = 1; } }");

        page.FindAll("button").Single(b => b.TextContent.Trim() == "Next step").Click();

        Assert.Single(save.Invocations);
    }

    [Fact]
    public async Task Leave_BeforeTheSavedCodeArrives_StopsListening()
    {
        var load = JSInterop.Setup<SavedWork?>(Load);
        var save = JSInterop.Setup<bool>(Save, _ => true).SetResult(true);
        Render<AutoSave>();
        var controller = Services.GetRequiredService<WorkspaceController>();

        await DisposeComponentsAsync();
        load.SetResult(null);
        // The component carries on after the load on its own time; give it the chance to.
        await Task.Delay(100);
        controller.Edit("class Later {}");
        await Task.Delay(100);

        Assert.Empty(save.Invocations);
    }

    [Fact]
    public async Task Type_WhenTheBrowserRefusesToSave_SaysSo()
    {
        JSInterop.Setup<bool>(Save, _ => true).SetResult(false);
        var page = Render<Home>();

        await Type(page, "class Typed {}");

        page.WaitForAssertion(() => Assert.Contains("could not be saved", page.Find(".saved-note").TextContent));
    }
}
