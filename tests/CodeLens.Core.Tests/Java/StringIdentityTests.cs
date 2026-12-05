using static CodeLens.Core.Tests.Java.JavaRun;

namespace CodeLens.Core.Tests.Java;

/// <summary>
/// == between Strings asks whether both are the same object, as in Java, section 4 of the
/// specification. Every expected answer was checked with JDK 21.
/// </summary>
public sealed class StringIdentityTests
{
    private const string Words = "String a = \"hello\"; String v = \"hel\"; String e = v + \"lo\"; ";

    [Theory]
    // Text written in the program is one object, also when it is joined before the program runs.
    [InlineData("String b = \"hello\"; System.out.println(a == b);", "true")]
    [InlineData("System.out.println(a == \"hel\" + \"lo\");", "true")]
    [InlineData("final String h = \"hel\"; String d = h + \"lo\"; System.out.println(a == d);", "true")]
    [InlineData("System.out.println(a == \"hell\" + 'o');", "true")]
    [InlineData("System.out.println(a == (true ? \"hello\" : \"x\"));", "true")]
    [InlineData("System.out.println((\"\" + 5) == \"5\");", "true")]
    // Text built while the program runs is a new object.
    [InlineData("System.out.println(a == e);", "false")]
    [InlineData("System.out.println(a != e);", "true")]
    [InlineData("System.out.println(a.equals(e));", "true")]
    [InlineData("String f = e; System.out.println(e == f);", "true")]
    [InlineData("int n = 5; System.out.println((\"\" + n) == \"5\");", "false")]
    [InlineData("String empty = \"\"; System.out.println(e + empty == e);", "false")]
    [InlineData("String empty = \"\"; System.out.println(empty + empty == empty);", "false")]
    [InlineData("String g = e; g += \"\"; System.out.println(g == e);", "false")]
    [InlineData("System.out.println(e.substring(1) == e.substring(1));", "false")]
    // Some methods give back the object they were called on, when nothing would change.
    [InlineData("System.out.println(e.substring(0) == e);", "true")]
    [InlineData("System.out.println(e.substring(0, e.length()) == e);", "true")]
    [InlineData("System.out.println(e.toLowerCase() == e);", "true")]
    [InlineData("String u = e.toUpperCase(); System.out.println(u.toUpperCase() == u);", "true")]
    [InlineData("System.out.println(\"ABC\".toUpperCase() == \"ABC\");", "true")]
    [InlineData("System.out.println(e.substring(1, 1) == \"\");", "true")]
    [InlineData("System.out.println(e.substring(5) == \"\");", "true")]
    // Elements that were never filled are all null.
    [InlineData("String[] s = new String[2]; System.out.println(s[0] == s[1]);", "true")]
    [InlineData("String[] s = new String[1]; System.out.println((s[0] + \"\") == \"null\");", "false")]
    [InlineData("String[] s = { a, e }; System.out.println(s[0] == a && s[1] == e);", "true")]
    public void Run_EqualityOfStrings_AsksWhetherTheyAreTheSameObject(string body, string expected) =>
        Assert.Equal(expected + "\n", Output(Words + body));

    [Fact]
    public void Run_WordFromTheKeyboard_IsNotTheSameObjectAsAWrittenOne() =>
        Assert.Equal("false true\n", Output(
            "String w = input.next(); System.out.println((w == \"yes\") + \" \" + w.equals(\"yes\"));", "yes"));

    [Fact]
    public void Run_StringsPassedToAMethod_AreTheSameObjects() =>
        Assert.Equal("true false\n", Output(
            "public class Main { public static void main(String[] args) { String v = \"a\"; String b = v + \"b\"; " +
            "System.out.println(same(b, b) + \" \" + same(b, \"ab\")); }\n" +
            "static boolean same(String x, String y) { return x == y; } }"));

    [Fact]
    public void Check_FinalStringComparison_CountsAsAConstant() =>
        // while (true) in disguise: the line after it can never run.
        Assert.Equal(["CL3011"], Codes(JavaSource.Program(
            "final String h = \"a\"; while (h == \"a\") { } System.out.println(1);")));

    [Theory]
    [InlineData("String s = \"a\"; boolean b = s == 'a';", "CL3004")]
    [InlineData("String s = \"a\"; boolean b = s == 1;", "CL3004")]
    [InlineData("String s = \"a\"; boolean b = s < \"b\";", "CL3004")]
    public void Check_OtherComparisonsWithText_AreRejected(string body, string code) =>
        Assert.Equal([code], Codes(JavaSource.Program(body)));
}
