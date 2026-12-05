using System.Collections.Immutable;
using CodeLens.Core.Checking;

namespace CodeLens.Web.Library;

/// <summary>
/// Problems to solve on your own, four at each level. They are checked like the exercises, but their
/// solutions are never shown. LibraryTests checks every starter and solution.
/// </summary>
public static class Challenges
{
    public static ImmutableArray<Exercise> All { get; } =
    [
        Challenge(ChallengeLevel.Easy, "even-sum", "Sum of the even numbers",
            "Read a whole number n and print the sum of the even numbers from 1 to n.",
            "A number is even when n % 2 is 0. Keep the sum in a variable that starts at 0.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            // Add up the even numbers from 1 to n, then print the sum.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            int sum = 0;
            for (int i = 1; i <= n; i++) {
                if (i % 2 == 0) {
                    sum += i;
                }
            }
            System.out.println(sum);
            """),
            ["10"], "30\n",
            [
                Case("0\n", "1"),
                Case("12\n", "7"),
                Case("2550\n", "100"),
                Case("2\n", "2")
            ]),

        Challenge(ChallengeLevel.Easy, "largest-of-three", "Largest of three",
            "Read three whole numbers and print the largest one.",
            "Keep the largest seen so far in a variable, starting with the first number.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int a = input.nextInt();
            int b = input.nextInt();
            int c = input.nextInt();
            // Print the largest of a, b and c.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int a = input.nextInt();
            int b = input.nextInt();
            int c = input.nextInt();
            int largest = a;
            if (b > largest) {
                largest = b;
            }
            if (c > largest) {
                largest = c;
            }
            System.out.println(largest);
            """),
            ["3", "9", "4"], "9\n",
            [
                Case("8\n", "8", "2", "1"),
                Case("7\n", "1", "2", "7"),
                Case("-2\n", "-5", "-2", "-9"),
                Case("6\n", "6", "6", "3")
            ]),

