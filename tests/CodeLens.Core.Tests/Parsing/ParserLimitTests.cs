using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Parsing;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Parsing;

public sealed class ParserLimitTests
{
    private static string Repeat(string text, int count) => string.Concat(Enumerable.Repeat(text, count));

    private static string Parentheses(int pairs) => $"x = {Repeat("(", pairs)}1{Repeat(")", pairs)};";

    private static string Blocks(int depth) => Repeat("if (a) {", depth) + Repeat("}", depth);

    private static string Chain(int terms) => $"x = {string.Join(" + ", Enumerable.Repeat("1", terms))};";

    [Fact]
    public void Parse_NestingAtTheLimit_Succeeds()
    {
        Assert.Empty(Wrapped.Parse(Parentheses(63)).Diagnostics);
        Assert.Empty(Wrapped.Parse(Blocks(64)).Diagnostics);
        Assert.Empty(Wrapped.Parse(Chain(64)).Diagnostics);
    }

    [Theory]
    [MemberData(nameof(TooDeep))]
    public void Parse_NestingBeyondTheLimit_ReportsOneDiagnostic(string source)
    {
        var diagnostic = Assert.Single(Wrapped.Parse(source).Diagnostics);

        Assert.Equal(DiagnosticCodes.NestingTooDeep, diagnostic.Code);
    }

    public static TheoryData<string> TooDeep() => new()
    {
        Parentheses(64),
        Parentheses(4000),
        $"x = {Repeat("!", 5000)}a;",
        $"x = {Repeat("a[", 3000)}0{Repeat("]", 3000)};",
        Blocks(65),
        Repeat("while (a) {", 800),
        Chain(65),
        Chain(2400),
        $"x = {Repeat("a ? 1 : ", 1200)}2;",
        $"x = {Repeat("a ? ", 2400)}1;",
        $"x = {Repeat("(int) ", 1600)}1;",
        $"x = s{Repeat(".toUpperCase()", 700)};",
        $"x = {Repeat("Math.abs(", 800)}1{Repeat(")", 800)};",
        Repeat("switch (a) { default: ", 400),
        "if (a) { }" + Repeat(" else if (a) { }", 500)
    };

    [Fact]
    public void Parse_EveryPrefixOfAProgram_NeverThrows()
    {
        const string source = """
            int[] a = { 1, 2 }; String s = "q\n"; /* c */
            for (int i = 0; i < a.length; i++) { if (a[i] > 1 && !false) { s = input.nextLine(); } else { break; } }
            while (true) { a[0] += -1; System.out.print(s + 2.5); }
            """;

        for (var length = 0; length <= source.Length; length++)
        {
            Assert.NotNull(Wrapped.Parse(source[..length]).Program);
        }
    }

    [Fact]
    public void Parse_RandomTokenSoup_NeverThrowsAndTerminates()
    {
        string[] pieces =
        [
            "int", "[", "]", "x", "=", ";", "{", "}", "(", ")", "if", "else", "for", "while", "print",
            "input.nextInt", "new", "System.out.println", "do", "class", "final", ".", ",", "+", "-", "!", "++", "1", "2.5", "\"s\"", "\"", "@", "/*", "\n", "var"
        ];
        var random = new Random(12345);

        for (var run = 0; run < 3000; run++)
        {
            var source = string.Join(' ', Enumerable.Range(0, random.Next(1, 40))
                .Select(_ => pieces[random.Next(pieces.Length)]));

            var result = Wrapped.Parse(source, ExecutionLimits.Default);

            Assert.True(result.Diagnostics.Count <= DiagnosticBag.Capacity);
        }
    }
}
