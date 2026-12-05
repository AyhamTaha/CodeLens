using AngleSharp.Dom;
using Bunit;
using CodeLens.Core.Execution;
using CodeLens.Web.Components;
using CodeLens.Web.Library;
using CodeLens.Web.Pages;
using CodeLens.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CodeLens.Web.Tests.Pages;

/// <summary>Choosing a challenge, solving it, and the mark it gets.</summary>
public sealed class ChallengePageTests : BunitContext
{
    private const string LoadSolved = "codelensWork.loadSolved";
    private const string SaveSolved = "codelensWork.saveSolved";

    public ChallengePageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(ExecutionLimits.Default);
        Services.AddSingleton(RunSettings.Default);
        Services.AddScoped<WorkspaceController>();
    }

    private static Exercise EvenSum => Challenges.All.Single(e => e.Id == "even-sum");

    private static IElement Button(IRenderedComponent<Home> page, string label) =>
        page.FindAll("button").Single(b => b.TextContent.Trim() == label);

    private static IElement Entry(IRenderedComponent<Home> page, string title) =>
        page.FindAll(".library button.entry").Single(b => b.TextContent.Contains(title));

    private static string Library(IRenderedComponent<Home> page) => page.Find("#library-list").TextContent;

    private static void OpenLibrary(IRenderedComponent<Home> page) => Button(page, "Examples and exercises").Click();

    private async Task SolveEvenSum(IRenderedComponent<Home> page)
    {
        OpenLibrary(page);
        Entry(page, EvenSum.Title).Click();
        await page.InvokeAsync(() => page.FindComponent<CodeEditor>().Instance.OnTextChanged(EvenSum.Solution));
        Button(page, "Check my solution").Click();
    }

    [Fact]
    public void Library_ListsTheChallengesByLevel_WithNothingSolved()
    {
        var page = Render<Home>();

        OpenLibrary(page);

        var section = page.Find("section[aria-labelledby='library-challenges']");
        Assert.Equal(["Easy", "Medium", "Hard"], section.QuerySelectorAll("h3").Select(h => h.TextContent));
        Assert.Equal(12, section.QuerySelectorAll("button.entry").Length);
        Assert.Contains("0 of 12 solved", section.TextContent);
        Assert.DoesNotContain("✓", Library(page));
        Assert.DoesNotContain(page.FindAll("button"), b => b.TextContent.Trim() == "Clear progress");
    }

    [Fact]
    public void Lesson_OfAChallenge_HasAHintAndACheckButNoSolution()
    {
        var page = Render<Home>();

        OpenLibrary(page);
        Entry(page, EvenSum.Title).Click();

        var lesson = page.Find(".lesson");
        Assert.Contains("Challenge (easy): " + EvenSum.Title, lesson.TextContent);
        Assert.Contains(EvenSum.Hint, lesson.TextContent);
        Assert.DoesNotContain("One possible solution", lesson.TextContent);
        Button(page, "Check my solution");
    }

    [Fact]
    public async Task Check_ASolvedChallenge_MarksItAndCountsIt()
    {
        var page = Render<Home>();

        await SolveEvenSum(page);
        OpenLibrary(page);

        Assert.Contains("Solved", Entry(page, EvenSum.Title).TextContent);
        Assert.Contains("1 of 12 solved", Library(page));
    }

    [Fact]
    public async Task Check_ASolvedChallenge_SavesTheMark()
    {
        var save = JSInterop.Setup<bool>(SaveSolved, _ => true).SetResult(true);
        var page = Render<Home>();

        await SolveEvenSum(page);

        var saved = Assert.Single(save.Invocations);
        Assert.Equal(["even-sum"], Assert.IsType<string[]>(saved.Arguments[0]));
    }

    [Fact]
    public void Open_WithSavedMarks_ShowsThem()
    {
        JSInterop.Setup<string[]?>(LoadSolved).SetResult(["prime", "even-or-odd"]);
        var save = JSInterop.Setup<bool>(SaveSolved, _ => true).SetResult(true);
        var page = Render<Home>();

        OpenLibrary(page);

        Assert.Contains("1 of 12 solved", Library(page));
        Assert.Contains("Solved", Entry(page, "Prime or not").TextContent);
        Assert.Contains("Solved", Entry(page, "Even or odd").TextContent);
        Assert.Empty(save.Invocations);
    }

    [Fact]
    public void ClearProgress_AsksFirst_AndCanBeRefused()
    {
        JSInterop.Setup<string[]?>(LoadSolved).SetResult(["prime"]);
        var save = JSInterop.Setup<bool>(SaveSolved, _ => true).SetResult(true);
        var page = Render<Home>();
        OpenLibrary(page);

        Button(page, "Clear progress").Click();
        Button(page, "Keep my progress").Click();

        Assert.Contains("1 of 12 solved", Library(page));
        Assert.Empty(save.Invocations);

        Button(page, "Clear progress").Click();
        Button(page, "Yes, clear it").Click();

        Assert.Contains("0 of 12 solved", Library(page));
        Assert.Empty(Assert.IsType<string[]>(Assert.Single(save.Invocations).Arguments[0]));
    }

    [Fact]
    public async Task Check_WhenTheMarkCannotBeSaved_SaysSo()
    {
        JSInterop.Setup<bool>(SaveSolved, _ => true).SetResult(false);
        var page = Render<Home>();

        await SolveEvenSum(page);

        page.WaitForAssertion(() =>
            Assert.Contains("solved marks could not be saved", page.Find(".saved-note").TextContent));
    }
}
