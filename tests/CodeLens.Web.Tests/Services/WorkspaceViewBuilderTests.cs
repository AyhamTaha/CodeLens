using CodeLens.Core.Execution;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

public sealed class WorkspaceViewBuilderTests
{
    private static VariableView[] Variables(string source, int steps) =>
        WorkspaceViewBuilder.Build(TestRuns.After(source, steps), [], isRunning: false)
            .Scopes.SelectMany(scope => scope.Variables).ToArray();

    [Fact]
    public void Build_Variables_KeepOrderTypeAndFormatting()
    {
        var variables = Variables("int a = 2;\nstring s = \"hi\";\ndouble d;\nbool b = true;", 4);

        Assert.Equal(["a", "s", "d", "b"], variables.Select(v => v.Name));
        Assert.Equal(["int", "string", "double", "bool"], variables.Select(v => v.Type));
        Assert.Equal(["2", "\"hi\"", null, "true"], variables.Select(v => v.Value));
    }

    [Theory]
    [InlineData("int a = 1;", 1, "new")]
    [InlineData("int a = 1;\na = 5;", 2, "changed, was 1")]
    [InlineData("int a;\na = 5;", 2, "first value")]
    [InlineData("int a = 1;\na = 1;", 2, "assigned, same value")]
    public void Build_LastWrittenVariable_HasANote(string source, int steps, string note)
    {
        Assert.Equal(note, Assert.Single(Variables(source, steps)).ChangeNote);
    }

    [Fact]
    public void Build_AfterOutput_NoVariableHasANote()
    {
        var variables = Variables("int a = 1;\nint b = 2;\nprint(a);", 3);

        Assert.All(variables, v => Assert.Null(v.ChangeNote));
    }

    [Fact]
    public void Build_StringWithSpecialCharacters_IsEscaped()
    {
        var variable = Assert.Single(Variables("""string s = "a\n\"b\"\\";""", 1));

        Assert.Equal("""
            "a\n\"b\"\\"
            """, variable.Value);
    }
}
