using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Diagnostics;

/// <param name="Name">What the student did.</param>
/// <param name="Source">The smallest program that does it.</param>
/// <param name="Advice">A part of the suggestion that must be offered.</param>
/// <param name="Input">Text sent when the program asks, for input mistakes.</param>
internal sealed record CatalogueEntry(string Name, string Source, string Code, string Advice, string? Input = null)
{
    /// <summary>The problems a student would see: all from checking, or the one that stops the run.</summary>
    public IReadOnlyList<Diagnostic> Produce()
    {
        var compiled = Wrapped.Compile(Source);
        if (compiled.Program is null)
        {
            return compiled.Diagnostics;
        }

        var session = new DebugSession(compiled.Program, ExecutionLimits.Default);
        while (session.CanStepForward)
        {
            session.StepForward();
        }

        if (Input is not null)
        {
            session.SubmitInput(Input);
        }

        // A line that is not accepted leaves the program waiting; a wrong one stops it.
        var problem = session.Current.Pending?.Rejection ?? session.Current.Error;
        return problem is null ? [] : [problem];
    }
}

/// <summary>
/// One example for every kind of mistake. The tests check each one, and docs/ERROR_CATALOGUE.md
/// is written from this list, so the document shows what the engine really says.
/// </summary>
internal static class ErrorCatalogue
{
    public static IReadOnlyList<CatalogueEntry> Entries { get; } =
    [
        // Reading characters
        new("Power operator", "int x = 2 ^ 2;", "CL1001", "no power operator"),
        new("Pascal-style assignment", "x := 1;", "CL2006", "Use = to assign"),
        new("Missing closing quote", "System.out.println(\"a);", "CL1002", "Add \""),
        new("Unknown escape", "System.out.println(\"a\\q\");", "CL1003", "\\n"),
        new("Unclosed comment", "/* open", "CL1004", "*/"),
        new("Huge number", "System.out.println(99999999999999999999);", "CL1005", "smaller number"),
        new("Very long name", $"int {new String('a', 65)} = 1;", "CL1006", "shorter name"),
        new("Two characters in single quotes", "System.out.println('ab');", "CL1007", "double quotes"),
        new("Program too long", "//" + new string('x', 10_000), "CL1008", "Shorten"),
        new("Text literal too long", $"System.out.println(\"{new String('x', 1001)}\");", "CL1009", "shorter"),

        // Grammar
        new("No class around the code", "class Main { }", "CL2011", "public static void main"),
        new("Missing semicolon", "int x = 5\nSystem.out.println(x);", "CL2001", "End the statement with ;"),
        new("Condition without parentheses", "int x = 5;\nif x > 0 { }", "CL2001", "parentheses"),
        new("The word and", "boolean a = true;\nif (a and a) { }", "CL2001", "&&"),
        new("The word or", "boolean a = true;\nif (a or a) { }", "CL2001", "||"),
        new("The word not", "boolean a = true;\nif (not a) { }", "CL2001", "Write ! for not"),
        new("= in a condition", "int x = 1;\nif (x = 1) { }", "CL2001", "=="),
        new("Missing )", "if (true {\n}", "CL2001", "matching )"),
        new("Missing }", "while (true) {\nSystem.out.println(1);", "CL2001", "closing }"),
        new("Square brackets for a list", "int[] a = [1, 2];", "CL2002", "{ 1, 2 }"),
        new("=+ instead of +=", "int x = 1;\nx =+ 1;", "CL2002", "+="),
        new("=> instead of >=", "int x = 1;\nx => 3;", "CL2002", ">="),
        new("Missing value", "System.out.println(1 + );", "CL2002", "variable name"),
        new("A } too many", "}", "CL2011", "too many"),
        new("Double semicolon", "int x = 5;;", "CL2003", "extra ;"),
        new("else on its own", "else { }", "CL2003", "after the }"),
        new("Body without braces", "if (true)\n    System.out.println(1);", "CL2004", "between { and }"),
        new("Semicolon after a condition", "if (true); { }", "CL2004", "Remove the ;"),
        new("The word then", "if (1 == 1) then { }", "CL2004", "no 'then'"),
        new("else with a condition", "if (true) { } else (false) { }", "CL2004", "else if"),
        new("Input inside a calculation", "int s = input.nextInt() + 1;", "CL2005", "Read into a variable"),
        new("var", "var x = 1;", "CL2006", "int, double, boolean, char or String"),
        new("Small-letter string", "string s = \"a\";", "CL2006", "Write String"),
        new("bool", "bool b = true;", "CL2006", "Write boolean"),
        new("float", "float f = 1.5;", "CL2006", "Use double"),
        new("For-each over a String", "String s = \"hi\";\nfor (char c : s) { }", "CL3008", "charAt"),
        new("Arrow in a switch", "switch (1) { case 1 -> System.out.println(1); }", "CL2006", "break;"),
        new("case outside a switch", "case 1: break;", "CL2003", "braces of a switch"),
        new("Defining a function", "def f()", "CL2006", "outside main"),
        new("Capital If", "If (true) { }", "CL2006", "Did you mean if"),
        new("println", "println(1);", "CL3001", "System.out.println(value)"),
        new("Reading without a Scanner", "int n = nextInt();", "CL3001", "input.nextInt()"),
        new("elif", "int x = 0;\nif (x > 0) { } elif (x < 0) { }", "CL2006", "else if"),
        new("Calling an unknown function", "sqrt(4);", "CL3001", "Math.sqrt"),
        new("Console.WriteLine", "Console.WriteLine(1);", "CL2006", "System.out.println(value)"),
        new("printf", "System.out.printf(\"%d\", 1);", "CL2006", "System.out.println"),

        new("ToString", "int x = 1;\nSystem.out.println(x.ToString());", "CL2006", "\"\" + x"),
        new("Commas in a for header", "for (int i = 0, i < 3, i++) { }", "CL2006", "separated by ;"),
        new("Cast to String", "String s = (String) 5;", "CL2006", "join it to text"),
        new("Block on its own", "{ System.out.println(1); }", "CL2006", "Blocks belong"),
        new("Three-dimensional array", "int[][][] g;", "CL2006", "two pairs of brackets"),
        new("Brackets after the name", "int a[] = new int[1];", "CL2006", "int[] a"),
        new("++ inside an expression", "int x = 1;\nint y = x++;", "CL2006", "own line"),
        new("new together with a list", "int[] a = new int[] { 1 };", "CL2006", "{ ... }"),
        new("A value on its own", "int x = 1;\nx;", "CL2007", "Assign"),
        new("Reserved word as a name", "int if = 1;", "CL2008", "different name"),
        new("Number too large for int", "System.out.println(3000000000);", "CL2009", "smaller number"),
        new("Nested too deeply", $"System.out.println({new String('(', 70)}1{new String(')', 70)});", "CL2010", "Split"),

        // Names and types
        new("Misspelled name", "int total = 0;\ntotl += 1;", "CL3001", "Did you mean 'total'"),
        new("Used after its block", "if (true) {\n    int y = 1;\n}\nSystem.out.println(y);", "CL3001", "inside a block"),
        new("Capital True", "boolean b = True;", "CL3001", "small letters"),
        new("Never declared", "System.out.println(hello);", "CL3001", "Declare it"),
        new("Declared twice", "int x = 1;\nint x = 2;", "CL3002", "without writing the type"),
        new("Quoted number", "int x = \"5\";", "CL3003", "Remove the quotes"),
        new("Number into text", "String s = 5;", "CL3003", "\"\" + "),
        new("Number into char", "int n = 65;\nchar c = n;", "CL3003", "(char)"),
        new("Double quotes for a char", "char c = \"a\";", "CL3003", "single quotes"),
        new("Casting a boolean", "int x = (int) true;", "CL3003", "Only numbers"),
        new("Decimal into int", "int x = 2.5;", "CL3003", "double variable"),
        new("Number into boolean", "boolean b = 1;", "CL3003", "true, false"),
        new("boolean into int", "int x = true;", "CL3003", "boolean variable"),
        new("List into a single value", "int x = { 1 };", "CL3003", "int[]"),
        new("&& with numbers", "boolean b = 1 && 2;", "CL3004", "true or false"),
        new("Ordering text", "boolean b = \"a\" < \"b\";", "CL3004", "Only numbers"),
        new("Comparing different types", "boolean b = 1 == \"1\";", "CL3004", "same type"),
        new("Arithmetic on boolean", "int x = true * 2;", "CL3004", "joins text"),
        new("Minus on boolean", "System.out.println(-true);", "CL3004", "Only numbers"),
        new("! on a number", "System.out.println(!1);", "CL3004", "true or false"),
        new("++ on boolean", "boolean b = true;\nb++;", "CL3004", "int or double"),
        new("Number as a condition", "int x = 1;\nif (x) { }", "CL3005", "x > 0"),
        new("Text as a condition", "String s = \"a\";\nif (s) { }", "CL3005", "equals"),
        new("break outside a loop", "break;", "CL3006", "inside the braces"),
        new("switch on a boolean", "switch (true) { }", "CL3014", "if and else"),
        new("A method with the wrong values", "String s = \"a\";\nchar c = s.charAt();", "CL3013", "s.charAt(0)"),
        new("Length of an array with parentheses", "int[] a = { 1 };\nSystem.out.println(a.length());", "CL3013",
            "without parentheses"),
        new("An unknown method", "String s = \"a\";\nint n = s.size();", "CL2006", "indexOf"),
        new("Reading another character than the first", "char c = input.next().charAt(1);", "CL2006", "String word"),
        new("A nextChar that does not exist", "char c = input.nextChar();", "CL2006", "input.next().charAt(0)"),
        new("An unsupported Math method", "double d = Math.floor(1.5);", "CL2006", "Math.abs"),
        new("A calculation thrown away", "Math.sqrt(4);", "CL2007", "Store the result"),
        new("A long from Math.round", "int x = Math.round(2.5);", "CL3003", "(int)"),
        new("The same case twice", "switch (1) {\ncase 1: break;\ncase 1: break;\n}", "CL3015", "different value"),
        new("A case that is not constant", "int n = 1;\nswitch (1) {\ncase n: break;\n}", "CL3016", "final"),
        new("Printing a whole array", "int[] a = { 1 };\nSystem.out.println(a);", "CL3007", "a[0]"),
        new("Array not created", "int[] a;", "CL3007", "new int[5]"),
        new("Index on a single value", "int x = 1;\nSystem.out.println(x[0]);", "CL3008", "Remove the brackets"),
        new("Length of text", "String s = \"a\";\nSystem.out.println(s.length);", "CL3008", "length()"),

        new("Changing a final variable", "final int max = 10;\nmax = 11;", "CL3009", "final"),
        new("Value never given", "int x;\nSystem.out.println(x);", "CL3010", "on every path"),
        new("Code after an endless loop", "while (true) { }\nSystem.out.println(1);", "CL3011", "loop"),
        new("Scanner without the import",
            "public class Main { public static void main(String[] args) { Scanner in = new Scanner(System.in); } }",
            "CL3012", "import java.util.Scanner;"),

        new("A method that may return nothing",
            "public class Main { public static void main(String[] args) { }\n" +
            "static int sign(int n) {\n    if (n > 0) {\n        return 1;\n    }\n} }",
            "CL3017", "every path"),

        // While running
        new("A method that never stops calling itself",
            "public class Main { public static void main(String[] args) { down(1); }\n" +
            "static void down(int n) {\n    down(n + 1);\n} }",
            "CL4015", "stop calling itself"),
        new("Division by zero", "int zero = 0;\nSystem.out.println(1 / zero);", "CL4002", "not zero"),
        new("Index outside the array", "int[] a = { 1, 2 };\nSystem.out.println(a[2]);", "CL4004", "Valid indexes are 0 to 1"),
        new("Index outside a one-element array", "int[] a = { 1 };\nSystem.out.println(a[1]);", "CL4004", "The only valid index is 0"),
        new("Text grows too long", "String s = \"0123456789\";\nwhile (true) {\n    s += s;\n}", "CL4005",
            "keeps adding"),
        new("Endless loop", "while (true) { }", "CL4006", "loop"),
        new("Too much output",
            "String s = \"0123456789\";\nfor (int i = 0; i < 6; i++) {\n    s += s;\n}\nwhile (true) {\n    System.out.println(s);\n}",
            "CL4007", "prints more often"),
        new("Array with a negative length", "int n = -1;\nint[] a = new int[n];", "CL4008", "0 to 100"),
        new("Input of the wrong kind", "int n = input.nextInt();", "CL4009", "Reset", "ten"),
        new("Too much text stored",
            "String s = \"0123456789\";\nfor (int i = 0; i < 6; i++) {\n    s += s;\n}\nwhile (true) {\n    String copy = s;\n}",
            "CL4010", "remembered"),
        new("Empty line for a number", "int n = input.nextInt();", "CL4011", "send it", ""),
        new("A position outside a text", "String s = \"abc\";\nchar c = s.charAt(3);", "CL4014", "0 to 2"),
        new("switch on a null String", "String[] s = new String[1];\nswitch (s[0]) {\ndefault: break;\n}", "CL4013",
            "before you use it"),
        new("Reading after close", "input.close();\nint n = input.nextInt();", "CL4012", "last time you read")
    ];
}
