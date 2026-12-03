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
            ["1", "2", "3"], "3\n2\n1\n")
    ];
}
