using System.Globalization;
using System.Text.RegularExpressions;

namespace CodeLens.Web.Tests.Site;

/// <summary>Measures the colours in app.css against WCAG 2.1 level AA.</summary>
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

    private static Colour Named(string name)
    {
        var hex = HexVariable().Matches(Css).SingleOrDefault(match => match.Groups[1].Value == name);
        if (hex is not null)
        {
            var value = int.Parse(hex.Groups[2].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Colour(value >> 16, (value >> 8) & 255, value & 255, 1);
        }

        var soft = TranslucentVariable().Matches(Css).SingleOrDefault(match => match.Groups[1].Value == name);
        Assert.True(soft is not null, $"--{name} is not defined in app.css.");
        double Number(int group) => double.Parse(soft.Groups[group].Value, CultureInfo.InvariantCulture);
        return new Colour(Number(2), Number(3), Number(4), Number(5));
    }

    private static double Ratio(Colour first, Colour second)
    {
        var (light, dark) = (Math.Max(first.Luminance, second.Luminance), Math.Min(first.Luminance, second.Luminance));
        return (light + 0.05) / (dark + 0.05);
    }

    private static void AssertRatio(string foreground, Colour background, string where, double required)
    {
        var ratio = Ratio(Named(foreground), background);
        Assert.True(ratio >= required,
            string.Create(CultureInfo.InvariantCulture, $"--{foreground} on {where} is {ratio:0.00}:1, needs {required}:1."));
    }

    [Theory]
    [InlineData("text")]
    [InlineData("text-muted")]
    [InlineData("accent")]
    [InlineData("lens")]
    [InlineData("error")]
    [InlineData("syntax-keyword")]
    [InlineData("syntax-type")]
    [InlineData("syntax-builtin")]
    [InlineData("syntax-string")]
    [InlineData("syntax-number")]
    public void TextColour_OnEveryBackground_IsReadable(string name)
    {
        AssertRatio(name, Named("bg"), "bg", Text);
        AssertRatio(name, Named("surface"), "surface", Text);

        // Code and values also sit on the highlight of the current line, a change or a selection.
        foreach (var highlight in new[] { "lens-soft", "error-soft", "selection" })
        {
            AssertRatio(name, Named(highlight).Over(Named("surface")), highlight, Text);
        }
    }

    [Theory]
    [InlineData("accent")]
    [InlineData("error")]
    public void DarkText_OnAFilledColour_IsReadable(string fill)
    {
        AssertRatio("bg", Named(fill), fill, Text);
    }

    [Theory]
    [InlineData("bg")]
    [InlineData("surface")]
    public void InputBorder_CanBeSeen(string background)
    {
        AssertRatio("control-border", Named(background), background, Control);
    }
}
