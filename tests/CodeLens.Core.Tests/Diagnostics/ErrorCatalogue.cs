using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;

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
        var compiled = Compiler.Compile(Source);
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
            return session.Current.Pending?.Rejection is { } rejection ? [rejection] : [];
        }

        return session.Current.Error is { } error ? [error] : [];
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
        new("Pascal-style assignment", "x := 1;", "CL1001", "Use = to assign"),
        new("Missing closing quote", "print(\"a);", "CL1002", "Add \""),
        new("Unknown escape", "print(\"a\\q\");", "CL1003", "\\n"),
        new("Unclosed comment", "/* open", "CL1004", "*/"),
        new("Huge number", "print(99999999999999999999);", "CL1005", "smaller number"),
        new("Very long name", $"int {new string('a', 65)} = 1;", "CL1006", "shorter name"),
        new("Single quotes", "print('a');", "CL1007", "double quotes"),
        new("Program too long", "//" + new string('x', 10_000), "CL1008", "Shorten"),
        new("Text literal too long", $"print(\"{new string('x', 1001)}\");", "CL1009", "shorter"),

        // Grammar
        new("Missing semicolon", "int x = 5\nprint(x);", "CL2001", "End the statement with ;"),
        new("Condition without parentheses", "int x = 5;\nif x > 0 { }", "CL2001", "parentheses"),
        new("The word and", "bool a = true;\nif (a and a) { }", "CL2001", "&&"),
        new("The word or", "bool a = true;\nif (a or a) { }", "CL2001", "||"),
        new("The word not", "bool a = true;\nif (not a) { }", "CL2001", "Write ! for not"),
        new("= in a condition", "int x = 1;\nif (x = 1) { }", "CL2001", "=="),
        new("Missing )", "if (true {\n}", "CL2001", "matching )"),
        new("Missing }", "while (true) {\nprint(1);", "CL2001", "matching }"),
        new("Square brackets for a list", "int[] a = [1, 2];", "CL2002", "{ 1, 2 }"),
        new("=+ instead of +=", "int x = 1;\nx =+ 1;", "CL2002", "+="),
        new("=> instead of >=", "int x = 1;\nx => 3;", "CL2002", ">="),
        new("Missing value", "print(1 + );", "CL2002", "variable name"),
        new("Extra }", "}", "CL2003", "no {"),
        new("Double semicolon", "int x = 5;;", "CL2003", "extra ;"),
        new("else on its own", "else { }", "CL2003", "after the }"),
        new("Body without braces", "if (true)\n    print(1);", "CL2004", "between { and }"),
        new("Semicolon after a condition", "if (true); { }", "CL2004", "Remove the ;"),
        new("The word then", "if (1 == 1) then { }", "CL2004", "no 'then'"),
        new("else with a condition", "if (true) { } else (false) { }", "CL2004", "else if"),
        new("Input inside a calculation", "int s = readInt() + 1;", "CL2005", "Read into a variable"),
        new("var", "var x = 1;", "CL2006", "int, double, bool or string"),
        new("Capital String", "String s = \"a\";", "CL2006", "Write string"),
        new("boolean", "boolean b = true;", "CL2006", "Write bool"),
        new("float", "float f = 1.5;", "CL2006", "Use double"),
        new("foreach", "foreach (int x in a) { }", "CL2006", "for loop"),
        new("Defining a function", "def f()", "CL2006", "no functions"),
        new("Capital Print", "Print(1);", "CL2006", "Did you mean print"),
        new("println", "println(1);", "CL2006", "print(value)"),
        new("Capital ReadInt", "int n = ReadInt();", "CL2006", "Did you mean readInt"),
        new("ReadLine", "int n = ReadLine();", "CL2006", "readInt()"),
        new("elif", "int x = 0;\nif (x > 0) { } elif (x < 0) { }", "CL2006", "else if"),
        new("Calling an unknown function", "sqrt(4);", "CL2006", "no functions"),
        new("Console.WriteLine", "Console.WriteLine(1);", "CL2006", "print(value)"),
        new("System.out.println", "System.out.println(1);", "CL2006", "print(value)"),
        new("Length with parentheses", "int[] a = { 1 };\nprint(a.Length());", "CL2006", "without parentheses"),
        new("ToString", "int x = 1;\nprint(x.ToString());", "CL2006", "\"\" + x"),
        new("Commas in a for header", "for (int i = 0, i < 3, i++) { }", "CL2006", "separated by ;"),
        new("Cast", "int x = (int) 2.5;", "CL2006", "no casts"),
        new("Block on its own", "{ print(1); }", "CL2006", "Blocks belong"),
        new("Two-dimensional array", "int[][] g;", "CL2006", "one pair of brackets"),
        new("Brackets after the name", "int a[] = new int[1];", "CL2006", "int[] a"),
        new("++ before the name", "int x = 1;\n++x;", "CL2006", "x++;"),
        new("++ inside an expression", "int x = 1;\nint y = x++;", "CL2006", "own line"),
        new("Empty array list", "int[] a = { };", "CL2006", "{ 1, 2 }"),
        new("A value on its own", "int x = 1;\nx;", "CL2007", "Assign"),
        new("Reserved word as a name", "int if = 1;", "CL2008", "different name"),
        new("Number too large for int", "print(3000000000);", "CL2009", "smaller number"),
        new("Nested too deeply", $"print({new string('(', 70)}1{new string(')', 70)});", "CL2010", "Split"),

        // Names and types
        new("Misspelled name", "int total = 0;\ntotl += 1;", "CL3001", "Did you mean 'total'"),
        new("Used after its block", "if (true) {\n    int y = 1;\n}\nprint(y);", "CL3001", "inside a block"),
        new("Capital True", "bool b = True;", "CL3001", "small letters"),
        new("Never declared", "print(hello);", "CL3001", "Declare it"),
        new("Declared twice", "int x = 1;\nint x = 2;", "CL3002", "without writing the type"),
        new("Quoted number", "int x = \"5\";", "CL3003", "Remove the quotes"),
        new("Number into text", "string s = 5;", "CL3003", "\"\" + "),
        new("Decimal into int", "int x = 2.5;", "CL3003", "double variable"),
        new("Number into bool", "bool b = 1;", "CL3003", "true, false"),
        new("bool into int", "int x = true;", "CL3003", "bool variable"),
        new("List into a single value", "int x = { 1 };", "CL3003", "int[]"),
        new("&& with numbers", "bool b = 1 && 2;", "CL3004", "true or false"),
        new("Ordering text", "bool b = \"a\" < \"b\";", "CL3004", "Only numbers"),
        new("Comparing different types", "bool b = 1 == \"1\";", "CL3004", "same type"),
        new("Arithmetic on bool", "int x = true * 2;", "CL3004", "joins text"),
        new("Minus on bool", "print(-true);", "CL3004", "Only numbers"),
        new("! on a number", "print(!1);", "CL3004", "true or false"),
        new("++ on bool", "bool b = true;\nb++;", "CL3004", "int or double"),
        new("Number as a condition", "int x = 1;\nif (x) { }", "CL3005", "x > 0"),
        new("Text as a condition", "string s = \"a\";\nif (s) { }", "CL3005", "s == \"yes\""),
        new("break outside a loop", "break;", "CL3006", "inside the braces"),
        new("Printing a whole array", "int[] a = { 1 };\nprint(a);", "CL3007", "a[0]"),
        new("Array not created", "int[] a;", "CL3007", "new int[5]"),
        new("Index on a single value", "int x = 1;\nprint(x[0]);", "CL3008", "Remove the brackets"),
        new("Length of text", "string s = \"a\";\nprint(s.Length);", "CL3008", "no length"),

        // While running
        new("Value never given", "int x;\nprint(x);", "CL4001", "Assign a value"),
        new("Division by zero", "print(1 / 0);", "CL4002", "not zero"),
        new("int overflow", "int x = 2147483647;\nx++;", "CL4003", "Use a double"),
        new("double overflow", "double d = 1.0;\nwhile (true) {\n    d *= 1000000000000.0;\n}", "CL4003",
            "keeps multiplying"),
        new("Index outside the array", "int[] a = { 1, 2 };\nprint(a[2]);", "CL4004", "Valid indexes are 0 to 1"),
        new("Index outside a one-element array", "int[] a = { 1 };\nprint(a[1]);", "CL4004", "The only valid index is 0"),
        new("Text grows too long", "string s = \"0123456789\";\nwhile (true) {\n    s += s;\n}", "CL4005",
            "keeps adding"),
        new("Endless loop", "while (true) { }", "CL4006", "loop"),
        new("Too much output",
            "string s = \"0123456789\";\nfor (int i = 0; i < 6; i++) {\n    s += s;\n}\nwhile (true) {\n    print(s);\n}",
            "CL4007", "prints more often"),
        new("Array of no elements", "int[] a = new int[0];", "CL4008", "1 to 100"),
        new("Input of the wrong kind", "int n = readInt();", "CL4009", "whole number", "ten"),
        new("Too much text stored",
            "string s = \"0123456789\";\nfor (int i = 0; i < 6; i++) {\n    s += s;\n}\nwhile (true) {\n    string copy = s;\n}",
            "CL4010", "remembered")
    ];
}
