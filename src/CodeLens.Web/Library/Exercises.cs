using System.Collections.Immutable;
using CodeLens.Core.Checking;

namespace CodeLens.Web.Library;

/// <summary>Small tasks, easiest first. LibraryTests checks every starter and solution.</summary>
public static class Exercises
{
    public static ImmutableArray<Exercise> All { get; } =
    [
        new("even-or-odd", "Decisions", "Even or odd",
            "Read a whole number and print even or odd.",
            "n % 2 is the remainder after dividing n by 2.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            System.out.println("Enter a number:");
            int n = input.nextInt();
            // Print "even" or "odd" below.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            System.out.println("Enter a number:");
            int n = input.nextInt();
            if (n % 2 == 0) {
                System.out.println("even");
            } else {
                System.out.println("odd");
            }
            """),
            ["7"], "Enter a number:\nodd\n",
            [
                Case("Enter a number:\neven\n", "10"),
                Case("Enter a number:\neven\n", "0"),
                Case("Enter a number:\nodd\n", "-3")
            ]),

        new("sum-to-n", "Loops", "Add up to n",
            "Read a number n and print the sum of all whole numbers from 1 to n.",
            "A for loop can visit 1, 2, 3 and so on up to n. Add each one to sum.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            int sum = 0;
            // Add every number from 1 to n into sum.
            System.out.println(sum);
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            int sum = 0;
            for (int i = 1; i <= n; i++) {
                sum += i;
            }
            System.out.println(sum);
            """),
            ["4"], "10\n", [Case("1\n", "1"), Case("55\n", "10"), Case("0\n", "0")]),

        new("fix-the-loop", "Loops", "Fix the endless loop",
            "This loop should read n and print the numbers from 1 to n, but it never ends. Find out why " +
            "and repair it.",
            "Step through a few rounds and watch the value of i in the Memory panel.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            int i = 1;
            while (i <= n) {
                System.out.println(i);
            }
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            int i = 1;
            while (i <= n) {
                System.out.println(i);
                i++;
            }
            """),
            ["3"], "1\n2\n3\n", [Case("1\n", "1"), Case("1\n2\n3\n4\n5\n", "5")]),

        new("smallest", "Arrays", "Smallest value",
            "The program reads four numbers into an array. Print the smallest one.",
            "Compare each element with the smallest one found so far.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] values = new int[4];
            for (int i = 0; i < values.length; i++) {
                values[i] = input.nextInt();
            }
            int smallest = values[0];
            // Look at the other elements and keep the smallest.
            System.out.println(smallest);
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] values = new int[4];
            for (int i = 0; i < values.length; i++) {
                values[i] = input.nextInt();
            }
            int smallest = values[0];
            for (int i = 1; i < values.length; i++) {
                if (values[i] < smallest) {
                    smallest = values[i];
                }
            }
            System.out.println(smallest);
            """),
            ["8", "3", "11", "6"], "3\n",
            [Case("1\n", "1", "5", "9", "7"), Case("2\n", "9", "8", "7", "2"), Case("-9\n", "-4", "-9", "-1", "-2")]),

        new("backwards", "Arrays", "Print backwards",
            "The program reads three numbers into an array. Print them from last to first.",
            "Start at index a.length - 1 and count down to 0.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] a = new int[3];
            for (int i = 0; i < a.length; i++) {
                a[i] = input.nextInt();
            }
            // Print the elements from last to first.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] a = new int[3];
            for (int i = 0; i < a.length; i++) {
                a[i] = input.nextInt();
            }
            for (int i = a.length - 1; i >= 0; i--) {
                System.out.println(a[i]);
            }
            """),
            ["1", "2", "3"], "3\n2\n1\n",
            [Case("8\n7\n7\n", "7", "7", "8"), Case("5\n0\n-1\n", "-1", "0", "5")]),

        new("larger", "Methods", "Write a method",
            "The program reads two numbers. Finish the method larger so that it returns the bigger one.",
            "Compare a with b, and use return in both cases.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int first = input.nextInt();
            int second = input.nextInt();
            System.out.println(larger(first, second));
            """, """
            static int larger(int a, int b) {
                // Return the bigger of a and b.
                return a;
            }
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int first = input.nextInt();
            int second = input.nextInt();
            System.out.println(larger(first, second));
            """, """
            static int larger(int a, int b) {
                if (a > b) {
                    return a;
                }
                return b;
            }
            """),
            ["3", "9"], "9\n", [Case("7\n", "7", "2"), Case("5\n", "5", "5"), Case("-3\n", "-8", "-3")]),

        new("double-all", "References", "Change an array in a method",
            "The program reads three numbers into an array. Finish the method doubleAll so that every " +
            "element becomes twice as big.",
            "The method receives a reference, so writing into values changes the array main sees.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] numbers = new int[3];
            for (int i = 0; i < numbers.length; i++) {
                numbers[i] = input.nextInt();
            }
            doubleAll(numbers);
            for (int i = 0; i < numbers.length; i++) {
                System.out.println(numbers[i]);
            }
            """, """
            static void doubleAll(int[] values) {
                // Make every element twice as big.
            }
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] numbers = new int[3];
            for (int i = 0; i < numbers.length; i++) {
                numbers[i] = input.nextInt();
            }
            doubleAll(numbers);
            for (int i = 0; i < numbers.length; i++) {
                System.out.println(numbers[i]);
            }
            """, """
            static void doubleAll(int[] values) {
                for (int i = 0; i < values.length; i++) {
                    values[i] *= 2;
                }
            }
            """),
            ["1", "2", "3"], "2\n4\n6\n",
            [Case("0\n-10\n14\n", "0", "-5", "7"), Case("200\n2\n18\n", "100", "1", "9")])
    ];

    private static TestCase Case(string expected, params string[] inputs) => new([.. inputs], expected);
}
