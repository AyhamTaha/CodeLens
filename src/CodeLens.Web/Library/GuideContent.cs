using System.Collections.Immutable;

namespace CodeLens.Web.Library;

/// <summary>The language guide. It summarizes docs/LANGUAGE_SPECIFICATION.md for students.</summary>
public static class GuideContent
{
    public static ImmutableArray<GuideSection> Sections { get; } =
    [
        new("variables", "Variables and types",
            [
                "The types are int (whole numbers), double (numbers with decimals), bool (true or false) and string (text).",
                "Declare a variable with its type. It can be given a value now or later; reading it before that is an error.",
                "An int can be stored in a double. There are no other automatic conversions.",
                "Types are checked before the program runs."
            ],
            """
            int count;
            count = 3;
            double price = 2.5;
            bool open = true;
            string label = "Total: ";
            print(label + count * price);
            print(open);
            """, []),

        new("operators", "Operators",
            [
                "Arithmetic: + - * / %. Dividing two int values drops the fraction. Dividing by zero is an error.",
                "Comparison: == != < <= > >=. Logic: && (and), || (or), ! (not).",
                "+ joins text when either side is a string.",
                "Shorthand: += -= *= /= %= ++ --. ++ and -- are whole statements, not parts of an expression."
            ],
            """
            int a = 7;
            a += 3;
            a--;
            print(a / 2);
            print(a % 2 == 1 && a > 5);
            """, []),

        new("output", "Output",
            ["print(value) writes a value and ends the line.", "write(value) writes without ending the line."],
            """
            write("1, ");
            write("2, ");
            print(3);
            """, []),

        new("input", "Input",
            [
                "readInt(), readDouble(), readBool() and readString() wait for a value from the Input panel.",
                "A reading call must be the whole right-hand side: int n = readInt(); is allowed, readInt() + 1 is not.",
                "int: digits with an optional sign. double: the same with an optional dot for decimals. bool: true or false.",
                "string: exactly what you type, including spaces. It may be empty.",
                "Text of the wrong kind is refused and you are asked again."
            ],
            """
            int width = readInt();
            double height = readDouble();
            print(width * height);
            """, ["4", "2.5"]),

        new("decisions", "if and else",
            ["The condition must be a bool.", "Braces are required around every body."],
            """
            int n = -4;
            if (n > 0) {
                print("positive");
            } else if (n < 0) {
                print("negative");
            } else {
                print("zero");
            }
            """, []),

        new("loops", "Loops",
            [
                "while repeats as long as its condition is true.",
                "for has a start, a condition and an update in its first line.",
                "break leaves the loop. continue goes on to the next round.",
                "A variable declared inside a block exists only inside that block."
            ],
            """
            for (int i = 0; i < 10; i++) {
                if (i == 2) {
                    continue;
                }
                if (i == 4) {
                    break;
                }
                print(i);
            }
            int left = 2;
            while (left > 0) {
                left--;
            }
            """, []),

        new("arrays", "Arrays",
            [
                "An array has one dimension and a fixed length, and is created where it is declared.",
                "new int[3] starts with zeros (0.0, false or empty text for the other types).",
                "Elements are numbered from 0 to Length - 1. Any other index is an error.",
                "A whole array cannot be printed, compared or assigned to another variable."
            ],
            """
            int[] a = new int[3];
            string[] days = { "Mon", "Tue" };
            a[0] = 5;
            a[1] += a[0];
            print(a[1] + a.Length);
            print(days[1]);
            """, []),

        new("not-supported", "Not part of the language",
            [
                "CodeLens runs a small teaching language with C#-like syntax. It is not C#.",
                "There are no functions, classes, objects, char, decimal, var, casts, ?:, switch, do, foreach, " +
                "multi-dimensional arrays, string methods, exceptions or Console.WriteLine.",
                "Programs cannot reach files, the network or other programs."
            ],
            null, [])
    ];
}
