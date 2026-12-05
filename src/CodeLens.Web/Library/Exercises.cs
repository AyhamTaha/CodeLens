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

        new("count-passing", "Arrays", "Count the passing marks",
            "The program reads five marks into an array. Print how many of them are 60 or more.",
            "Start a counter at 0 and add 1 for each mark that passes. 60 itself passes.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] marks = new int[5];
            for (int i = 0; i < marks.length; i++) {
                marks[i] = input.nextInt();
            }
            int passed = 0;
            // Count the marks that are 60 or more.
            System.out.println(passed);
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] marks = new int[5];
            for (int i = 0; i < marks.length; i++) {
                marks[i] = input.nextInt();
            }
            int passed = 0;
            for (int i = 0; i < marks.length; i++) {
                if (marks[i] >= 60) {
                    passed++;
                }
            }
            System.out.println(passed);
            """),
            ["70", "45", "60", "30", "95"], "3\n",
            [
                Case("0\n", "1", "2", "3", "4", "5"),
                Case("5\n", "60", "61", "100", "80", "75"),
                Case("2\n", "59", "60", "0", "61", "59")
            ]),

        new("find-position", "Arrays", "Find a value",
            "The program reads five numbers into an array, then one more. Print the index where that last " +
            "number first appears in the array, or -1 if it is not there.",
            "Let position start at -1. When an element matches, keep its index and stop looking.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] a = new int[5];
            for (int i = 0; i < a.length; i++) {
                a[i] = input.nextInt();
            }
            int wanted = input.nextInt();
            int position = -1;
            // Look for wanted in the array.
            System.out.println(position);
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] a = new int[5];
            for (int i = 0; i < a.length; i++) {
                a[i] = input.nextInt();
            }
            int wanted = input.nextInt();
            int position = -1;
            for (int i = 0; i < a.length; i++) {
                if (a[i] == wanted) {
                    position = i;
                    break;
                }
            }
            System.out.println(position);
            """),
            ["4", "9", "7", "9", "2", "9"], "1\n",
            [
                Case("4\n", "4", "9", "7", "9", "2", "2"),
                Case("-1\n", "1", "2", "3", "4", "5", "8"),
                Case("0\n", "6", "1", "1", "1", "1", "6")
            ]),

        new("reverse-array", "Arrays", "Reverse an array",
            "The program reads five numbers into an array. Finish the method reverse so that it puts the " +
            "elements of that same array in the opposite order.",
            "Swap the first element with the last, the second with the one before the last, and stop at " +
            "the middle. A swap needs a third variable.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] numbers = new int[5];
            for (int i = 0; i < numbers.length; i++) {
                numbers[i] = input.nextInt();
            }
            reverse(numbers);
            for (int x : numbers) {
                System.out.println(x);
            }
            """, """
            static void reverse(int[] values) {
                // Put the elements in the opposite order.
            }
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] numbers = new int[5];
            for (int i = 0; i < numbers.length; i++) {
                numbers[i] = input.nextInt();
            }
            reverse(numbers);
            for (int x : numbers) {
                System.out.println(x);
            }
            """, """
            static void reverse(int[] values) {
                for (int i = 0; i < values.length / 2; i++) {
                    int other = values.length - 1 - i;
                    int keep = values[i];
                    values[i] = values[other];
                    values[other] = keep;
                }
            }
            """),
            ["1", "2", "3", "4", "5"], "5\n4\n3\n2\n1\n",
            [
                Case("0\n0\n1\n9\n9\n", "9", "9", "1", "0", "0"),
                Case("2\n7\n3\n7\n-1\n", "-1", "7", "3", "7", "2")
            ]),

        new("sort-five", "Arrays", "Sort from small to large",
            "The program reads five numbers into an array. Put them in order, smallest first, before they " +
            "are printed.",
            "Compare each element with its neighbour and swap them if they are in the wrong order. One " +
            "pass over the array is not enough.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] a = new int[5];
            for (int i = 0; i < a.length; i++) {
                a[i] = input.nextInt();
            }
            // Sort the array.
            for (int x : a) {
                System.out.println(x);
            }
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] a = new int[5];
            for (int i = 0; i < a.length; i++) {
                a[i] = input.nextInt();
            }
            for (int pass = 0; pass < a.length - 1; pass++) {
                for (int i = 0; i < a.length - 1 - pass; i++) {
                    if (a[i] > a[i + 1]) {
                        int keep = a[i];
                        a[i] = a[i + 1];
                        a[i + 1] = keep;
                    }
                }
            }
            for (int x : a) {
                System.out.println(x);
            }
            """),
            ["5", "2", "9", "1", "6"], "1\n2\n5\n6\n9\n",
            [
                Case("5\n6\n7\n8\n9\n", "9", "8", "7", "6", "5"),
                Case("-7\n-1\n0\n3\n3\n", "3", "-1", "3", "0", "-7"),
                Case("1\n2\n3\n4\n5\n", "1", "2", "3", "4", "5")
            ]),

        new("row-totals", "Arrays", "Total of each row",
            "The program reads six numbers into a table of 2 rows and 3 columns. Print the total of each row, " +
            "one per line.",
            "Go through the rows with one loop and along a row with a second one. Each row starts its own total.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[][] grid = new int[2][3];
            for (int i = 0; i < grid.length; i++) {
                for (int j = 0; j < grid[i].length; j++) {
                    grid[i][j] = input.nextInt();
                }
            }
            // Print the total of each row.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[][] grid = new int[2][3];
            for (int i = 0; i < grid.length; i++) {
                for (int j = 0; j < grid[i].length; j++) {
                    grid[i][j] = input.nextInt();
                }
            }
            for (int[] row : grid) {
                int total = 0;
                for (int x : row) {
                    total += x;
                }
                System.out.println(total);
            }
            """),
            ["1", "2", "3", "4", "5", "6"], "6\n15\n",
            [
                Case("10\n7\n", "10", "0", "0", "0", "0", "7"),
                Case("-6\n6\n", "-1", "-2", "-3", "3", "2", "1"),
                Case("15\n3\n", "5", "5", "5", "1", "1", "1")
            ]),

        new("diagonal", "Arrays", "Add up the diagonal",
            "The program reads nine numbers into a table of 3 rows and 3 columns. Print the total of the diagonal " +
            "that goes from the top left to the bottom right.",
            "On the diagonal, the row and the column have the same number. One loop is enough.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[][] grid = new int[3][3];
            for (int i = 0; i < grid.length; i++) {
                for (int j = 0; j < grid[i].length; j++) {
                    grid[i][j] = input.nextInt();
                }
            }
            int total = 0;
            // Add up the diagonal: the top left, the middle and the bottom right.
            System.out.println(total);
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[][] grid = new int[3][3];
            for (int i = 0; i < grid.length; i++) {
                for (int j = 0; j < grid[i].length; j++) {
                    grid[i][j] = input.nextInt();
                }
            }
            int total = 0;
            for (int i = 0; i < grid.length; i++) {
                total += grid[i][i];
            }
            System.out.println(total);
            """),
            ["1", "2", "3", "4", "5", "6", "7", "8", "9"], "15\n",
            [
                Case("27\n", "9", "0", "0", "0", "9", "0", "0", "0", "9"),
                Case("0\n", "0", "1", "1", "1", "0", "1", "1", "1", "0"),
                Case("5\n", "-4", "8", "8", "8", "2", "8", "8", "8", "7")
            ]),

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
