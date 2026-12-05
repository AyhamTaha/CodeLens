using System.Collections.Immutable;
using CodeLens.Core.Diagnostics;

namespace CodeLens.Web.Library;

/// <summary>The built-in examples, in teaching order. LibraryTests runs every one.</summary>
public static class CodeExamples
{
    public static ImmutableArray<CodeExample> All { get; } =
    [
        new("variables", "Variables", "Variables and types",
            "A declaration creates a variable with a type, and the type never changes. Assigning gives the " +
            "same variable a new value. final makes a variable that cannot be changed. In the Memory " +
            "panel, the row that just changed is marked and shows the old value.",
            JavaTemplate.Program("""
            // Each variable has a name, a type and a value.
            int age = 19;
            double height = 1.75;
            boolean enrolled = true;
            String name = "Sam";
            final int YEARS = 1;

            age = age + YEARS;
            System.out.println(name + " is " + age);
            System.out.println(height);
            System.out.println(enrolled);
            """),
            [], "Sam is 20\n1.75\ntrue\n"),

        new("arithmetic", "Arithmetic", "Whole and decimal division",
            "Dividing one int by another drops the fraction, and % gives the remainder. If either side is " +
            "a double, the result keeps the fraction. An int can be stored in a double, but Java does not " +
            "store a double in an int by itself.",
            JavaTemplate.Program("""
            int total = 17;
            int people = 5;

            System.out.println(total / people);
            System.out.println(total % people);

            double exact = total;
            System.out.println(exact / people);
            """),
            [], "3\n2\n3.4\n"),

        new("surprises", "Arithmetic", "Two surprises inside the computer",
            "An int has a fixed size: one more than the largest int wraps around to the smallest. A double " +
            "is stored in binary, so some decimal numbers are only very close to what you wrote.",
            JavaTemplate.Program("""
            int big = 2147483647;   // the largest int
            big++;
            System.out.println(big);

            double sum = 0.1 + 0.2;
            System.out.println(sum);
            System.out.println(sum == 0.3);
            """),
            [], "-2147483648\n0.30000000000000004\nfalse\n"),

        new("casting", "Arithmetic", "Casts and Math",
            "A cast such as (double) or (int) changes the type of one value. (int) drops the fraction, " +
            "while Math.round goes to the nearest whole number. Math.round gives a long, so an int needs " +
            "(int) in front of it.",
            JavaTemplate.Program("""
            int sum = 17;
            int count = 5;

            double average = (double) sum / count;
            System.out.println(average);
            System.out.println((int) average);

            int nearest = (int) Math.round(average);
            System.out.println(nearest);
            System.out.println(Math.sqrt(Math.pow(3, 2) + Math.pow(4, 2)));
            """),
            [], "3.4\n3\n3\n5.0\n"),

        new("letters", "Variables", "Characters and text",
            "A char holds one character, written in single quotes. Underneath it is a number, so " +
            "arithmetic gives its code and (char) turns a code back into a character. A String has " +
            "methods, and none of them changes the String itself.",
            JavaTemplate.Program("""
            char letter = 'a';
            System.out.println(letter + 1);
            System.out.println((char) (letter + 1));

            String word = "Beirut";
            System.out.println(word.length());
            System.out.println(word.charAt(0));
            System.out.println(word.substring(0, 3));
            System.out.println(word.toUpperCase());
            System.out.println(word);
            System.out.println(word.equals("beirut"));
            System.out.println(word.equalsIgnoreCase("beirut"));
            """),
            [], "98\nb\n6\nB\nBei\nBEIRUT\nBeirut\nfalse\ntrue\n"),

        new("input", "Input and output", "Ask and answer",
            "The Scanner reads what you type in the Input panel. A reading line waits until you send a " +
            "line. nextLine takes the whole line and nextInt takes one whole number. The parentheses " +
            "around age + 1 matter: without them, + would join the digits onto the text.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);

            System.out.println("What is your name?");
            String name = input.nextLine();
            System.out.println("How old are you?");
            int age = input.nextInt();
            System.out.println(name + " will be " + (age + 1) + " next year.");
            """),
            ["Sam", "19"], "What is your name?\nHow old are you?\nSam will be 20 next year.\n"),

        new("leftover", "Input and output", "Why nextLine seems to be skipped",
            "nextInt takes only the number and leaves the end of the line behind. The next nextLine takes " +
            "that empty rest and does not wait. Watch the Input panel: it shows what is still on the line. " +
            "The extra nextLine clears it, so that the name can be typed.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);

            System.out.println("How old are you?");
            int age = input.nextInt();
            input.nextLine();   // reads the end of the age line and throws it away

            System.out.println("What is your full name?");
            String name = input.nextLine();

            System.out.println(name + " is " + age);
            input.close();
            """),
            ["19", "Sam Haddad"], "How old are you?\nWhat is your full name?\nSam Haddad is 19\n"),

