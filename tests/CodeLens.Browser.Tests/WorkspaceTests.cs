using CodeLens.Core.Tests.Java;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace CodeLens.Browser.Tests;

/// <summary>The published application in a real browser: running, stepping and input.</summary>
[Collection(SiteCollection.Name)]
public sealed class WorkspaceTests(PublishedSite site)
{
    [BrowserFact]
    public async Task Open_LoadsUnderTheSecurityPolicyWithoutErrors()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);

        await Expect(workspace.Status).ToContainTextAsync("Not started");
        await Expect(workspace.Editor).ToContainTextAsync("scores");
        Assert.Empty(workspace.Problems);
    }

    // The editor scrolls to a marked line later, when the browser measures the page. A shorter
    // program may have replaced the text by then.
    [BrowserFact]
    public async Task Editor_TextShortenedBeforeAMarkedLineIsRevealed_ReportsNoError()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);

        await workspace.Page.EvaluateAsync(
            """
            async () => {
                const bundle = await import(new URL("js/editor.bundle.js", document.baseURI).href);
                const host = document.body.appendChild(document.createElement("div"));
                const editor = bundle.createEditor(host, { text: "a\n".repeat(20), readOnly: false, label: "t" }, {});
                editor.setMarkedLines(15, null);
                editor.setText("b");
                await new Promise(done => setTimeout(done, 500));
                editor.destroy();
                host.remove();
            }
            """);

        Assert.Empty(workspace.Problems);
    }

    [BrowserFact]
    public async Task Reload_AfterTypingInAnExercise_KeepsTheCodeAndTheTask()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);
        await workspace.Button("Examples and exercises").ClickAsync();
        await workspace.Button("Even or odd").ClickAsync();
        await workspace.WriteAsync(JavaSource.Program("int kept = 42;"));
        await Expect(workspace.Page.Locator(".saved-note")).ToContainTextAsync("saved in this browser");

        await workspace.Page.ReloadAsync();

        await Expect(workspace.Editor).ToContainTextAsync("int kept = 42;", new() { Timeout = 60_000 });
        await Expect(workspace.Page.Locator("#lesson-title")).ToContainTextAsync("Even or odd");
        Assert.Empty(workspace.Problems);
    }

    [BrowserFact]
    public async Task Reload_AfterSolvingAChallenge_KeepsTheMarkUntilItIsCleared()
    {
        const string title = "Sum of the even numbers";
        const string solution = "int n = input.nextInt(); int sum = 0; " +
            "for (int i = 2; i <= n; i += 2) { sum += i; } System.out.println(sum);";
        await using var workspace = await WorkspacePage.OpenAsync(site);
        var list = workspace.Page.Locator("#library-list");
        await workspace.Button("Examples and exercises").ClickAsync();
        await list.GetByRole(AriaRole.Button, new() { Name = title }).ClickAsync();
        await workspace.WriteAsync(JavaSource.WithInput(solution));
        await workspace.Button("Check my solution").ClickAsync();
        await Expect(workspace.Page.Locator(".check-results")).ToContainTextAsync("All 5 checks passed.",
            new() { Timeout = 30_000 });

        await workspace.Page.ReloadAsync();
        await workspace.Editor.WaitForAsync(new() { Timeout = 60_000 });
        await workspace.Button("Examples and exercises").ClickAsync();
        await Expect(list).ToContainTextAsync("1 of 12 solved", new() { Timeout = 30_000 });
        await Expect(list.GetByRole(AriaRole.Button, new() { Name = title })).ToContainTextAsync("Solved");

        await workspace.Button("Clear progress").ClickAsync();
        await workspace.Button("Yes, clear it").ClickAsync();
        await workspace.Page.ReloadAsync();
        await workspace.Editor.WaitForAsync(new() { Timeout = 60_000 });
        await workspace.Button("Examples and exercises").ClickAsync();

        await Expect(list).ToContainTextAsync("0 of 12 solved");
        Assert.Empty(workspace.Problems);
    }

    [BrowserFact]
    public async Task Policy_InlineScript_IsBlocked()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);

        var ran = await workspace.Page.EvaluateAsync<bool>(
            """
            async () => {
                const script = document.createElement('script');
                script.textContent = 'window.injected = true';
                document.body.appendChild(script);
                await new Promise(done => setTimeout(done, 200));
                return window.injected === true;
            }
            """);

        Assert.False(ran);
        Assert.Contains(workspace.Problems, problem => problem.Contains("Content Security Policy"));
    }

    [BrowserFact]
    public async Task Run_SampleProgram_FinishesAndPrints()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);
        await workspace.Page.GetByLabel("Speed").SelectOptionAsync("Fast");

        await workspace.Button("Run").ClickAsync();

        await Expect(workspace.Status).ToContainTextAsync("Finished", new() { Timeout = 30_000 });
        await Expect(workspace.Output).ToContainTextAsync("Total: 20");
        Assert.Empty(workspace.Problems);
    }

    [BrowserFact]
    public async Task Run_StoringTooMuchText_StopsAtTheLimit()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);
        var elements = string.Join(", ", Enumerable.Range(0, 100).Select(n => $"s + {n}"));
        await workspace.WriteAsync(
            JavaSource.Program(
                $"String s = \"0123456789\";\nfor (int i = 0; i < 6; i++) {{\n    s += s;\n}}\nwhile (true) {{\n    String[] a = {{ {elements} }};\n}}"));
        await workspace.Page.GetByLabel("Speed").SelectOptionAsync("Fast");

        await workspace.Button("Run").ClickAsync();

        await Expect(workspace.Status).ToContainTextAsync("Runtime error", new() { Timeout = 60_000 });
        await Expect(workspace.Page.Locator(".problems")).ToContainTextAsync("more than 1,000,000 characters of text");
        Assert.Empty(workspace.Problems);
    }

    [BrowserFact]
    public async Task Run_ARecursionKeepingManyArrays_DrawsOnlySomeOfThem()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);
        await workspace.WriteAsync("""
            public class Main {
                public static void main(String[] args) {
                    fill(20);
                    System.out.println("done");
                }
                static void fill(int n) {
                    int[] a = new int[100];
                    if (n > 0) {
                        fill(n - 1);
                    }
                }
            }
            """);
        await workspace.Page.GetByLabel("Speed").SelectOptionAsync("Fast");

        await workspace.Button("Run").ClickAsync();

        // Seen while the calls are deepest; the run then returns and the arrays are let go.
        await Expect(workspace.Page.GetByText("more arrays are in use but not drawn"))
            .ToBeVisibleAsync(new() { Timeout = 60_000 });
        await Expect(workspace.Output).ToContainTextAsync("done", new() { Timeout = 60_000 });
        Assert.Empty(workspace.Problems);
    }

    [BrowserFact]
    public async Task Previous_AfterAChange_RestoresMemory()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);
        await workspace.WriteAsync(JavaSource.Program("int x = 1;\nx = 5;\nSystem.out.println(x);"));

        await workspace.NextAsync(3);
        await Expect(workspace.Variable("x")).ToContainTextAsync("5");

        await workspace.Button("Previous").ClickAsync();

        await Expect(workspace.Variable("x").Locator(".value")).ToHaveTextAsync("1");
    }

    [BrowserFact]
    public async Task Input_RejectedThenAccepted_ContinuesTheProgram()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);
        await workspace.WriteAsync(JavaSource.WithInput("int n = input.nextInt();\nSystem.out.println(n * 2);"));
        await workspace.NextAsync(3);
        var box = workspace.Page.Locator("#program-input");
        await Expect(box).ToBeFocusedAsync();

        await box.FillAsync("   ");
        await box.PressAsync("Enter");
        await Expect(workspace.Page.Locator("#program-input-error")).ToContainTextAsync("keeps waiting");

        await box.FillAsync("21");
        await box.PressAsync("Enter");
        await workspace.NextAsync(1);

        await Expect(workspace.Output).ToContainTextAsync("42");
        await Expect(workspace.Status).ToContainTextAsync("Finished");
        Assert.Empty(workspace.Problems);
    }

    [BrowserFact]
    public async Task Next_ProgramWithAMistake_ListsItWithAdvice()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);
        await workspace.WriteAsync(JavaSource.Program("string s = \"a\";"));

        await workspace.NextAsync(1);

        await Expect(workspace.Page.Locator(".problems")).ToContainTextAsync("Write String.");
    }

    [BrowserFact]
    public async Task Keys_InTheEditor_ControlTheProgramWithoutTypingInIt()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);
        await workspace.WriteAsync(JavaSource.Program("int a = 1;\nint b = 2;\nint c = 3;"));
        var keyboard = workspace.Page.Keyboard;

        await keyboard.PressAsync("F10");
        await keyboard.PressAsync("F10");
        await keyboard.PressAsync("F10");
        await Expect(workspace.Status).ToContainTextAsync("Step 2");

        await keyboard.PressAsync("F9");
        await Expect(workspace.Status).ToContainTextAsync("Step 1");

        await keyboard.PressAsync("Control+Enter");
        await Expect(workspace.Status).ToContainTextAsync("Finished", new() { Timeout = 30_000 });
        await Expect(workspace.Page.Locator(".cm-line")).ToHaveCountAsync(4);
    }

    [BrowserFact]
    public async Task Keys_EscapeThenTab_LeavesTheEditor()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);
        await workspace.Editor.ClickAsync();

        await workspace.Page.Keyboard.PressAsync("Escape");
        await workspace.Page.Keyboard.PressAsync("Tab");

        await Expect(workspace.Editor).Not.ToBeFocusedAsync();
    }

    [BrowserFact]
    public async Task LongProgram_CurrentLine_IsScrolledIntoTheEditor()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);
        await workspace.WriteAsync(
            JavaSource.Program("int a = 1;" + new string('\n', 60) + "a = 2;\nSystem.out.println(a);"));

        await workspace.NextAsync(2);

        await Expect(workspace.Page.Locator(".cm-line-current")).ToHaveTextAsync("a = 2;");
        await Expect(workspace.Page.Locator(".cm-line-current")).ToBeInViewportAsync();
        var scrolled = await workspace.Page.Locator(".cm-scroller").EvaluateAsync<double>("box => box.scrollTop");
        Assert.True(scrolled > 0, "The editor did not scroll.");
    }

    [BrowserFact]
    public async Task NarrowScreen_Stepping_DoesNotMoveThePageOrWidenIt()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site, width: 375, height: 812);
        await workspace.NextAsync(5);
        await workspace.Page.EvaluateAsync(
            "() => { document.querySelector('#memory-title').scrollIntoView(); scrollBy(0, -170); }");
        var before = await ScrollAsync(workspace.Page);

        for (var i = 0; i < 6; i++)
        {
            await workspace.Page.Keyboard.PressAsync("F10");
        }

        await Expect(workspace.Status).ToContainTextAsync("Step 10");
        Assert.Equal(before, await ScrollAsync(workspace.Page), tolerance: 1);
        await Expect(workspace.Button("Next step")).ToBeInViewportAsync();
        Assert.Equal(375, await workspace.Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth"));
    }

    [BrowserFact]
    public async Task NarrowScreen_VeryLongNamesAndText_DoNotWidenThePage()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site, width: 375, height: 812);
        var name = new string('n', 64);
        var text = new string('t', 300);

        await workspace.WriteAsync(JavaSource.Program($"System.out.println({name});"));
        await workspace.NextAsync(1);
        await Expect(workspace.Page.Locator(".problems")).ToBeVisibleAsync();
        Assert.Equal(375, await WidthAsync(workspace.Page));

        await workspace.WriteAsync(
            JavaSource.Program($"String {name} = \"{text}\";\nString[] a = {{ {name} }};\nSystem.out.println({name});"));
        await workspace.NextAsync(4);
        await Expect(workspace.Status).ToContainTextAsync("Finished");
        Assert.Equal(375, await WidthAsync(workspace.Page));
    }

    [BrowserFact]
    public async Task Theme_Switched_IsKeptAfterAReload()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site);
        var before = await BackgroundAsync(workspace.Page);

        await workspace.Page.GetByRole(AriaRole.Button, new() { NameRegex = new("^(Light|Dark) theme$") })
            .ClickAsync();
        var switched = await BackgroundAsync(workspace.Page);
        await workspace.Page.ReloadAsync();
        await workspace.Editor.WaitForAsync(new() { Timeout = 60_000 });

        Assert.NotEqual(before, switched);
        Assert.Equal(switched, await BackgroundAsync(workspace.Page));
        Assert.Empty(workspace.Problems);
    }

    [BrowserFact]
    public async Task Desktop_AfterAStep_ExplanationAndMemoryAreBothInView()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site, width: 1366, height: 768);

        await workspace.NextAsync(5);

        await Expect(workspace.Explanation).ToBeInViewportAsync(new() { Ratio = 1 });
        await Expect(workspace.Page.Locator("#memory-title")).ToBeInViewportAsync();
        await Expect(workspace.Page.Locator(".cm-line-current")).ToBeInViewportAsync();
    }

    private static Task<string> BackgroundAsync(IPage page) =>
        page.EvaluateAsync<string>("() => getComputedStyle(document.body).backgroundColor");

    private static Task<int> WidthAsync(IPage page) =>
        page.EvaluateAsync<int>("() => document.documentElement.scrollWidth");

    [BrowserFact]
    public async Task Guide_VisitedDirectlyAndBack_ShowsBothPages()
    {
        await using var workspace = await WorkspacePage.OpenAsync(site, path: "guide");
        var heading = workspace.Page.GetByRole(AriaRole.Heading, new() { Name = "Language guide" });
        await Expect(heading).ToBeVisibleAsync(new() { Timeout = 60_000 });

        await workspace.Page.GetByRole(AriaRole.Link, new() { Name = "Back to the workspace" }).ClickAsync();

        await Expect(workspace.Editor).ToBeVisibleAsync();
        Assert.Empty(workspace.Problems);
    }

    private static Task<double> ScrollAsync(IPage page) => page.EvaluateAsync<double>("() => window.scrollY");
}
