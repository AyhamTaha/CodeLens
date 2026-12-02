namespace CodeLens.Web.Tests.Site;

/// <summary>Reads the static files of the web project from the repository.</summary>
internal static class SiteFiles
{
    public static string Read(string relativePath)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "CodeLens.slnx")))
        {
            folder = folder.Parent;
        }

        Assert.NotNull(folder);
        return File.ReadAllText(Path.Combine(folder.FullName, "src", "CodeLens.Web", relativePath));
    }
}
