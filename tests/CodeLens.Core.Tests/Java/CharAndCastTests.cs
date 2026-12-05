using CodeLens.Core.Tests.Execution;
using static CodeLens.Core.Tests.Java.JavaRun;

namespace CodeLens.Core.Tests.Java;

/// <summary>char and casts, section 3 of the specification. Expected values were checked with JDK 21.</summary>
public sealed class CharAndCastTests
{
    [Theory]
    [InlineData("char c = 'a'; System.out.println(c);", "a\n")]
    [InlineData("char c = 'a'; System.out.println(c + 1);", "98\n")]
    [InlineData("char c = 'a'; System.out.println((char) (c + 1));", "b\n")]
    [InlineData("System.out.println('a' + 'b'); System.out.println(\"\" + 'a' + 'b'); System.out.println(-'a');",
        "195\nab\n-97\n")]
    [InlineData("char c = 65; System.out.println(c);", "A\n")]
    [InlineData("final int N = 65; char c; c = N + 1; System.out.println(c);", "B\n")]
    [InlineData("char c = 'a' + 1; c++; c += 2; System.out.println(c);", "e\n")]
    [InlineData("char c = 65535; c++; System.out.println((int) c);", "0\n")]
    [InlineData("char c = 'B'; c += 70000; System.out.println((int) c);", "4530\n")]
    [InlineData("char c = 'z'; int n = c; double d = c; System.out.println(n + \" \" + d);", "122 122.0\n")]
    [InlineData("char c = 'b'; System.out.println(c > 'a' && c == 98 && c != 'c');", "true\n")]
    [InlineData("char[] w = { 'h', 105 }; System.out.print(w[0]); System.out.print(w[1]);", "hi")]
    [InlineData("char[] w = new char[1]; System.out.println((int) w[0]);", "0\n")]
    [InlineData("int[] a = new int['d']; a['c'] = 3; System.out.println(a[99] + \" \" + a.length);", "3 100\n")]
    [InlineData("System.out.println('\\''); System.out.println('\\\\'); System.out.print('\\t'); System.out.print('\"');",
        "'\n\\\n\t\"")]
    [InlineData("for (char c = 'a'; c <= 'c'; c++) { System.out.print(c); }", "abc")]
    [InlineData("System.out.println((int) -3.7); System.out.println((int) 1e20);", "-3\n2147483647\n")]
    [InlineData("System.out.println((int) (0.0 / 0)); System.out.println((int) -1e20);", "0\n-2147483648\n")]
    [InlineData("System.out.println((char) 97.9); System.out.println((int) (char) -1); " +
        "System.out.println((int) (char) 1e20);", "a\n65535\n65535\n")]
    [InlineData("int a = 7; int b = 2; System.out.println((double) a / b); System.out.println((double) (a / b));",
        "3.5\n3.0\n")]
    [InlineData("double d = 2.9; System.out.println((int) d * 2); System.out.println((int) (d * 2));", "4\n5\n")]
    [InlineData("System.out.println((int) - 'a'); System.out.println((double) 'a');", "-97\n97.0\n")]
    [InlineData("String[] s = new String[2]; System.out.println(s[0] + 1); System.out.println(s[0] + s[1]);",
        "null1\nnullnull\n")]
    public void Statements_BehaveAsInJava(string body, string expected) =>
        Assert.Equal(expected, Output(JavaSource.Program(body)));

    [Theory]
    [InlineData("int n = 5; char c = n;", "CL3003")]
    [InlineData("char c = -1;", "CL3003")]
    [InlineData("char c = 70000;", "CL3003")]
    [InlineData("char c = 'a'; c = c + 1;", "CL3003")]
    [InlineData("char c = \"a\";", "CL3003")]
    [InlineData("String s = 'a';", "CL3003")]
    [InlineData("char c = 'a'; boolean b = c == \"a\";", "CL3004")]
    [InlineData("int x = (int) true;", "CL3003")]
    [InlineData("int x = (int) \"5\";", "CL3003")]
    [InlineData("String s = (String) 5;", "CL2006")]
    [InlineData("boolean b = (boolean) 1;", "CL2006")]
    [InlineData("char c = '';", "CL1007")]
    [InlineData("char c = 'ab';", "CL1007")]
    [InlineData("char c = 'a;", "CL1007")]
    [InlineData("char c = '\\q';", "CL1003")]
    [InlineData("int x; x = (int) x;", "CL3010")]
    public void Mistakes_AreReportedBeforeRunning(string body, string code) =>
        Assert.Equal(code, Codes(JavaSource.Program(body)).FirstOrDefault());

    [Fact]
    public void DivisionByAZeroChar_IsAnIntDivision() =>
        Assert.Equal("CL4002", Run(JavaSource.Program("char[] c = new char[1]; int x = 5 / c[0];")).Error?.Code);

    [Fact]
    public void Memory_ShowsACharWithItsType()
    {
        var state = TestPrograms.Debug(JavaSource.Program("char c = 'a';")).RunToEnd();

        Assert.Equal("Completed next=- [char c=a] out=\"\"", state.Describe());
    }
}
