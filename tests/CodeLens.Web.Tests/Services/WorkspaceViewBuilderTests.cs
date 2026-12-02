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
    public void Build_NestedBlocks_NamesEachScopeAndHidesEmptyOnes()
    {
        var state = TestRuns.After("""
            int a = 1;
            for (int i = 0; i < 1; i++) {
                if (true) {
                    int b = 2;
                }
            }
            """, 5);

        var scopes = WorkspaceViewBuilder.Build(state, [], isRunning: false).Scopes;

        Assert.Equal(["Program", "for loop", "if block"], scopes.Select(s => s.Name));
        Assert.Equal(["a", "i", "b"], scopes.SelectMany(s => s.Variables).Select(v => v.Name));
    }

    [Theory]
    [InlineData("if (false) { } else { int x = 1; }", 2, "else block")]
    [InlineData("while (true) { int x = 1; }", 2, "while body")]
    [InlineData("for (;;) { int x = 1; }", 2, "for body")]
    public void Build_ScopeNames_DescribeTheBlock(string source, int steps, string name)
    {
        var scopes = WorkspaceViewBuilder.Build(TestRuns.After(source, steps), [], isRunning: false).Scopes;

        Assert.Equal(name, Assert.Single(scopes).Name);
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
