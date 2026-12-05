using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Execution;
using static CodeLens.Core.Tests.Java.JavaRun;

namespace CodeLens.Core.Tests.Java;

/// <summary>Math and String methods, section 3 of the specification. Expected values were checked with JDK 21.</summary>
public sealed class MethodTests
{
    [Theory]
    [InlineData("System.out.println(Math.abs(-5) + \" \" + Math.abs(-2.5) + \" \" + Math.abs('a'));", "5 2.5 97\n")]
    [InlineData("System.out.println(Math.abs(-2147483648)); System.out.println(Math.abs(-0.0));",
        "-2147483648\n0.0\n")]
    [InlineData("System.out.println(Math.max('a', 'b') + \" \" + Math.max(1, 2.0) + \" \" + Math.min(3, 2));",
        "98 2.0 2\n")]
    [InlineData("System.out.println(Math.max(-0.0, 0.0)); System.out.println(Math.min(1, 0.0 / 0));", "0.0\nNaN\n")]
    [InlineData("System.out.println(Math.pow(2, 10)); System.out.println(Math.sqrt(9)); " +
        "System.out.println(Math.sqrt(-1)); System.out.println(Math.pow(0.1, 3));",
        "1024.0\n3.0\nNaN\n0.0010000000000000002\n")]
    [InlineData("System.out.println(Math.pow(1, 0.0 / 0)); System.out.println(Math.pow(-1, 1 / 0.0));", "NaN\nNaN\n")]
    [InlineData("System.out.println(Math.round(-2.5) + \" \" + Math.round(2.5) + \" \" + " +
        "Math.round(0.49999999999999994));", "-2 3 0\n")]
    [InlineData("System.out.println(Math.round(1e30)); System.out.println(Math.round(0.0 / 0)); " +
        "System.out.println(Math.round(1e30) + 1);", "9223372036854775807\n0\n-9223372036854775808\n")]
    [InlineData("System.out.println(Math.round(123456789)); int x = Math.round(5); System.out.println(x);",
        "123456792\n5\n")]
    [InlineData("int x = (int) Math.round(2.5); x += Math.round(2.5); System.out.println(x);", "6\n")]
    [InlineData("double d = Math.round(7.4); System.out.println(d); System.out.println(Math.round(7.4) / 2);",
        "7.0\n3\n")]
    [InlineData("System.out.println(Math.max(Math.round(2.5), 1) * 3000000 * 3000000);", "27000000000000\n")]
    [InlineData("String s = \"hello\"; System.out.println(s.length() + \" \" + s.charAt(1));", "5 e\n")]
    [InlineData("System.out.println(\"abc\".equals(\"abc\")); System.out.println(\"abc\".equals(\"Abc\")); " +
        "System.out.println(\"Abc\".equalsIgnoreCase(\"aBC\"));", "true\nfalse\ntrue\n")]
    [InlineData("String s = \"hello\"; System.out.println(s.substring(5) + \"|\" + s.substring(1, 3));", "|el\n")]
    [InlineData("String s = \"hello\"; System.out.println(s.indexOf('l') + \" \" + s.indexOf(\"l\", 3) + \" \" + " +
        "s.indexOf(\"\", 9) + \" \" + s.indexOf('h', -5) + \" \" + s.indexOf(108) + \" \" + s.indexOf(\"zz\"));",
        "2 3 5 0 2 -1\n")]
    [InlineData("String s = \"Abc\"; s.length(); ", "")]
    [InlineData("System.out.println(\"Straße\".toUpperCase()); System.out.println(\"ABC\".toLowerCase());",
        "STRASSE\nabc\n")]
    [InlineData("String[] n = { \"ab\", \"cde\" }; System.out.println(n[1].length() + n[0].toUpperCase());", "3AB\n")]
    [InlineData("String s = \"ab\"; System.out.println((s + \"c\").length()); " +
        "System.out.println(s.toUpperCase().charAt(1));", "3\nB\n")]
    [InlineData("String[] s = new String[1]; System.out.println(\"a\".equals(s[0])); " +
        "System.out.println(\"a\".equalsIgnoreCase(s[0]));", "false\nfalse\n")]
    [InlineData("String w = \"level\"; String r = \"\"; for (int i = w.length() - 1; i >= 0; i--) { r += w.charAt(i); } " +
        "System.out.println(r.equals(w) ? \"palindrome\" : \"no\");", "palindrome\n")]
    public void Statements_BehaveAsInJava(string body, string expected)
    {
        // A call on a line of its own is refused; that row is checked below instead.
        if (expected.Length == 0)
        {
            Assert.Equal("CL2006", Codes(JavaSource.Program(body)).First());
            return;
        }

        Assert.Equal(expected, Output(JavaSource.Program(body)));
    }

