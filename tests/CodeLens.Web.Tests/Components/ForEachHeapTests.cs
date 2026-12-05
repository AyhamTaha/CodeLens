using Bunit;
using CodeLens.Web.Components;
using CodeLens.Web.Models;

namespace CodeLens.Web.Tests.Components;

/// <summary>How the heap names an array that only a loop still holds.</summary>
public sealed class ForEachHeapTests : BunitContext
{
    private static ArrayView Array(IReadOnlyList<string> users) =>
        new("#1", "int", users, [new ArrayCellView("5")]) { HeldByLoop = true };

    private string UsersLine(ArrayView array) => Render<HeapPanel>(parameters => parameters
        .Add(panel => panel.Arrays, [array])).Find(".users").TextContent.Trim();

    [Fact]
    public void Render_AnArrayOnlyALoopHolds_SaysSo() =>
        Assert.Equal("held by a for-each loop that is going through it", UsersLine(Array([])));

    [Fact]
    public void Render_ALoopedArrayWithAVariable_NamesTheVariable() =>
        Assert.Equal("used by numbers", UsersLine(Array(["numbers"])));
}
