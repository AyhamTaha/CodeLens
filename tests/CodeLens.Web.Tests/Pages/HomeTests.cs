using AngleSharp.Dom;
using Bunit;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Components;
using CodeLens.Web.Pages;
using CodeLens.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CodeLens.Web.Tests.Pages;

/// <summary>The whole workspace, with the JavaScript editor replaced by bUnit's fake.</summary>
public sealed class HomeTests : BunitContext
{
    public HomeTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(ExecutionLimits.Default);
        Services.AddSingleton(new RunSettings(TimeSpan.FromMilliseconds(1)));
        Services.AddScoped<WorkspaceController>();
    }

    private async Task<IRenderedComponent<Home>> RenderWithAsync(string source)
    {
        var page = Render<Home>();
        var editor = page.FindComponent<CodeEditor>();
        await page.InvokeAsync(() => editor.Instance.OnTextChanged(Wrapped.Source(source)));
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

    [Fact]
    public async Task Next_ThroughAProgram_ShowsLineMemoryAndOutput()
    {
        var page = await RenderWithAsync("int total = 1;\ntotal += 2;\nSystem.out.println(total);");
        var editor = page.FindComponent<CodeEditor>();

        Click(page, "Next step");
        Assert.Equal(1, editor.Instance.CurrentLine);

        Click(page, "Next step", 2);

        Assert.Equal(3, editor.Instance.CurrentLine);
        Assert.Contains("changed, was 1", page.Markup);
        Assert.Equal("3", page.Find("tbody tr .value").TextContent);

        Click(page, "Next step");

        Assert.Equal("3\n", page.Find("pre").TextContent);
        Assert.True(Button(page, "Next step").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Previous_AfterAChange_RestoresTheEarlierValue()
    {
        var page = await RenderWithAsync("int total = 1;\ntotal += 2;");
        Click(page, "Next step", 3);

        Click(page, "Previous");

        Assert.Equal("1", page.Find("tbody tr .value").TextContent);
        Assert.Equal(2, page.FindComponent<CodeEditor>().Instance.CurrentLine);
    }

    [Fact]
    public async Task Run_ShortProgram_Finishes()
    {
        var page = await RenderWithAsync("System.out.print(1);\nSystem.out.print(2);");

        Click(page, "Run");

        // A run pauses between steps, which can take over a second on a busy computer.
        page.WaitForAssertion(() => Assert.Contains("Finished", page.Find("[role=status]").TextContent),
            TimeSpan.FromSeconds(10));
        Assert.Equal("12", page.Find("pre").TextContent);
    }

    [Fact]
    public async Task Next_IntoALoop_ShowsTheLoopVariable()
    {
        var page = await RenderWithAsync("for (int i = 0; i < 2; i++) {\n    System.out.print(i);\n}");

        Click(page, "Next step", 2);

        Assert.Contains("for loop", page.Find("caption").TextContent);
        Assert.Equal("0", page.Find("tbody tr .value").TextContent);
    }

    [Fact]
    public async Task Next_ThroughAnArrayWrite_ShowsTheCellsWithTheirIndexes()
    {
        var page = await RenderWithAsync("int[] a = { 7, 4 };\na[1] = 5;");

        Click(page, "Next step", 3);

        Assert.Equal(["7", "5"], page.FindAll(".cells .value").Select(cell => cell.TextContent.Trim()));
        Assert.Contains("was 4", page.Find(".cells .written").TextContent);
        Assert.Contains("index 1", page.Find(".cells .written .index").TextContent);

        Click(page, "Previous");

        Assert.Equal(["7", "4"], page.FindAll(".cells .value").Select(cell => cell.TextContent.Trim()));
        Assert.Empty(page.FindAll(".cells .written"));
    }

    [Fact]
    public async Task Send_AfterAReadingLine_StoresTheValueAndListsIt()
    {
        var page = await RenderWithAsync("String name = input.nextLine();\nSystem.out.println(\"Hi \" + name);");
        Click(page, "Next step", 3);
        Assert.Contains("Waiting for input", page.Find("[role=status]").TextContent);
        Assert.True(Button(page, "Next step").HasAttribute("disabled"));

        page.Find("#program-input").Change("<b>Sam</b>");
        page.Find("form").Submit();
        Click(page, "Next step");

        Assert.Equal("Hi <b>Sam</b>\n", page.Find("pre").TextContent);
        Assert.Contains("<b>Sam</b>", page.Find(".input-history").TextContent);
        Assert.Empty(page.FindAll("b"));
        Assert.Empty(page.FindAll("form"));
    }

    [Fact]
    public async Task Send_MoreThanIsRead_ShowsWhatIsStillOnTheLine()
    {
        var page = await RenderWithAsync("int a = input.nextInt();");
        Assert.Empty(page.FindAll(".left-on-line"));
        Click(page, "Next step", 3);

        page.Find("#program-input").Change("3 4");
        page.Find("form").Submit();

        Assert.Equal("\" 4\"", page.Find(".left-on-line code").TextContent);
    }

    [Fact]
    public async Task Send_AnEmptyLine_ShowsAnAlertAndKeepsAsking()
    {
        var page = await RenderWithAsync("int n = input.nextInt();");
        Click(page, "Next step", 3);

        page.Find("#program-input").Change("   ");
        page.Find("form").Submit();

        Assert.Contains("Java keeps waiting", page.Find("form [role=alert]").TextContent);
        Assert.Equal("true", page.Find("#program-input").GetAttribute("aria-invalid"));
    }

    [Fact]
    public async Task Next_WithATypeError_ListsTheProblem()
    {
        var page = await RenderWithAsync("int a = \"x\";");

        Click(page, "Next step");

        Assert.Contains("Problems (1)", page.Markup);
        Assert.Equal(1, page.FindComponent<CodeEditor>().Instance.ErrorLine);
    }

    [Fact]
    public async Task Output_ContainingMarkup_IsShownAsText()
    {
        var page = await RenderWithAsync("System.out.println(\"<b>x</b>\");");

        Click(page, "Next step", 2);

        Assert.Equal("<b>x</b>\n", page.Find("pre").TextContent);
        Assert.Empty(page.FindAll("pre b"));
    }
}
