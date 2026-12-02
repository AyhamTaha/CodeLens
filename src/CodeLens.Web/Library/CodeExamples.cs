using System.Collections.Immutable;
using CodeLens.Core.Diagnostics;

namespace CodeLens.Web.Library;

/// <summary>The built-in examples, in teaching order. LibraryTests runs every one.</summary>
public static class CodeExamples
{
    public static ImmutableArray<CodeExample> All { get; } =
    [
        new("variables", "Variables", "Variables and types",
            "A declaration creates a variable with a type, and the type never changes. Assigning gives " +
            "the same variable a new value. In the Memory panel, the row that just changed is marked " +
            "and shows the old value.",
            """
            // Each variable has a name, a type and a value.
            int age = 19;
            double height = 1.75;
            bool enrolled = true;
            string name = "Sam";

            age = age + 1;
            print(name + " is " + age);
            print(height);
            print(enrolled);
            """,
            [], "Sam is 20\n1.75\ntrue\n"),

        new("arithmetic", "Arithmetic", "Whole and decimal division",
            "Dividing one int by another drops the fraction, and % gives the remainder. If either side " +
            "is a double, the result keeps the fraction. An int can be stored in a double, but a double " +
            "cannot be stored in an int.",
            """
            int total = 17;
            int people = 5;

            print(total / people);
            print(total % people);

            double exact = total;
            print(exact / people);
            """,
            [], "3\n2\n3.4\n"),

        new("input", "Input and output", "Ask and answer",
            "A reading line stops the program until you send a value in the Input panel. The text must " +
            "fit the type: readInt accepts only a whole number. The parentheses around age + 1 matter: " +
            "without them, + would join the digits onto the text.",
            """
            print("What is your name?");
            string name = readString();
            print("How old are you?");
            int age = readInt();
            print(name + " will be " + (age + 1) + " next year.");
            """,
            ["Sam", "19"], "What is your name?\nHow old are you?\nSam will be 20 next year.\n"),

        new("grades", "Decisions", "if, else if and else",
            "Conditions are checked from the top. The first one that is true runs its block, and the " +
            "rest are skipped. Each check is a step of its own, so you can see which ones were made.",
            """
            print("Enter a score from 0 to 100:");
            int score = readInt();

            if (score >= 90) {
                print("Excellent");
            } else if (score >= 50) {
                print("Pass");
            } else {
                print("Fail");
            }
            """,
            ["72"], "Enter a score from 0 to 100:\nPass\n"),

        new("countdown", "Loops", "Counting down with while",
            "The condition is checked before every round, including the first. The loop ends the first " +
            "time the check is false, so something inside it has to move the condition towards false.",
            """
            int count = 3;
            while (count > 0) {
                print(count);
                count--;
            }
            print("Go!");
            """,
            [], "3\n2\n1\nGo!\n"),

        new("table", "Loops", "A times table with for",
            "The first line of a for loop holds a starting statement, a condition and an update. The " +
            "start runs once. Then each round is: check, body, update. The variable i belongs to the loop.",
            """
            int n = 3;
            for (int i = 1; i <= 5; i++) {
                print(n + " x " + i + " = " + (n * i));
            }
            """,
            [], "3 x 1 = 3\n3 x 2 = 6\n3 x 3 = 9\n3 x 4 = 12\n3 x 5 = 15\n"),

        new("skip-and-stop", "Loops", "continue and break",
            "continue skips the rest of this round and goes on to the update. break leaves the loop at " +
            "once. Here negative numbers are skipped, and a zero ends the loop.",
            """
            int[] numbers = { 4, -2, 9, 0, 5 };
            for (int i = 0; i < numbers.Length; i++) {
                if (numbers[i] < 0) {
                    continue;
                }
                if (numbers[i] == 0) {
                    break;
                }
                print(numbers[i]);
            }
            print("Done");
            """,
            [], "4\n9\nDone\n"),

        new("largest", "Arrays", "Finding the largest value",
            "An array holds several values of one type. Indexes start at 0, so the last index is " +
            "Length - 1. In the Arrays panel, dashed cells are the ones the last step read.",
            """
            int[] values = { 12, 45, 7, 30 };
            int largest = values[0];
            for (int i = 1; i < values.Length; i++) {
                if (values[i] > largest) {
                    largest = values[i];
                }
            }
            print("Largest: " + largest);
            """,
            [], "Largest: 45\n"),

        new("average", "Arrays", "Filling an array from input",
            "new double[3] creates three elements that all start at 0. Each round asks for one value, " +
            "writes it into one element and adds it to the sum.",
            """
            double[] marks = new double[3];
            double sum = 0;
            for (int i = 0; i < marks.Length; i++) {
                print("Mark " + (i + 1) + ":");
                marks[i] = readDouble();
                sum += marks[i];
            }
            print("Average: " + sum / marks.Length);
            """,
            ["6", "7.5", "9"], "Mark 1:\nMark 2:\nMark 3:\nAverage: 7.5\n"),

        new("past-the-end", "Errors", "One step past the end",
            "This program has a mistake on purpose: <= lets i reach 3, but the last index is 2. Run it, " +
            "read the error, then press Previous to look at the moments before it.",
            """
            int[] a = { 1, 2, 3 };
            for (int i = 0; i <= a.Length; i++) {
                print(a[i]);
            }
            """,
            [], "1\n2\n3\n", DiagnosticCodes.IndexOutOfRange)
    ];
}