        Challenge(ChallengeLevel.Easy, "count-digits", "Count the digits",
            "Read a whole number and print how many digits it has. A minus sign is not a digit, and 0 has one " +
            "digit.",
            "Dividing a whole number by 10 drops its last digit. Which loop always runs at least once?",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            // Print how many digits n has.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            int digits = 0;
            do {
                digits++;
                n /= 10;
            } while (n != 0);
            System.out.println(digits);
            """),
            ["4725"], "4\n",
            [
                Case("1\n", "7"),
                Case("1\n", "0"),
                Case("3\n", "-305"),
                Case("7\n", "1000000")
            ]),

        Challenge(ChallengeLevel.Easy, "count-vowels", "Count the vowels",
            "Read one word and print how many of its letters are a, e, i, o or u. Capital letters count too.",
            "word.charAt(i) is one letter. Changing the whole word to small letters first saves work.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            String word = input.next();
            // Print how many vowels the word has.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            String word = input.next();
            String small = word.toLowerCase();
            int vowels = 0;
            for (int i = 0; i < small.length(); i++) {
                switch (small.charAt(i)) {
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
            ["banana"], "3\n",
            [
                Case("0\n", "sky"),
                Case("5\n", "Education"),
                Case("5\n", "AEIOU"),
                Case("4\n", "queue")
            ]),

        Challenge(ChallengeLevel.Medium, "prime", "Prime or not",
            "Read a whole number and print prime if it is a prime number, or not prime if it is not. A prime " +
            "number is larger than 1 and can be divided exactly only by 1 and by itself.",
            "Try every divisor from 2 up to the number before n. Remember in a boolean whether one of them fits.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            // Print "prime" or "not prime".
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            boolean prime = n > 1;
            for (int d = 2; d < n; d++) {
                if (n % d == 0) {
                    prime = false;
                    break;
                }
            }
            System.out.println(prime ? "prime" : "not prime");
            """),
            ["7"], "prime\n",
            [
                Case("not prime\n", "1"),
                Case("prime\n", "2"),
                Case("not prime\n", "9"),
                Case("not prime\n", "25"),
                Case("prime\n", "97")
            ]),

        Challenge(ChallengeLevel.Medium, "palindrome", "Palindrome",
            "Read one word and print yes if it reads the same backwards, or no if it does not.",
            "Compare the first letter with the last, the second with the one before the last, and so on.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            String word = input.next();
            // Print "yes" or "no".
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            String word = input.next();
            boolean same = true;
            for (int i = 0; i < word.length() / 2; i++) {
                if (word.charAt(i) != word.charAt(word.length() - 1 - i)) {
                    same = false;
                }
            }
            System.out.println(same ? "yes" : "no");
            """),
            ["level"], "yes\n",
            [
                Case("no\n", "java"),
                Case("yes\n", "a"),
                Case("yes\n", "abba"),
                Case("no\n", "abca")
            ]),

        Challenge(ChallengeLevel.Medium, "second-largest", "Second largest",
            "The program reads five different whole numbers into an array. Print the second largest one.",
            "Remember two values while going through the array: the largest and the second largest.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] a = new int[5];
            for (int i = 0; i < a.length; i++) {
                a[i] = input.nextInt();
            }
            // Print the second largest value.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] a = new int[5];
            for (int i = 0; i < a.length; i++) {
                a[i] = input.nextInt();
            }
            int largest = a[0] > a[1] ? a[0] : a[1];
            int second = a[0] > a[1] ? a[1] : a[0];
            for (int i = 2; i < a.length; i++) {
                int x = a[i];
                if (x > largest) {
                    second = largest;
                    largest = x;
                } else if (x > second) {
                    second = x;
                }
            }
            System.out.println(second);
            """),
            ["4", "9", "1", "7", "3"], "7\n",
            [
                Case("8\n", "9", "8", "1", "2", "3"),
                Case("4\n", "1", "2", "3", "4", "5"),
                Case("-2\n", "-1", "-2", "-3", "-4", "-5"),
                Case("4\n", "5", "1", "2", "3", "4")
            ]),

        Challenge(ChallengeLevel.Medium, "fizz-buzz", "FizzBuzz",
            "Read a whole number n and print the numbers from 1 to n, one per line. Print Fizz instead of a " +
            "multiple of 3, Buzz instead of a multiple of 5, and FizzBuzz instead of a multiple of both.",
            "Test for both first, otherwise one of the other tests catches the number before you get there.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            // Print the numbers from 1 to n, with Fizz, Buzz and FizzBuzz.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            for (int i = 1; i <= n; i++) {
                if (i % 15 == 0) {
                    System.out.println("FizzBuzz");
                } else if (i % 3 == 0) {
                    System.out.println("Fizz");
                } else if (i % 5 == 0) {
                    System.out.println("Buzz");
                } else {
                    System.out.println(i);
                }
            }
            """),
            ["5"], "1\n2\nFizz\n4\nBuzz\n",
            [
                Case("1\n2\nFizz\n4\nBuzz\nFizz\n7\n8\nFizz\nBuzz\n11\nFizz\n13\n14\nFizzBuzz\n", "15"),
                Case("1\n", "1"),
                Case("1\n2\nFizz\n", "3"),
                Case("1\n2\nFizz\n4\nBuzz\nFizz\n7\n8\nFizz\nBuzz\n11\nFizz\n13\n14\nFizzBuzz\n16\n17\nFizz\n19\nBuzz\nFizz\n22\n23\nFizz\nBuzz\n26\nFizz\n28\n29\nFizzBuzz\n31\n", "31")
            ]),

        Challenge(ChallengeLevel.Hard, "common-divisor", "Greatest common divisor",
            "Read two whole numbers larger than 0 and print the largest number that divides both exactly. Try to " +
            "write it as a method that calls itself.",
            "The divisor of a and b is the same as the divisor of b and a % b. When b is 0, the answer is a.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int a = input.nextInt();
            int b = input.nextInt();
            // Print the greatest common divisor of a and b.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int a = input.nextInt();
            int b = input.nextInt();
            System.out.println(divisor(a, b));
            """, """
            static int divisor(int a, int b) {
                if (b == 0) {
                    return a;
                }
                return divisor(b, a % b);
            }
            """),
            ["48", "18"], "6\n",
            [
                Case("1\n", "7", "13"),
                Case("100\n", "100", "100"),
                Case("6\n", "18", "48"),
                Case("2\n", "1000000", "2")
            ]),

        Challenge(ChallengeLevel.Hard, "different-values", "Count the different values",
            "The program reads six whole numbers into an array. Print how many different values it holds.",
            "Count an element only if no element before it has the same value.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] a = new int[6];
            for (int i = 0; i < a.length; i++) {
                a[i] = input.nextInt();
            }
            // Print how many different values the array holds.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[] a = new int[6];
            for (int i = 0; i < a.length; i++) {
                a[i] = input.nextInt();
            }
            int different = 0;
            for (int i = 0; i < a.length; i++) {
                boolean seen = false;
                for (int j = 0; j < i; j++) {
                    if (a[j] == a[i]) {
                        seen = true;
                    }
                }
                if (!seen) {
                    different++;
                }
            }
            System.out.println(different);
            """),
            ["3", "1", "3", "2", "1", "3"], "3\n",
            [
                Case("1\n", "5", "5", "5", "5", "5", "5"),
                Case("6\n", "1", "2", "3", "4", "5", "6"),
                Case("3\n", "0", "0", "1", "1", "2", "2"),
                Case("2\n", "7", "1", "1", "1", "1", "7")
            ]),

        Challenge(ChallengeLevel.Hard, "pascal", "Pascal's triangle",
            "Read a whole number n from 1 to 10 and print the first n rows of Pascal's triangle, with a space " +
            "between the numbers. Each row starts and ends with 1, and every other number is the sum of the two " +
            "above it.",
            "Fill a two-dimensional array row by row: t[r][c] is t[r - 1][c - 1] + t[r - 1][c].",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            // Print the first n rows of Pascal's triangle.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int n = input.nextInt();
            int[][] t = new int[n][n];
            for (int r = 0; r < n; r++) {
                for (int c = 0; c <= r; c++) {
                    if (c == 0 || c == r) {
                        t[r][c] = 1;
                    } else {
                        t[r][c] = t[r - 1][c - 1] + t[r - 1][c];
                    }
                    System.out.print(t[r][c] + " ");
                }
                System.out.println();
            }
            """),
            ["4"], "1 \n1 1 \n1 2 1 \n1 3 3 1 \n",
            [
                Case("1 \n", "1"),
                Case("1 \n1 1 \n", "2"),
                Case("1 \n1 1 \n1 2 1 \n1 3 3 1 \n1 4 6 4 1 \n1 5 10 10 5 1 \n", "6"),
                Case("1 \n1 1 \n1 2 1 \n1 3 3 1 \n1 4 6 4 1 \n1 5 10 10 5 1 \n1 6 15 20 15 6 1 \n1 7 21 35 35 21 7 1 \n1 8 28 56 70 56 28 8 1 \n1 9 36 84 126 126 84 36 9 1 \n", "10")
            ]),

        Challenge(ChallengeLevel.Hard, "turn-table", "Turn the table",
            "The program reads nine numbers into a table of 3 rows and 3 columns. Print the table turned: the " +
            "first column as the first line, then the second, then the third, with a space between the numbers.",
            "The outer loop chooses the column and the inner loop goes down the rows.",
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[][] table = new int[3][3];
            for (int row = 0; row < 3; row++) {
                for (int column = 0; column < 3; column++) {
                    table[row][column] = input.nextInt();
                }
            }
            // Print the columns of the table as lines.
            """),
            JavaTemplate.Program("""
            Scanner input = new Scanner(System.in);
            int[][] table = new int[3][3];
            for (int row = 0; row < 3; row++) {
                for (int column = 0; column < 3; column++) {
                    table[row][column] = input.nextInt();
                }
            }
            for (int column = 0; column < 3; column++) {
                for (int row = 0; row < 3; row++) {
                    System.out.print(table[row][column] + " ");
                }
                System.out.println();
            }
            """),
            ["1", "2", "3", "4", "5", "6", "7", "8", "9"], "1 4 7 \n2 5 8 \n3 6 9 \n",
            [
                Case("9 6 3 \n8 5 2 \n7 4 1 \n", "9", "8", "7", "6", "5", "4", "3", "2", "1"),
                Case("1 2 3 \n1 2 3 \n1 2 3 \n", "1", "1", "1", "2", "2", "2", "3", "3", "3"),
                Case("0 5 0 \n-1 0 0 \n0 7 2 \n", "0", "-1", "0", "5", "0", "7", "0", "0", "2")
            ])
    ];

    private static Exercise Challenge(ChallengeLevel level, string id, string title, string task, string hint,
        string source, string solution, ImmutableArray<string> sampleInputs, string expectedOutput,
        ImmutableArray<TestCase> moreCases) =>
        new(id, "Challenges", title, task, hint, source, solution, sampleInputs, expectedOutput, moreCases)
        {
            Level = level
        };

    private static TestCase Case(string expected, params string[] inputs) => new([.. inputs], expected);
}