        new("grades", "Decisions", "if, else if and else",
            "Conditions are checked from the top. The first one that is true runs its block, and the rest " +
            "are skipped. Each check is a step of its own, so you can see which ones were made.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            System.out.println("Enter a score from 0 to 100:");
            int score = input.nextInt();

            if (score >= 90) {
                System.out.println("Excellent");
            } else if (score >= 50) {
                System.out.println("Pass");
            } else {
                System.out.println("Fail");
            }
            """),
            ["72"], "Enter a score from 0 to 100:\nPass\n"),

        new("menu", "Decisions", "switch and falling through",
            "switch compares one value with several cases and continues at the one that matches. Execution " +
            "then runs downwards until a break, even into the next case. Step through it with 1, which has " +
            "no break, and watch it fall through.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            System.out.println("Choose 1, 2 or 3:");
            int choice = input.nextInt();

            switch (choice) {
                case 1:
                    System.out.println("One");
                case 2:
                    System.out.println("Two");
                    break;
                case 3:
                    System.out.println("Three");
                    break;
                default:
                    System.out.println("Unknown");
            }

            String parity = choice % 2 == 0 ? "even" : "odd";
            System.out.println(parity);
            """),
            ["1"], "Choose 1, 2 or 3:\nOne\nTwo\nodd\n"),

        new("countdown", "Loops", "Counting down with while",
            "The condition is checked before every round, including the first. The loop ends the first " +
            "time the check is false, so something inside it has to move the condition towards false.",
            JavaTemplate.Program("""
            int count = 3;
            while (count > 0) {
                System.out.println(count);
                count--;
            }
            System.out.println("Go!");
            """),
            [], "3\n2\n1\nGo!\n"),

        new("do-while", "Loops", "Ask until zero with do-while",
            "A do-while loop runs its body first and checks the condition afterwards, so the body always " +
            "runs at least once. That suits a program that must ask before it can decide whether to ask " +
            "again.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int number;
            int sum = 0;
            do {
                System.out.println("Enter a number (0 to stop):");
                number = input.nextInt();
                sum += number;
            } while (number != 0);
            System.out.println("Sum: " + sum);
            """),
            ["5", "8", "0"], "Enter a number (0 to stop):\nEnter a number (0 to stop):\nEnter a number (0 to stop):\nSum: 13\n"),

        new("table", "Loops", "A times table with for",
            "The first line of a for loop holds a starting statement, a condition and an update. The start " +
            "runs once. Then each round is: check, body, update. The variable i belongs to the loop.",
            JavaTemplate.Program("""
            int n = 3;
            for (int i = 1; i <= 5; i++) {
                System.out.println(n + " x " + i + " = " + (n * i));
            }
            """),
            [], "3 x 1 = 3\n3 x 2 = 6\n3 x 3 = 9\n3 x 4 = 12\n3 x 5 = 15\n"),

        new("skip-and-stop", "Loops", "continue and break",
            "continue skips the rest of this round and goes on to the update. break leaves the loop at " +
            "once. Here negative numbers are skipped, and a zero ends the loop.",
            JavaTemplate.Program("""
            int[] numbers = { 4, -2, 9, 0, 5 };
            for (int i = 0; i < numbers.length; i++) {
                if (numbers[i] < 0) {
                    continue;
                }
                if (numbers[i] == 0) {
                    break;
                }
                System.out.println(numbers[i]);
            }
            System.out.println("Done");
            """),
            [], "4\n9\nDone\n"),

        new("vowels", "Loops", "Counting vowels in a word",
            "charAt gives the character at one position, and positions start at 0. The loop visits each " +
            "position, and the switch groups several cases that share the same work.",
            JavaTemplate.Program("""
            String word = "Lebanon";
            int vowels = 0;
            for (int i = 0; i < word.length(); i++) {
                switch (word.charAt(i)) {
                    case 'a':
                    case 'e':
                    case 'i':
                    case 'o':
                    case 'u':
                        vowels++;
                        break;
                }
            }
            System.out.println(vowels);
            """),
            [], "3\n"),

        new("largest", "Arrays", "Finding the largest value",
            "An array holds several values of one type. Indexes start at 0, so the last index is length - " +
            "1. In the Heap panel, dashed cells are the ones the last step read.",
            JavaTemplate.Program("""
            int[] values = { 12, 45, 7, 30 };
            int largest = values[0];
            for (int i = 1; i < values.length; i++) {
                if (values[i] > largest) {
                    largest = values[i];
                }
            }
            System.out.println("Largest: " + largest);
            """),
            [], "Largest: 45\n"),

        new("average", "Arrays", "Filling an array from input",
            "new double[3] creates three elements that all start at 0.0. Each round asks for one value, " +
            "writes it into one element and adds it to the sum.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            double[] marks = new double[3];
            double sum = 0;
            for (int i = 0; i < marks.length; i++) {
                System.out.println("Mark " + (i + 1) + ":");
                marks[i] = input.nextDouble();
                sum += marks[i];
            }
            System.out.println("Average: " + sum / marks.length);
            """),
            ["6", "7.5", "9"], "Mark 1:\nMark 2:\nMark 3:\nAverage: 7.5\n"),

        new("counting", "Arrays", "Counting with for-each",
            "for (int mark : marks) gives mark a copy of each element in turn, without an index. The first " +
            "loop adds the marks up. The average is only known after it, so counting the marks above the " +
            "average needs a second loop.",
            JavaTemplate.Program("""
            int[] marks = { 72, 48, 90, 65, 33 };
            int sum = 0;
            for (int mark : marks) {
                sum += mark;
            }
            double average = (double) sum / marks.length;

            int above = 0;
            for (int mark : marks) {
                if (mark > average) {
                    above++;
                }
            }
            System.out.println("Average: " + average);
            System.out.println("Above average: " + above);
            """),
            [], "Average: 61.6\nAbove average: 3\n"),

        new("searching", "Arrays", "Searching one by one",
            "A linear search compares the elements with the wanted value from index 0 on. position stays -1 " +
            "until the value is found, and break stops the search there. Step through it again and type a " +
            "number that is not in the array: every element is then compared.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] codes = { 14, 8, 23, 5, 42 };
            System.out.println("Look for:");
            int wanted = input.nextInt();
            int position = -1;
            for (int i = 0; i < codes.length; i++) {
                if (codes[i] == wanted) {
                    position = i;
                    break;
                }
            }
            if (position == -1) {
                System.out.println("Not found");
            } else {
                System.out.println("Found at index " + position);
            }
            """),
            ["23"], "Look for:\nFound at index 2\n"),

        new("reversing", "Arrays", "Reversing in place",
            "left and right start at the two ends, swap their elements and move towards the middle. A swap " +
            "needs a third variable: without keep, the first assignment would lose a value. Watch the cells " +
            "change in the Heap panel.",
            JavaTemplate.Program("""
            int[] a = { 1, 2, 3, 4, 5 };
            int left = 0;
            int right = a.length - 1;
            while (left < right) {
                int keep = a[left];
                a[left] = a[right];
                a[right] = keep;
                left++;
                right--;
            }
            for (int x : a) {
                System.out.print(x + " ");
            }
            System.out.println();
            """),
            [], "5 4 3 2 1 \n"),

        new("sorting", "Arrays", "Bubble sort",
            "Each pass compares neighbours and swaps a pair that is in the wrong order, so the largest " +
            "value left moves to the end. The next pass can stop one place earlier. Watch one large value " +
            "travel to the right in the Heap panel.",
            JavaTemplate.Program("""
            int[] a = { 5, 2, 9, 1, 6 };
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
            [], "1\n2\n5\n6\n9\n"),

        new("rows", "Arrays", "A table of rows",
            "A two-dimensional array is an array of rows, and each row is an array of its own. The rows may " +
            "have different lengths. In the Heap panel, marks refers to the rows, and each row holds numbers.",
            JavaTemplate.Program("""
            int[][] marks = { { 70, 80 }, { 55, 65, 90 } };
            for (int[] row : marks) {
                int total = 0;
                for (int mark : row) {
                    total += mark;
                }
                System.out.println(total);
            }
            """),
            [], "150\n210\n"),

        new("times-table", "Arrays", "A times table",
            "new int[3][4] makes 3 rows of 4 zeros. table[i][j] is element j of row i, so the outer loop " +
            "goes down the rows and the inner one along them.",
            JavaTemplate.Program("""
            int[][] table = new int[3][4];
            for (int i = 0; i < table.length; i++) {
                for (int j = 0; j < table[i].length; j++) {
                    table[i][j] = (i + 1) * (j + 1);
                    System.out.print(table[i][j] + " ");
                }
                System.out.println();
            }
            """),
            [], "1 2 3 4 \n2 4 6 8 \n3 6 9 12 \n"),

        new("methods", "Methods", "Calling a method",
            "A call stops the current line, runs the method with its own variables, and comes back with the " +
            "returned value. In the Memory panel, the running method is on top of the call stack and the " +
            "ones below it wait.",
            JavaTemplate.Program("""
            int side = 3;
            int total = square(side) + square(4);
            System.out.println(total);
            """, """
            static int square(int x) {
                int result = x * x;
                return result;
            }
            """),
            [], "25\n"),

        new("recursion", "Methods", "A method that calls itself",
            "factorial(4) asks factorial(3), which asks factorial(2), which asks factorial(1). Each call " +
            "has its own n. Watch the call stack grow, then shrink as each call returns its answer to the " +
            "one below.",
            JavaTemplate.Program("""
            System.out.println(factorial(4));
            """, """
            static int factorial(int n) {
                if (n <= 1) {
                    return 1;
                }
                return n * factorial(n - 1);
            }
            """),
            [], "24\n"),

        new("same-array", "References", "Two names, one array",
            "A variable of an array type holds a reference to an array in the heap. b = a copies the " +
            "reference, not the elements, and a method receives a reference too. new makes a second array, " +
            "and == asks whether two references lead to the same one.",
            JavaTemplate.Program("""
            int[] a = { 1, 2, 3 };
            int[] b = a;
            b[0] = 10;
            addOne(a);
            System.out.println(b[0]);

            int[] c = new int[3];
            c[0] = 11;
            c[1] = 2;
            c[2] = 3;
            System.out.println(a == b);
            System.out.println(a == c);
            """, """
            static void addOne(int[] values) {
                values[0]++;
            }
            """),
            [], "11\ntrue\nfalse\n"),

        new("same-text", "References", "== and equals on Strings",
            "== asks whether two variables refer to the same String object. equals asks whether the " +
            "characters are the same. Text built while the program runs is a new object. The Heap panel " +
            "lists the String objects and who uses each one.",
            JavaTemplate.Program("""
            String first = "Sam";
            String second = "Sam";
            String start = "Sa";
            String built = start + "m";

            System.out.println(first == second);
            System.out.println(first == built);
            System.out.println(first.equals(built));
            """),
            [], "true\nfalse\ntrue\n"),

        new("past-the-end", "Errors", "One step past the end",
            "This program has a mistake on purpose: <= lets i reach 3, but the last index is 2. Run it, " +
            "read the exception, then press Previous to look at the moments before it.",
            JavaTemplate.Program("""
            int[] a = { 1, 2, 3 };
            for (int i = 0; i <= a.length; i++) {
                System.out.println(a[i]);
            }
            """),
            [], "1\n2\n3\n", DiagnosticCodes.IndexOutOfRange)
    ];
}
