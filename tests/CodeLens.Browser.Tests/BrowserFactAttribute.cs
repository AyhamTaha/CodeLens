namespace CodeLens.Browser.Tests;

/// <summary>
/// A test that needs Microsoft Edge and about a minute to publish the site, so it is skipped
/// unless asked for with the environment variable CODELENS_BROWSER_TESTS=1.
/// </summary>
internal sealed class BrowserFactAttribute : FactAttribute
{
    public const string Switch = "CODELENS_BROWSER_TESTS";

    public BrowserFactAttribute()
    {
        if (!Enabled)
        {
            Skip = $"Browser test. Set {Switch}=1 to run it.";
        }
    }

    public static bool Enabled => Environment.GetEnvironmentVariable(Switch) == "1";
}
