using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Execution;

namespace CodeLens.Core.Tests.Java;

/// <summary>input.next().charAt(0), the Java way to read one character. Checked with JDK 21.</summary>
public sealed class CharInputTests
{
    [Theory]
    [InlineData("char c = input.next().charAt(0); System.out.println(c);", "y\n", "yes")]
    [InlineData("char c; c = input.next().charAt(0); System.out.println(c);", "q\n", "   quit")]
    [InlineData("char[] a = new char[2]; a[1] = input.next().charAt(0); System.out.println(a[1]);", "z\n", "z")]
    [InlineData("int n = input.next().charAt(0); System.out.println(n);", "55\n", "7")]
    [InlineData("double d = 0; d = input.next().charAt(0); System.out.println(d);", "65.0\n", "A")]
    [InlineData("double[] d = new double[1]; d[0] = input.next().charAt(0); System.out.println(d[0]);", "65.0\n", "A")]
    public void Statements_BehaveAsInJava(string body, string output, string line) =>
        Assert.Equal(output, JavaRun.Output(JavaSource.WithInput(body), line));

    [Fact]
    public void TheWholeWordIsTaken_AndTheRestOfTheLineStays()
    {
        var output = JavaRun.Output(JavaSource.WithInput(
            "char c = input.next().charAt(0); String rest = input.nextLine(); System.out.println(c + \"|\" + rest);"),
            "yes please");

        Assert.Equal("y| please\n", output);
    }

    [Fact]
    public void AnEmptyLine_KeepsTheProgramWaiting()
    {
        var state = JavaRun.Run(JavaSource.WithInput("char c = input.next().charAt(0);"), "  ");

        Assert.Equal(ExecutionStatus.WaitingForInput, state.Status);
        Assert.Equal("CL4011", state.Pending!.Rejection!.Code);
    }

    [Fact]
    public void TheRecord_KeepsTheWordAsTyped()
    {
        var state = JavaRun.Run(JavaSource.WithInput("char c = input.next().charAt(0);"), "yes");

        Assert.Equal("yes", state.Received!.Text);
        Assert.Equal(new CharValue('y'), state.Received.Kept);
        Assert.Equal(new CharValue('y'), state.Change!.NewValue);
    }

    [Theory]
    [InlineData("char c = input.next().charAt(1);", "CL2006")]
    [InlineData("int i = 0; char c = input.next().charAt(i);", "CL2006")]
    [InlineData("char c = input.next().charAt();", "CL2006")]
    [InlineData("String s = input.next().charAt(0);", "CL3003")]
    [InlineData("int n = input.next().charAt(0) + 1;", "CL2005")]
    [InlineData("char c = input.next().charAt(0).toString();", "CL2005")]
    [InlineData("String s = input.next().toUpperCase();", "CL2005")]
    [InlineData("char c = input.nextLine().charAt(0);", "CL2005")]
    [InlineData("System.out.println(input.next().charAt(0));", "CL2005")]
    [InlineData("input.next().charAt(0);", "CL2006")]
    [InlineData("char c = nope.next().charAt(0);", "CL3001")]
    public void Mistakes_AreReportedBeforeRunning(string body, string code) =>
        Assert.Equal(code, JavaRun.Codes(JavaSource.WithInput(body)).FirstOrDefault());
}
