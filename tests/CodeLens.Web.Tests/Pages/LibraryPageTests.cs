using AngleSharp.Dom;
using Bunit;
using CodeLens.Core.Execution;
using CodeLens.Web.Components;
using CodeLens.Web.Library;
using CodeLens.Web.Pages;
using CodeLens.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CodeLens.Web.Tests.Pages;

/// <summary>Choosing examples and exercises, and the guide page.</summary>
public sealed class LibraryPageTests : BunitContext
{
    public LibraryPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(ExecutionLimits.Default);
        Services.AddSingleton(RunSettings.Default);
        Services.AddScoped<WorkspaceController>();
    }

    private static IElement Button(IRenderedComponent<Home> page, string label) =>
        page.FindAll("button").Single(b => b.TextContent.Trim() == label);

    private static void Choose(IRenderedComponent<Home> page, string title)
    {
        Button(page, "Examples and exercises").Click();
        Button(page, title).Click();
    }

    private static string EditorText(IRenderedComponent<Home> page) =>
        page.FindComponent<CodeEditor>().Instance.Text;

    private static Task Type(IRenderedComponent<Home> page, string text) =>
        page.InvokeAsync(() => page.FindComponent<CodeEditor>().Instance.OnTextChanged(text));

    [Fact]
    public void Choose_AnExample_LoadsItsCodeAndExplainsTheConcept()
    {
        var page = Render<Home>();
        var example = CodeExamples.All[0];

        Choose(page, example.Title);

        Assert.Equal(example.Source, EditorText(page));
        Assert.Contains(example.Concept, page.Find(".lesson").TextContent);
        Assert.Equal("false", Button(page, "Examples and exercises").GetAttribute("aria-expanded"));
    }

    [Fact]
    public async Task Choose_AfterTyping_AsksBeforeReplacingTheCode()
    {
        var page = Render<Home>();
        await Type(page, "int mine = 1;");
        var example = CodeExamples.All[0];

        Choose(page, example.Title);

        Assert.Equal("int mine = 1;", EditorText(page));

        Button(page, "Keep my code").Click();

        Assert.Equal("int mine = 1;", EditorText(page));
        Assert.Empty(page.FindAll(".lesson"));

        Button(page, example.Title).Click();
        Button(page, "Replace my code").Click();

        Assert.Equal(example.Source, EditorText(page));
    }

    [Fact]
    public void Choose_AnExercise_ShowsTheTaskAndKeepsTheSolutionClosed()
    {
        var page = Render<Home>();
        var exercise = Exercises.All[0];

        Choose(page, exercise.Title);

        var lesson = page.Find(".lesson");
        Assert.Contains(exercise.Task, lesson.TextContent);
        Assert.All(page.FindAll(".lesson-body details"), details => Assert.False(details.HasAttribute("open")));
        Assert.Equal(exercise.Source, EditorText(page));
    }

    [Fact]
    public void Close_TheLesson_LeavesTheCode()
    {
        var page = Render<Home>();
        Choose(page, CodeExamples.All[0].Title);

        Button(page, "Close").Click();

        Assert.Empty(page.FindAll(".lesson"));
        Assert.Equal(CodeExamples.All[0].Source, EditorText(page));
    }

    [Fact]
    public void Guide_ShowsEverySectionAndTheLimits()
    {
        var page = Render<Guide>();

        var headings = page.FindAll("h2").Select(h => h.TextContent).ToList();
        Assert.All(GuideContent.Sections, section => Assert.Contains(section.Title, headings));
        Assert.Contains("5,000", page.Markup);
        Assert.Contains("1,000,000", page.Markup);
    }
}