    [Theory]
    [InlineData("System.out.println(\"abc\".charAt(3));", "CL4014", "StringIndexOutOfBoundsException")]
    [InlineData("System.out.println(\"abc\".charAt(-1));", "CL4014", "-1")]
    [InlineData("System.out.println(\"abc\".substring(2, 1));", "CL4014", "begin 2, end 1")]
    [InlineData("System.out.println(\"abc\".substring(4));", "CL4014", "begin 4, end 3")]
    [InlineData("System.out.println(\"abc\".substring(-1));", "CL4014", "begin -1")]
    [InlineData("String[] s = new String[1]; System.out.println(s[0].length());", "CL4013", "NullPointerException")]
    [InlineData("String[] s = new String[1]; System.out.println(\"abc\".indexOf(s[0]));", "CL4013",
        "NullPointerException")]
    public void Calls_FailAsInJava(string body, string code, string said)
    {
        var state = Run(JavaSource.Program(body));

        Assert.Equal(code, state.Error?.Code);
        Assert.Contains(said, state.Error!.Message);
    }

    [Fact]
    public void ToUpperCase_ThatWouldGrowTooLong_Fails() =>
        Assert.Equal("CL4005", Run(JavaSource.Program(
            "String s = \"ßßßßßßßßßß\"; for (int i = 0; i < 6; i++) { s += s; } s = s.toUpperCase();")).Error?.Code);

    [Theory]
    [InlineData("int x = Math.round(2.5);", "CL3003")]
    [InlineData("int[] a = new int[3]; a[Math.round(1.0)] = 1;", "CL3003")]
    [InlineData("int x = Math.sqrt(4);", "CL3003")]
    [InlineData("int x = Math.abs(true);", "CL3013")]
    [InlineData("int x = Math.max(1);", "CL3013")]
    [InlineData("double x = Math.floor(1.5);", "CL2006")]
    [InlineData("double x = Math.PI;", "CL2006")]
    [InlineData("Math.sqrt(4);", "CL2007")]
    [InlineData("String s = \"a\"; int n = s.size();", "CL2006")]
    [InlineData("String s = \"a\"; s.toUpperCase();", "CL2006")]
    [InlineData("String s = \"a\"; int n = s.length;", "CL3008")]
    [InlineData("String s = \"a\"; char c = s.charAt();", "CL3013")]
    [InlineData("String s = \"a\"; char c = s.charAt(1.5);", "CL3013")]
    [InlineData("String s = \"a\"; boolean b = s.equals('a');", "CL3013")]
    [InlineData("int n = 1; boolean b = n.equals(1);", "CL3013")]
    [InlineData("int[] a = { 1 }; int n = a.length();", "CL3013")]
    [InlineData("String[] a = { \"x\" }; int n = a[0].length;", "CL2006")]
    [InlineData("String s; int n = s.length();", "CL3010")]
    [InlineData("int x; int y = Math.abs(x);", "CL3010")]
    [InlineData("char c = input.next().charAt(0);", "CL2005")]
    [InlineData("char c = input.nextChar();", "CL2006")]
    [InlineData("final int N = \"ab\".length(); switch (2) { case N: break; }", "CL3016")]
    public void Mistakes_AreReportedBeforeRunning(string body, string code) =>
        Assert.Equal(code, Codes(JavaSource.WithInput(body)).FirstOrDefault());

    [Fact]
    public void ArrayElementsUsedByACall_AreMarkedAsRead()
    {
        var session = TestPrograms.Debug(JavaSource.Program("int[] a = { 4, 9 }; double r = Math.sqrt(a[1]);"));
        session.StepForward();
        session.StepForward();

        Assert.Equal([new ElementRead("a", 1)], session.Current.Reads);
        Assert.Equal(ExecutionStatus.Completed, session.Current.Status);
    }
}
