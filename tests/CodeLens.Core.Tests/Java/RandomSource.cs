namespace CodeLens.Core.Tests.Java;

/// <summary>Random statements for main, many of them wrong on purpose, to look for anything that throws.</summary>
internal static class RandomSource
{
    public const string Declarations =
        "int x = 3;\ndouble d = 0.5;\nboolean b = false;\nString s = \"ab\";\nint[] a = { 1, 2, 3 };\nint u;\n";

    public static readonly string[] Lines =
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

    public static string Statements(Random random, int most)
    {
        var body = Enumerable.Range(0, random.Next(1, most + 1)).Select(_ => Lines[random.Next(Lines.Length)]);
        return Declarations + string.Join('\n', body);
    }
}
