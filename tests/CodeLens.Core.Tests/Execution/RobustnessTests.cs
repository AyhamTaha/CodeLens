using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Execution;

public sealed class RobustnessTests
{
    private const string Declarations =
        "int x = 3;\ndouble d = 0.5;\nboolean b = false;\nString s = \"ab\";\nint[] a = { 1, 2, 3 };\nint u;\n";

    private static readonly string[] Lines =
    [
        "x++;", "x -= 2;", "x *= 100000;", "x /= x - x;", "x %= 2;", "d *= 1e;", "d /= d;", "s += s;", "s = s + x;",
        "b = !b;", "x = a[x];", "a[x] += 1;", "a[0] = x;", "System.out.println(a[x - 1]);", "System.out.print(s);", "System.out.println(u);", "u = 1;",
        "x = input.nextInt();", "a[x] = input.nextInt();", "d = input.nextDouble();", "b = input.nextBoolean();", "s = input.nextLine();",
        "break;", "continue;", "int[] c = new int[x];", "if (x > 0) { x--; }", "while (x < 10) { x++; }",
        "while (b) { }", "for (int i = 0; i < a.length; i++) { System.out.println(a[i]); }", "for (;;) { break; }",
        "for (int i = x; ; i++) { if (i > 5) { break; } }", "System.out.println(y);", "String t;", "foo();", "x = ;", "}", "{",
        "char k = 'a';", "x = (int) (d * x);", "x = b ? x : s.length();", "s += (char) x;", "x = s.charAt(x);",
        "s = s.substring(x);", "s = s.substring(x, a[0]);", "x = s.indexOf(s, x);", "s = s.toUpperCase() + s;",
        "d = Math.pow(d, x);", "x = (int) Math.round(d / x);", "x += Math.round(1e30);", "x = Math.abs(x);",
        "b = s.equals(s);", "switch (x) { case 1: x++; case 2: break; default: x--; }",
        "switch (s) { case \"ab\": int z = 1; break; case \"b\": z = 2; }", "while (x < 9) { switch (x++) { case 5: continue; default: break; } }",
        "input.nextLine();", "input.close();", "String[] w = new String[2]; x = w[x].length();", "case 3:", "x = a.length();"
    ];

    private static readonly string[] Inputs = ["1", "-3", "0", "99", "abc", "", "2147483647", "true", "2.5"];

    /// <summary>
    /// Thousands of random programs, many of them wrong. None may throw or run forever, and every
    /// problem reported must come with advice.
    /// </summary>
    [Fact]
    public void RandomPrograms_AlwaysEndAndAlwaysAdvise()
    {
        var random = new Random(2026);
        var ran = 0;

        for (var run = 0; run < 3000; run++)
        {
            var body = Enumerable.Range(0, random.Next(1, 7)).Select(_ => Lines[random.Next(Lines.Length)]);
            var source = Declarations + string.Join('\n', body);

            var compiled = Wrapped.Compile(source);
            Assert.All(compiled.Diagnostics, d => Assert.False(d.Suggestion is null, $"{d.Code} {d.Message}"));
            if (compiled.Program is null)
            {
                continue;
            }

            ran++;
            var session = new DebugSession(compiled.Program, ExecutionLimits.Default);
            var actions = 0;
            while (session.CanStepForward || session.CanSubmitInput)
            {
                if (session.CanSubmitInput)
                {
                    // After a few unfit answers, give one that every reader accepts, or stop.
                    session.SubmitInput(actions % 7 == 6 ? "1" : Inputs[random.Next(Inputs.Length)]);
                    if (session.Current.Pending?.Rejection is { } rejection)
                    {
                        Assert.NotNull(rejection.Suggestion);
                        if (actions > 200)
                        {
                            break;
                        }
                    }
                }
                else
                {
                    session.StepForward();
                }

                Assert.True(++actions < 20_000, source);
            }

            if (session.Current.Error is { } error)
            {
                Assert.False(error.Suggestion is null, $"{error.Code} {error.Message}");
            }
        }

        Assert.True(ran > 500, $"Only {ran} programs compiled.");
    }
}
