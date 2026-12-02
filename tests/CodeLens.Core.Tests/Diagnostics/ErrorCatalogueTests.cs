using System.Reflection;
using System.Text;
using CodeLens.Core.Diagnostics;

namespace CodeLens.Core.Tests.Diagnostics;

public sealed class ErrorCatalogueTests
{
    public static TheoryData<string> Names => new(ErrorCatalogue.Entries.Select(entry => entry.Name));

    private static CatalogueEntry Entry(string name) => ErrorCatalogue.Entries.Single(entry => entry.Name == name);

    [Theory]
    [MemberData(nameof(Names))]
    public void Mistake_IsReportedOnceWithUsefulAdvice(string name)
    {
        var entry = Entry(name);

        var diagnostic = Assert.Single(entry.Produce());

        Assert.Equal(entry.Code, diagnostic.Code);
        Assert.NotNull(diagnostic.Suggestion);
        Assert.Contains(entry.Advice, diagnostic.Suggestion);
        Assert.DoesNotMatch(@"\b[Aa] int\b", $"{diagnostic.Message} {diagnostic.Suggestion}");
    }

    [Fact]
    public void EveryCode_HasAnExample()
    {
        var codes = typeof(DiagnosticCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => (string)field.GetRawConstantValue()!);

        Assert.Empty(codes.Except(ErrorCatalogue.Entries.Select(entry => entry.Code)));
    }

    /// <summary>Set CODELENS_WRITE_CATALOGUE=1 to rewrite the document after a message changes.</summary>
    [Fact]
    public void Document_ShowsWhatTheEngineSays()
    {
        var path = Path.Combine(RepositoryRoot(), "docs", "ERROR_CATALOGUE.md");
        var expected = Render();

        if (Environment.GetEnvironmentVariable("CODELENS_WRITE_CATALOGUE") == "1")
        {
            File.WriteAllText(path, expected);
        }

        Assert.True(File.Exists(path), "docs/ERROR_CATALOGUE.md is missing.");
        Assert.Equal(expected, File.ReadAllText(path).Replace("\r\n", "\n"));
    }

    private static string Render()
    {
        var text = new StringBuilder();
        text.Append("# Error catalogue\n\n");
        text.Append("Every kind of problem CodeLens reports, with what it says. This file is written by\n");
        text.Append("`ErrorCatalogueTests` from real runs of the engine; do not edit it by hand.\n\n");
        text.Append("CL1xxx reading characters · CL2xxx grammar · CL3xxx names and types · CL4xxx while running\n");

        foreach (var entry in ErrorCatalogue.Entries)
        {
            var diagnostic = entry.Produce()[0];
            text.Append($"\n## {diagnostic.Code}: {entry.Name}\n\n");
            text.Append("```\n").Append(Shorten(entry.Source)).Append("\n```\n\n");
            if (entry.Input is not null)
            {
                text.Append($"Typed: `{entry.Input}`\n\n");
            }

            text.Append($"- Message: {Shorten(diagnostic.Message)}\n");
            text.Append($"- Suggestion: {diagnostic.Suggestion}\n");
        }

        return text.ToString();
    }

    /// <summary>The examples for length limits are thousands of characters long.</summary>
    private static string Shorten(string text) =>
        text.Length <= 160 ? text : $"{text[..60]} ... ({text.Length} characters)";

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "CodeLens.slnx")))
        {
            folder = folder.Parent;
        }

        Assert.NotNull(folder);
        return folder.FullName;
    }
}
