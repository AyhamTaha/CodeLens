using AngleSharp.Dom;
using Bunit;
using CodeLens.Core.Execution;
using CodeLens.Web.Components;
using CodeLens.Web.Library;
using CodeLens.Web.Pages;
using CodeLens.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CodeLens.Web.Tests.Pages;

/// <summary>Asking CodeLens to check the answer to an exercise.</summary>
public sealed class ExerciseCheckTests : BunitContext
{
    private const string CheckLabel = "Check my solution";

    public ExerciseCheckTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(ExecutionLimits.Default);
        Services.AddSingleton(RunSettings.Default);
        Services.AddScoped<WorkspaceController>();
    }

    private static Exercise EvenOrOdd => Exercises.All.Single(e => e.Id == "even-or-odd");

    private static IElement Button(IRenderedComponent<Home> page, string label) =>
        page.FindAll("button").Single(b => b.TextContent.Trim() == label);

    private IRenderedComponent<Home> Open(string title)
    {
        var page = Render<Home>();
        Button(page, "Examples and exercises").Click();
        Button(page, title).Click();
        return page;
    }

    private static Task Type(IRenderedComponent<Home> page, string text) =>
        page.InvokeAsync(() => page.FindComponent<CodeEditor>().Instance.OnTextChanged(text));

    private static string Results(IRenderedComponent<Home> page) => page.Find(".check-results").TextContent;

    [Fact]
    public void Lesson_OfAnExample_HasNoCheck()
    {
        var page = Open(CodeExamples.All[0].Title);

        Assert.DoesNotContain(page.FindAll("button"), b => b.TextContent.Trim() == CheckLabel);
    }

    [Fact]
    public void Lesson_OfAnExercise_ShowsNoResultsBeforeAsking()
    {
        var page = Open(EvenOrOdd.Title);

        Button(page, CheckLabel);
        Assert.Empty(page.FindAll(".check-results li"));
    }

    [Fact]
    public async Task Check_ACorrectSolution_SaysEveryCheckPassed()
    {
        var page = Open(EvenOrOdd.Title);
        await Type(page, EvenOrOdd.Solution);

        Button(page, CheckLabel).Click();

        Assert.Contains("All 4 checks passed.", Results(page));
        Assert.Equal(4, page.FindAll(".check-results li").Count);
        Assert.Empty(page.FindAll(".check-results pre"));
    }

    [Fact]
    public void Check_TheUnfinishedStarter_ShowsInputExpectedAndActualOutput()
    {
        var page = Open(EvenOrOdd.Title);

        Button(page, CheckLabel).Click();

        Assert.Contains("0 of 4 checks passed.", Results(page));
        var first = page.FindAll(".check-results li")[0];
        Assert.Contains("Check 1: not passed", first.TextContent);
        Assert.Contains("Typed: 7", first.TextContent);
        Assert.Equal(["Enter a number:\nodd\n", "Enter a number:\n"],
            first.QuerySelectorAll("pre").Select(pre => pre.TextContent));
    }

    /// <summary>Several failures must not push the code far down the page.</summary>
    [Fact]
    public void Check_SeveralFailures_OpensOnlyTheFirst()
    {
        var page = Open(EvenOrOdd.Title);

        Button(page, CheckLabel).Click();

        Assert.Equal([true, false, false, false],
            page.FindAll(".check-results li details").Select(details => details.HasAttribute("open")));
    }

    [Fact]
    public async Task Check_AProgramWithMistakes_ListsThemWithTheirLines()
    {
        var page = Open(EvenOrOdd.Title);
        await Type(page, "public class Main {\n    public static void main(String[] args) {\n        x = 1;\n    }\n}");

        Button(page, CheckLabel).Click();

        Assert.Contains("was not run", Results(page));
        Assert.Contains("Line 3:", Results(page));
    }

    [Fact]
    public void Check_AnEndlessLoop_SaysWhyTheRunStopped()
    {
        var page = Open("Fix the endless loop");

        Button(page, CheckLabel).Click();

        Assert.Contains("loop", page.FindAll(".check-results li .stopped")[0].TextContent);
    }

    [Fact]
    public async Task Edit_AfterACheck_RemovesTheOldResults()
    {
        var page = Open(EvenOrOdd.Title);
        Button(page, CheckLabel).Click();

        await Type(page, EvenOrOdd.Solution);

        Assert.Empty(page.FindAll(".check-results li"));
    }

    [Fact]
    public void Check_DoesNotDisturbTheStepsBeingShown()
    {
        var page = Open(EvenOrOdd.Title);
        var controller = Services.GetRequiredService<WorkspaceController>();
        page.InvokeAsync(() =>
        {
            controller.Next();
            controller.Next();
        });
        var before = controller.View.StepNumber;

        Button(page, CheckLabel).Click();

        Assert.Equal(before, controller.View.StepNumber);
        Assert.True(controller.CanStepBack);
    }

    [Fact]
    public void Choose_AnotherExercise_StartsWithoutResults()
    {
        var page = Open(EvenOrOdd.Title);
        Button(page, CheckLabel).Click();

        Button(page, "Examples and exercises").Click();
        Button(page, "Add up to n").Click();

        Assert.Empty(page.FindAll(".check-results li"));
    }
}
