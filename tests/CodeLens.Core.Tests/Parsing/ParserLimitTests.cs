using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Parsing;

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
        Assert.Empty(Parser.Parse(Parentheses(63)).Diagnostics);
        Assert.Empty(Parser.Parse(Blocks(64)).Diagnostics);
        Assert.Empty(Parser.Parse(Chain(64)).Diagnostics);
    }

    [Theory]
    [MemberData(nameof(TooDeep))]
    public void Parse_NestingBeyondTheLimit_ReportsOneDiagnostic(string source)
    {
        var diagnostic = Assert.Single(Parser.Parse(source).Diagnostics);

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
        "if (a) { }" + Repeat(" else if (a) { }", 500)
    };

    [Fact]
    public void Parse_EveryPrefixOfAProgram_NeverThrows()
    {
        const string source = """
            int[] a = { 1, 2 }; string s = "q\n"; /* c */
            for (int i = 0; i < a.Length; i++) { if (a[i] > 1 && !false) { s = readString(); } else { break; } }
            while (true) { a[0] += -1; write(s + 2.5); }
            """;

        for (var length = 0; length <= source.Length; length++)
        {
            Assert.NotNull(Parser.Parse(source[..length]).Program);
        }
    }

    [Fact]
    public void Parse_RandomTokenSoup_NeverThrowsAndTerminates()
    {
        string[] pieces =
        [
            "int", "[", "]", "x", "=", ";", "{", "}", "(", ")", "if", "else", "for", "while", "print",
            "readInt", "new", ".", ",", "+", "-", "!", "++", "1", "2.5", "\"s\"", "\"", "@", "/*", "\n", "var"
        ];
        var random = new Random(12345);

        for (var run = 0; run < 3000; run++)
        {
            var source = string.Join(' ', Enumerable.Range(0, random.Next(1, 40))
                .Select(_ => pieces[random.Next(pieces.Length)]));

            var result = Parser.Parse(source, ExecutionLimits.Default);

            Assert.True(result.Diagnostics.Count <= DiagnosticBag.Capacity);
        }
    }
}
