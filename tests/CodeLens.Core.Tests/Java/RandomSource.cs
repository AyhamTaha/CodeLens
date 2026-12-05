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

    /// <summary>Lines that call methods or use references; added to the others by <see cref="Program"/>.</summary>
    private static readonly string[] CallLines =
    [
        "x = f(x);", "x = f(f(a[0]));", "a[f(1)] += f(2);", "x += g(a) + a[0];", "x = a[0] + g(a);",
        "show(a);", "a = make(x);", "int[] e = a; e[0]++;", "b = a == make(3);", "s = name(s) + name(s);",
        "b = name(s) == s;", "if (f(x) > 0 && g(a) > 0) { x--; }", "x = b ? f(1) : g(a);",
        "for (int i = 0; i < f(2); i += f(0) + 1) { show(a); }", "while (g(a) < 20) { x++; }",
        "switch (f(x)) { case 1: show(a); break; }", "System.out.println(name(s) + f(x));", "return;",
        "x = f(a);", "show(x);", "x = show(a);"
    ];

    /// <summary>A whole program: random main, and methods whose bodies are random too.</summary>
    public static string Program(Random random, int most)
    {
        string[] all = [.. Lines, .. CallLines, .. CallLines];
        string Some() => string.Join('\n', Enumerable.Range(0, random.Next(0, most)).Select(_ => all[random.Next(all.Length)]));

        return "import java.util.Scanner;\npublic class Main { public static void main(String[] args) { " +
            "Scanner input = new Scanner(System.in);\n" + Declarations + Some() + "\n}\n" +
            "static int f(int p) {\n" + Declarations + Some() + "\nif (p > 0 && p < 200) { return f(p - 1) + 1; }\nreturn p;\n}\n" +
            "static int g(int[] v) {\nif (v.length > 0) { v[0]++; return v[0]; }\nreturn g(v);\n}\n" +
            "static void show(int[] v) {\n" + "System.out.println(v.length);\n}\n" +
            "static int[] make(int n) { int[] r = new int[2]; return r; }\n" +
            "static String name(String t) { return t.substring(0); }\n}";
    }

    public static string Statements(Random random, int most)
    {
        var body = Enumerable.Range(0, random.Next(1, most + 1)).Select(_ => Lines[random.Next(Lines.Length)]);
        return Declarations + string.Join('\n', body);
    }
}
