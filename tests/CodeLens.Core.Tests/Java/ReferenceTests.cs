using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Execution;
using static CodeLens.Core.Tests.Java.JavaRun;

namespace CodeLens.Core.Tests.Java;

/// <summary>
/// An array variable holds a reference, as in Java, section 4 of the specification. Expected output
/// was checked with JDK 21.
/// </summary>
public sealed class ReferenceTests
{
    [Fact]
    public void Run_SecondNameForAnArray_SeesTheSameElements() =>
        Assert.Equal("9 9\n", Output("int[] a = { 1 }; int[] b = a; b[0] = 9; System.out.println(a[0] + \" \" + b[0]);"));

    [Fact]
    public void Run_AssigningAnArray_ChangesWhichArrayIsMeant() =>
        Assert.Equal("3 2\n", Output(
            "int[] a = { 1, 2 }; int[] b = { 3 }; int[] old = a; a = b; System.out.println(a[0] + \" \" + old.length);"));

    [Fact]
    public void Run_NewArrayAssignedToAnExistingName_LeavesTheOtherNameAlone() =>
        Assert.Equal("3 1 7\n", Output(
            "int[] a = { 7 }; int[] b = a; a = new int[3]; System.out.println(a.length + \" \" + b.length + \" \" + b[0]);"));

    [Theory]
    [InlineData("int[] a = { 1 }; int[] b = a; System.out.println(a == b);", "true\n")]
    [InlineData("int[] a = { 1 }; int[] b = { 1 }; System.out.println(a == b);", "false\n")]
    [InlineData("int[] a = { 1 }; int[] b = { 1 }; System.out.println(a != b);", "true\n")]
    [InlineData("int[] a = new int[0]; System.out.println(a == a);", "true\n")]
    public void Run_EqualityOfArrays_AsksWhetherTheyAreTheSameArray(string body, string expected) =>
        Assert.Equal(expected, Output(body));

    [Fact]
    public void Run_ChoiceBetweenArrays_GivesAReference() =>
        Assert.Equal("5\n", Output(
            "int[] a = { 1 }; int[] b = { 2 }; int[] c = a[0] > 0 ? b : a; c[0] = 5; System.out.println(b[0]);"));

    [Fact]
    public void Step_SecondName_PointsAtTheSameObject()
    {
        var state = TestPrograms.Debug("int[] a = { 1 }; int[] b = a; int[] c = { 1 };").RunToEnd();

        var a = Assert.IsType<ArrayReference>(state.Find("a")!.Value);
        Assert.Equal(a, state.Find("b")!.Value);
        Assert.NotEqual(a, state.Find("c")!.Value);
        Assert.Equal(2, state.Heap.Count);
        Assert.Equal([new IntValue(1)], state.ArrayOf(a).Elements);
    }

    [Fact]
    public void Step_WriteThroughOneName_RecordsTheObjectAndPreviousBringsItBack()
    {
        var session = TestPrograms.Debug("int[] a = { 1 }; int[] b = a; b[0] = 9;");
        session.RunToEnd();
        var a = (ArrayReference)session.Current.Find("a")!.Value!;

        Assert.Equal(a.Object, session.Current.Change!.Object);
        Assert.Equal([new IntValue(9)], session.Current.ArrayOf(a).Elements);

        session.StepBack();

        Assert.Equal([new IntValue(1)], session.Current.ArrayOf(a).Elements);
    }

    [Fact]
    public void Run_AliasingStoresNoMoreText()
    {
        var state = Run("String[] a = { \"abc\" }; String[] b = a;");

        Assert.Equal(3, state.StoredTextLength);
    }

    [Theory]
    [InlineData("int[] a = { 1 }; a = 2;", "CL3003")]
    [InlineData("int[] a = { 1 }; double[] d = a;", "CL3003")]
    [InlineData("int[] a = { 1 }; double[] d = { 1 }; System.out.println(a == d);", "CL3004")]
    [InlineData("int[] a = { 1 }; System.out.println(a == 1);", "CL3007")]
    [InlineData("int[] a = { 1 }; System.out.println(\"\" + a);", "CL3007")]
    [InlineData("int[] a = { 1 }; a += a;", "CL3007")]
    [InlineData("int[] a = { 1 }; a++;", "CL3007")]
    [InlineData("int[] a = { 1 }; System.out.println(a);", "CL3007")]
    [InlineData("int[] a = { 1 }; String s = \"x\"; boolean b = s.equals(a);", "CL3007")]
    [InlineData("final int[] a = { 1 }; a = new int[2];", "CL3009")]
    [InlineData("int[] a = { 1 }; a = new double[2];", "CL3003")]
    [InlineData("int[] a = { 1 }; int x = 0; x = new int[2];", "CL3003")]
    public void Check_MisusedArrays_AreRejected(string body, string code) => Assert.Equal([code], Codes(JavaSource.Program(body)));
}
