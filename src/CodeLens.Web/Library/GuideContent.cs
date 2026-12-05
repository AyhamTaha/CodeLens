using System.Collections.Immutable;

namespace CodeLens.Web.Library;

/// <summary>The guide for students. It summarizes docs/JAVA_SPECIFICATION.md.</summary>
public static class GuideContent
{
    public static ImmutableArray<GuideSection> Sections { get; } =
    [
        new("program", "The shape of a program",
            [
                "Statements are written inside methods, which are inside a class. The program starts at the " +
                "first line of main.",
                "Every statement ends with ;. Braces { } group lines. Capital letters matter.",
                "// starts a comment to the end of the line. /* ... */ is a comment that can span lines."
            ],
            JavaTemplate.Program("""
            // Java runs these lines from top to bottom.
            System.out.println("Hello");
            """), []),

        new("variables", "Variables and types",
            [
                "The types are int (whole numbers), double (numbers with decimals), boolean (true or false), " +
                "char (one character, in single quotes) and String (text).",
                "Declare a variable with its type. It must have a value on every path before it is read.",
                "A char can be stored in an int or a double, and an int in a double. Other changes need a " +
                "cast: (int), (double) or (char).",
                "final makes a variable that cannot be changed.",
                "Types are checked before the program runs."
            ],
            JavaTemplate.Program("""
            int count;
            count = 3;
            double price = 2.5;
            boolean open = true;
            final String LABEL = "Total: ";
            System.out.println(LABEL + count * price);
            System.out.println(open);
            """), []),

        new("operators", "Operators",
            [
                "Arithmetic: + - * / %. Dividing two int values drops the fraction. Dividing an int by zero " +
                "throws an exception.",
                "An int that grows past its largest value wraps around to the smallest.",
                "Comparison: == != < <= > >=. Logic: && (and), || (or), ! (not).",
                "+ joins text when either side is a String. A char in arithmetic counts as its number.",
                "condition ? first : second gives the first value when the condition is true, otherwise the " +
                "second.",
                "Shorthand: += -= *= /= %= ++ --. For now ++ and -- are whole statements, not parts of an " +
                "expression."
            ],
            JavaTemplate.Program("""
            int a = 7;
            a += 3;
            a--;
            System.out.println(a / 2);
            System.out.println(a % 2 == 1 && a > 5);
            """), []),

        new("text", "Characters and text",
            [
                "A String has length(), charAt(i), substring(begin) and substring(begin, end), indexOf(x), " +
                "toUpperCase(), toLowerCase(), equals(other) and equalsIgnoreCase(other).",
                "Positions start at 0. substring stops just before end.",
                "A String never changes: the methods give a new value, which you have to keep.",
                "Compare text with equals. == asks something else: whether both sides are the same String " +
                "object."
            ],
            JavaTemplate.Program("""
            String name = "Sam";
            char first = name.charAt(0);
            System.out.println(first);
            System.out.println(name.toUpperCase() + " " + name.indexOf('m'));
            System.out.println(name.equals("Sam"));
            """), []),

        new("math", "Casts and Math",
            [
                "(int) drops the fraction. (double) a / b divides as decimals. (char) turns a number into " +
                "a character.",
                "Math has abs, max, min, pow, sqrt and round.",
                "pow and sqrt give a double. round of a double gives a long, so write (int) Math.round(x) " +
                "to keep it in an int."
            ],
            JavaTemplate.Program("""
            double d = 7.8;
            System.out.println((int) d);
            System.out.println((int) Math.round(d));
            System.out.println(Math.max(3, 9) + " " + Math.abs(-4));
            System.out.println(Math.pow(2, 3));
            """), []),

        new("output", "Output",
            [
                "System.out.println(value); writes a value and ends the line. System.out.println(); only ends " +
                "the line.",
                "System.out.print(value); writes without ending the line."
            ],
            JavaTemplate.Program("""
            System.out.print("1, ");
            System.out.print("2, ");
            System.out.println(3);
            """), []),

        new("input", "Input with Scanner",
            [
                "Write import java.util.Scanner; above the class and create one: Scanner input = new " +
                "Scanner(System.in);",
                "input.nextInt(), input.nextDouble(), input.nextBoolean() and input.next() take the next word. " +
                "input.nextLine() takes the rest of the line.",
                "A reading call must be the whole right-hand side: int n = input.nextInt(); is allowed, " +
                "input.nextInt() + 1 is not.",
                "input.nextLine(); on its own line reads the rest of the line and throws it away. " +
                "input.close(); ends reading.",
                "There is no nextChar(). char c = input.next().charAt(0); reads a word and keeps its first " +
                "character.",
                "As in Java, a word of the wrong kind stops the program with InputMismatchException."
            ],
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int width = input.nextInt();
            double height = input.nextDouble();
            System.out.println(width * height);
            """), ["4 2.5"]),

        new("decisions", "if and else",
            [
                "The condition must be true or false.",
                "CodeLens requires braces around every body of if, else and loops."
            ],
            JavaTemplate.Program("""
            int n = -4;
            if (n > 0) {
                System.out.println("positive");
            } else if (n < 0) {
                System.out.println("negative");
            } else {
                System.out.println("zero");
            }
            """), []),

        new("switch", "switch",
            [
                "switch works with an int, a char or a String. Each case needs a different constant value.",
                "Execution starts at the matching case and runs downwards until break, also into the cases " +
                "below.",
                "default is used when no case matches. The arrow form, case 1 ->, is not supported."
            ],
            JavaTemplate.Program("""
            char grade = 'B';
            switch (grade) {
                case 'A':
                case 'B':
                    System.out.println("Good");
                    break;
                default:
                    System.out.println("Keep going");
            }
            """), []),

        new("loops", "Loops",
            [
                "while checks its condition, then runs its body, and repeats.",
                "do { } while (condition); runs the body first, so it runs at least once.",
                "for has a start, a condition and an update in its first line.",
                "break leaves the loop (inside a switch, only the switch). continue goes on to the next round.",
                "A variable declared inside a block exists only inside that block."
            ],
            JavaTemplate.Program("""
            for (int i = 0; i < 10; i++) {
                if (i == 2) {
                    continue;
                }
                if (i == 4) {
                    break;
                }
                System.out.println(i);
            }
            int left = 2;
            do {
                left--;
            } while (left > 0);
            """), []),

        new("arrays", "Arrays",
            [
                "An array has a fixed length. It is created in a declaration or an assignment.",
                "new int[3] starts with zeros (0.0, false, the character number 0 or null for the other types).",
                "Elements are numbered from 0 to length - 1. Any other index throws " +
                "ArrayIndexOutOfBoundsException.",
                "A variable holds a reference to an array. See References.",
                "for (int x : a) { } runs its body once for each element, in order. x is a copy: assigning " +
                "to it does not change the array.",
                "int[][] grid = new int[2][3]; makes a two-dimensional array: an array of 2 rows, each an " +
                "array of its own with 3 elements. grid[1][2] is element 2 of row 1, and grid[1].length is the " +
                "length of that row.",
                "Between braces the rows may have different lengths: { { 1, 2 }, { 3 } }. A row is an array, so " +
                "int[] row = grid[0]; leads to the row itself, not to a copy.",
                "An array holds at most 100 elements, and a new two-dimensional one at most 100 rows and " +
                "1,000 elements in all.",
                "Printing a whole array is not supported: print its elements one by one."
            ],
            JavaTemplate.Program("""
            int[] a = new int[3];
            String[] days = { "Mon", "Tue" };
            a[0] = 5;
            a[1] += a[0];
            System.out.println(a[1] + a.length);
            for (String day : days) {
                System.out.println(day);
            }
            int[][] grid = new int[2][3];
            grid[1][2] = 7;
            System.out.println(grid[1][2] + grid[0].length);
            """), []),

        new("methods", "Methods",
            [
                "Write your own methods in the class, next to main, with the word static: static int " +
                "square(int x) { return x * x; }",
                "The parameters are new variables that receive copies of the arguments. A method does not " +
                "see the variables of main.",
                "A method with a type must return a value on every path. A void method returns nothing, and " +
                "return; leaves it early.",
                "A method may call itself (recursion). At most 100 calls may be waiting for each other.",
                "Two methods cannot have the same name, and only main can read input."
            ],
            JavaTemplate.Program("""
            greet("Sam");
            System.out.println(sum(4));
            """, """
            static void greet(String name) {
                System.out.println("Hello " + name);
            }

            static int sum(int n) {
                if (n == 0) {
                    return 0;
                }
                return n + sum(n - 1);
            }
            """), []),

        new("references", "References",
            [
                "Arrays and Strings are objects in the heap. A variable holds a reference to one.",
                "b = a copies the reference: both names lead to the same array, and a change through one is " +
                "seen through the other. A method that receives an array can change it.",
                "== between arrays or Strings asks whether both sides are the same object, not whether the " +
                "contents are equal.",
                "Equal text written in the program is one shared object. Text joined while the program runs " +
                "is a new object."
            ],
            JavaTemplate.Program("""
            int[] a = { 1, 2 };
            int[] b = a;
            b[0] = 9;
            System.out.println(a[0]);
            System.out.println(a == b);
            """), []),

        new("not-supported", "Not supported yet",
            [
                "CodeLens runs the beginning of Java, not the whole language. It reads your program itself; it " +
                "does not use a Java compiler.",
                "Not yet: your own classes and objects, two methods with the same name, variables outside " +
                "methods, ArrayList, long, float, var, printf, arrays with three or more dimensions, " +
                "new int[3][] without a length for the rows, and exception handling.",
                "Programs cannot reach files, the network or other programs."
            ],
            null, [])
    ];
}
