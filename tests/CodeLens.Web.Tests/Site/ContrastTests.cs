using System.Globalization;
using System.Text.RegularExpressions;

namespace CodeLens.Web.Tests.Site;

/// <summary>Measures the colours of both themes in app.css against WCAG 2.1 level AA.</summary>
public sealed partial class ContrastTests
{
    private const double Text = 4.5;
    private const double Control = 3.0;

    private static readonly string Css = SiteFiles.Read("wwwroot/css/app.css");

    private readonly record struct Colour(double Red, double Green, double Blue, double Alpha)
    {
        /// <summary>The colour seen when this one is painted over an opaque one.</summary>
        public Colour Over(Colour below) => new(
            (Red * Alpha) + (below.Red * (1 - Alpha)),
            (Green * Alpha) + (below.Green * (1 - Alpha)),
            (Blue * Alpha) + (below.Blue * (1 - Alpha)),
            1);

        public double Luminance => (0.2126 * Linear(Red)) + (0.7152 * Linear(Green)) + (0.0722 * Linear(Blue));

        private static double Linear(double channel)
        {
            var value = channel / 255;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
    }

    [GeneratedRegex(@"--([\w-]+):\s*#([0-9a-fA-F]{6});")]
    private static partial Regex HexVariable();

    [GeneratedRegex(@"--([\w-]+):\s*rgb\((\d+) (\d+) (\d+) / ([\d.]+)\);")]
    private static partial Regex TranslucentVariable();

    /// <summary>The rule that gives one theme its colours.</summary>
    private static string Rule(string theme)
    {
        var selector = theme == "dark" ? ":root {" : ":root[data-theme=\"light\"] {";
        var start = Css.IndexOf(selector, StringComparison.Ordinal);
        Assert.True(start >= 0, $"app.css has no rule {selector}");
        return Css[start..Css.IndexOf('}', start)];
    }

    private static Colour Named(string theme, string name)
    {
        var rule = Rule(theme);
        var hex = HexVariable().Matches(rule).SingleOrDefault(match => match.Groups[1].Value == name);
        if (hex is not null)
        {
            var value = int.Parse(hex.Groups[2].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Colour(value >> 16, (value >> 8) & 255, value & 255, 1);
        }

        var soft = TranslucentVariable().Matches(rule).SingleOrDefault(match => match.Groups[1].Value == name);
        Assert.True(soft is not null, $"--{name} is not defined for the {theme} theme.");
        double Number(int group) => double.Parse(soft.Groups[group].Value, CultureInfo.InvariantCulture);
        return new Colour(Number(2), Number(3), Number(4), Number(5));
    }

    private static double Ratio(Colour first, Colour second)
    {
        var (light, dark) = (Math.Max(first.Luminance, second.Luminance), Math.Min(first.Luminance, second.Luminance));
        return (light + 0.05) / (dark + 0.05);
    }

    private static void AssertRatio(string theme, string foreground, Colour background, string where,
        double required)
    {
        var ratio = Ratio(Named(theme, foreground), background);
        Assert.True(ratio >= required, string.Create(CultureInfo.InvariantCulture,
            $"{theme}: --{foreground} on {where} is {ratio:0.00}:1, needs {required}:1."));
    }

    private static readonly string[] Themes = ["dark", "light"];

    private static readonly string[] TextColours =
    [
        "text", "text-muted", "accent", "lens", "error",
        "syntax-keyword", "syntax-type", "syntax-builtin", "syntax-string", "syntax-number"
    ];

    public static TheoryData<string, string> EveryText => Pairs(TextColours);

    public static TheoryData<string, string> Fills => Pairs(["accent", "error"]);

    public static TheoryData<string, string> Backgrounds => Pairs(["bg", "surface"]);

    private static TheoryData<string, string> Pairs(string[] names)
    {
        var data = new TheoryData<string, string>();
        foreach (var theme in Themes)
        {
            foreach (var name in names)
            {
                data.Add(theme, name);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EveryText))]
    public void TextColour_OnEveryBackground_IsReadable(string theme, string name)
    {
        AssertRatio(theme, name, Named(theme, "bg"), "bg", Text);
        AssertRatio(theme, name, Named(theme, "surface"), "surface", Text);

        // Code and values also sit on the highlight of the current line, a change or a selection.
        foreach (var highlight in new[] { "lens-soft", "error-soft", "selection" })
        {
            AssertRatio(theme, name, Named(theme, highlight).Over(Named(theme, "surface")), highlight, Text);
        }
    }

    /// <summary>A filled button or bar writes in the background colour.</summary>
    [Theory]
    [MemberData(nameof(Fills))]
    public void BackgroundText_OnAFilledColour_IsReadable(string theme, string fill)
    {
        AssertRatio(theme, "bg", Named(theme, fill), fill, Text);
    }

    [Theory]
    [MemberData(nameof(Backgrounds))]
    public void InputBorder_CanBeSeen(string theme, string background)
    {
        AssertRatio(theme, "control-border", Named(theme, background), background, Control);
    }
}
