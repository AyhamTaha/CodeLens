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
        var variables = Variables("int a = 2;\nString s = \"hi\";\ndouble d;\nboolean b = true;", 4);

        Assert.Equal(["a", "s", "d", "b"], variables.Select(v => v.Name));
        Assert.Equal(["int", "String", "double", "boolean"], variables.Select(v => v.Type));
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
        var variables = Variables("int a = 1;\nint b = 2;\nSystem.out.println(a);", 3);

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

        Assert.Equal(["main", "for loop", "if block"], scopes.Select(s => s.Name));
        Assert.Equal(["a", "i", "b"], scopes.SelectMany(s => s.Variables).Select(v => v.Name));
    }

    [Theory]
    [InlineData("if (false) { } else { int x = 1; }", 2, "else block")]
    [InlineData("while (true) { int x = 1; }", 2, "while body")]
    [InlineData("for (;;) { int x = 1; }", 2, "for body")]
    [InlineData("do { int x = 1; } while (true);", 1, "do body")]
    public void Build_ScopeNames_DescribeTheBlock(string source, int steps, string name)
    {
        var scopes = WorkspaceViewBuilder.Build(TestRuns.After(source, steps), [], isRunning: false).Scopes;

        Assert.Equal(name, Assert.Single(scopes).Name);
    }

    private static WorkspaceView View(string source, int steps) =>
        WorkspaceViewBuilder.Build(TestRuns.After(source, steps), [], isRunning: false);

    [Fact]
    public void Build_Arrays_HaveOnePanelEntryEachWithFormattedCells()
    {
        var view = View("int[] a = { 1, 2 };\nString[] s = { \"x\" };\nint n = 0;", 3);

        Assert.Equal(["a", "s"], view.Arrays.Select(array => array.Name));
        Assert.Equal(["int", "String"], view.Arrays.Select(array => array.ElementType));
        Assert.Equal([new ArrayCellView("1"), new ArrayCellView("2")], view.Arrays[0].Cells);
        Assert.Equal("\"x\"", view.Arrays[1].Cells[0].Value);
    }

    [Fact]
    public void Build_ElementWrite_MarksThatCellAndNotesItInMemory()
    {
        var view = View("int[] a = { 4, 4 };\na[1] = 9;", 2);

        Assert.Equal([new ArrayCellView("4"), new ArrayCellView("9", PreviousValue: "4")], view.Arrays[0].Cells);
        var row = Assert.Single(Assert.Single(view.Scopes).Variables);
        Assert.Equal(("int[]", "{ 4, 9 }", "element 1 changed"), (row.Type, row.Value, row.ChangeNote));
    }

    [Fact]
    public void Build_ElementsRead_AreMarkedButAWriteWins()
    {
        var view = View("int[] a = { 1, 2, 3 };\na[0] += a[2];", 2);

        Assert.Equal(
            [new ArrayCellView("4", PreviousValue: "1"), new ArrayCellView("2"), new ArrayCellView("3", WasRead: true)],
            view.Arrays[0].Cells);
    }

    [Fact]
    public void Build_NewArray_IsNotedAsNewWithoutMarkedCells()
    {
        var view = View("int[] a = new int[2];", 1);

        Assert.Equal("new", view.Scopes[0].Variables[0].ChangeNote);
        Assert.All(view.Arrays[0].Cells, cell => Assert.Null(cell.PreviousValue));
    }

    [Fact]
    public void Build_LongArray_IsShortenedInMemoryButNotInThePanel()
    {
        var view = View("int[] a = new int[50];", 1);

        Assert.Equal("{ 0, 0, 0, 0, 0, 0, 0, 0, ... }", view.Scopes[0].Variables[0].Value);
        Assert.Equal(50, view.Arrays[0].Cells.Count);
    }

    [Fact]
    public void Build_LongTextElement_IsShortenedInItsCell()
    {
        var view = View($"String[] s = {{ \"{new string('x', 100)}\" }};", 1);

        Assert.Equal($"\"{new string('x', 24)}...\"", view.Arrays[0].Cells[0].Value);
    }

    [Fact]
    public void Build_StringWithSpecialCharacters_IsEscaped()
    {
        var variable = Assert.Single(Variables("""String s = "a\n\"b\"\\";""", 1));

        Assert.Equal("""
            "a\n\"b\"\\"
            """, variable.Value);
    }
}
