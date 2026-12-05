using System.Collections.Immutable;

namespace CodeLens.Web.Library;

/// <summary>Small tasks, easiest first. LibraryTests runs every starter and solution.</summary>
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
            ["7"], "Enter a number:\nodd\n"),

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
            ["4"], "10\n"),

        new("fix-the-loop", "Loops", "Fix the endless loop",
            "This loop should print 1, 2 and 3, but it never ends. Find out why and repair it.",
            "Step through a few rounds and watch the value of i in the Memory panel.",
            JavaTemplate.Program("""
            int i = 1;
            while (i <= 3) {
                System.out.println(i);
            }
            """),
            JavaTemplate.Program("""
            int i = 1;
            while (i <= 3) {
                System.out.println(i);
                i++;
            }
            """),
            [], "1\n2\n3\n"),

        new("smallest", "Arrays", "Smallest value",
            "Print the smallest value in the array.",
            "Compare each element with the smallest one found so far.",
            JavaTemplate.Program("""
            int[] values = { 8, 3, 11, 6 };
            int smallest = values[0];
            // Look at the other elements and keep the smallest.
            System.out.println(smallest);
            """),
            JavaTemplate.Program("""
            int[] values = { 8, 3, 11, 6 };
            int smallest = values[0];
            for (int i = 1; i < values.length; i++) {
                if (values[i] < smallest) {
                    smallest = values[i];
                }
            }
            System.out.println(smallest);
            """),
            [], "3\n"),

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
            ["1", "2", "3"], "3\n2\n1\n"),

        new("larger", "Methods", "Write a method",
            "Finish the method larger so that it returns the bigger of its two numbers.",
            "Compare a with b, and use return in both cases.",
            JavaTemplate.Program("""
            System.out.println(larger(3, 9));
            System.out.println(larger(7, 2));
            """, """
            static int larger(int a, int b) {
                // Return the bigger of a and b.
                return a;
            }
            """),
            JavaTemplate.Program("""
            System.out.println(larger(3, 9));
            System.out.println(larger(7, 2));
            """, """
            static int larger(int a, int b) {
                if (a > b) {
                    return a;
                }
                return b;
            }
            """),
            [], "9\n7\n"),

        new("double-all", "References", "Change an array in a method",
            "Finish the method doubleAll so that every element of the array becomes twice as big.",
            "The method receives a reference, so writing into values changes the array main sees.",
            JavaTemplate.Program("""
            int[] numbers = { 1, 2, 3 };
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
            int[] numbers = { 1, 2, 3 };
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
            [], "2\n4\n6\n")
    ];
}
