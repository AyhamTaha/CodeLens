using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace CodeLens.Web.Tests.Site;

public sealed class SecurityPolicyTests
{
    private static IDocument Page() => new HtmlParser().ParseDocument(SiteFiles.Read("wwwroot/index.html"));

    private static Dictionary<string, string> Policy()
    {
        var meta = Page().QuerySelector("meta[http-equiv='Content-Security-Policy']");
        Assert.NotNull(meta);
        return meta.GetAttribute("content")!
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(directive => directive.Split(' ', 2))
            .ToDictionary(parts => parts[0], parts => parts.Length > 1 ? parts[1] : string.Empty);
    }

    [Theory]
    [InlineData("default-src", "'self'")]
    // WebAssembly needs permission to compile; this does not allow eval of text.
    [InlineData("script-src", "'self' 'wasm-unsafe-eval'")]
    [InlineData("connect-src", "'self'")]
    [InlineData("img-src", "'self'")]
    [InlineData("object-src", "'none'")]
    [InlineData("base-uri", "'self'")]
    [InlineData("form-action", "'self'")]
    public void Policy_Directive_AllowsOnlyThis(string directive, string allowed)
    {
        Assert.Equal(allowed, Policy().GetValueOrDefault(directive));
    }

    /// <summary>The editor library creates style elements while running, so styles need the exception.</summary>
    [Fact]
    public void Policy_Styles_AreOwnFilesAndInlineStyles()
    {
        Assert.Equal("'self' 'unsafe-inline'", Policy().GetValueOrDefault("style-src"));
    }

    [Fact]
    public void Page_HasNoInlineScript()
    {
        var scripts = Page().QuerySelectorAll("script");

        Assert.NotEmpty(scripts);
        Assert.All(scripts, script =>
        {
            Assert.True(script.HasAttribute("src"), script.OuterHtml);
            Assert.Equal(string.Empty, script.TextContent.Trim());
        });
    }

    [Fact]
    public void Page_StatesThePolicyBeforeLoadingAnything()
    {
        var head = Page().Head!.Children.ToList();
        var policy = head.FindIndex(element => element.GetAttribute("http-equiv") == "Content-Security-Policy");
        var firstLoad = head.FindIndex(element => element.LocalName is "link" or "script");

        Assert.InRange(policy, 0, firstLoad - 1);
    }
}
