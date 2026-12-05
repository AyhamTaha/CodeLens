# CodeLens Java subset

> **Approved on 2026-12-03. Stages 1 and 2 (sections 2 and 3) are implemented.** Stage 3 is not
> yet. `input.nextLine();` and `input.close();` on their own lines, `input.next().charAt(0)`, and
> the J2 restrictions in section 8 were approved on 2026-12-05.
> This document replaces [LANGUAGE_SPECIFICATION.md](LANGUAGE_SPECIFICATION.md), which describes
> the earlier teaching language and is kept for history.

CodeLens runs **a subset of Java** for a first programming course. The rule: a program CodeLens
accepts behaves as it does in Java 21, except for the limits and the differences listed in
section 8. Anything outside the subset is rejected with a message that says so. The topic list is
an assumption about a usual Introduction to Programming course, not the university's syllabus.

## 1. Program shape

```java
import java.util.Scanner;

public class Main {
    public static void main(String[] args) {
        Scanner input = new Scanner(System.in);
        int n = input.nextInt();
        System.out.println(n * 2);
    }
}
```

- One public class with any name. `import java.util.Scanner;` is required to use `Scanner`.
- Stages 1 and 2: the class contains only `main`. Stage 3 adds other `static` methods.
- `args` cannot be used.

## 2. Stage 1: the core

| Topic | Included |
|---|---|
| Types | `int`, `double`, `boolean`, `String` |
| Variables | declaration, assignment, `final` |
| Operators | `+ - * / %`, comparisons, `&& \|\| !`, `+= -= *= /= %=`, `++ --` as statements |
| Output | `System.out.println(x)`, `System.out.println()`, `System.out.print(x)` |
| Input | `Scanner`: `nextInt`, `nextDouble`, `nextBoolean`, `next`, `nextLine` |
| Control | `if` / `else if` / `else`, `while`, `do`-`while`, `for`, `break`, `continue` |
| Arrays | one dimension: `new int[n]`, `{ ... }`, `a[i]`, `a.length` |
| Comments | `//` and `/* */` |

As today: braces are required for bodies, and an input call must be the whole right-hand side
(`int n = input.nextInt();`). The two calls that may stand on a line of their own are
`input.nextLine();`, which reads the rest of the line and throws it away, and `input.close();`,
after which reading throws `IllegalStateException`.

`input.next().charAt(0)` counts as one input call: `char c = input.next().charAt(0);` reads the
next word and keeps its first character. Only position 0 is accepted, and nothing may be joined
to it.

## 3. Stage 2: more of the basics

`char`; casts `(int)`, `(double)`, `(char)`; `?:`; `switch` with `case`, `break`, `default`;
`Math.abs`, `max`, `min`, `pow`, `sqrt`, `round`; `String` methods `length`, `charAt`, `equals`,
`equalsIgnoreCase`, `substring`, `indexOf`, `toUpperCase`, `toLowerCase`.

How they were implemented:

- `switch` works on `int`, `char` and `String`; its body is one block, as in Java. `break` leaves
  the switch and `continue` goes to the loop around it.
- `Math.round` of a `double` gives a `long`, as in Java. `long` cannot be declared; such a value
  can be printed, used in arithmetic, stored in a `double`, or cast with `(int)`.
- `indexOf` takes a `char` or a `String`, with an optional start position; `substring` takes one
  or two positions.
- Numbers may be written with an exponent, such as `1e20`.

## 4. Stage 3: methods and references

`static` methods with parameters and return values, recursion, a call stack; arrays assigned and
passed as references (aliasing); `==` on strings and arrays, shown with a drawing of stack and heap.

## 5. Java behaviour to reproduce

Checked with JDK 21 on 2026-12-03.

| Case | Java does |
|---|---|
| `int` overflow, `2147483647 + 1` | wraps to `-2147483648`, no error |
| `7 / -2`, `-7 % 3` | `-3`, `-1` |
| `1 / 0` | `ArithmeticException: / by zero` |
| `1.0 / 0`, `0.0 / 0`, `5.0 % 0` | `Infinity`, `NaN`, `NaN` |
| printing a `double` | `100.0`, `1.0E10`, `1.0E-5`, `0.30000000000000004`, `-0.0` |
| `int i = 5; i += 2.9;` | `i` is `7` (compound assignment casts) |
| `int y = 1.5;` | compile error: possible lossy conversion |
| `(int) -3.7`, `(int) 1e20` | `-3`, `2147483647` |
| `'a' + 1`, `(char) ('a' + 1)` | `98`, `b` |
| `"a" + 1 + 2`, `1 + 2 + "a"` | `a12`, `3a` |
| `char c = 65;`, `int n = 65; char c = n;` | allowed for a constant; compile error for a variable |
| `true ? 1 : 2.0`, `true ? 'a' : 0` | `1.0`, `a` |
| `Math.round(-2.5)`, `Math.round(2.5)` | `-2`, `3` |
| `int x = Math.round(2.5);` | compile error: possible lossy conversion from long to int |
| `"abc".charAt(3)`, `"abc".substring(2, 1)` | `StringIndexOutOfBoundsException` |
| a method call or `switch` on a `String` that is `null` | `NullPointerException` |
| `input.nextLine();` after `input.close();` | `IllegalStateException: Scanner closed` |
| index 3 of an array of 3 | `ArrayIndexOutOfBoundsException: Index 3 out of bounds for length 3` |
| `nextInt` on `ten` | `InputMismatchException`; the program stops |
| `nextLine` right after `nextInt` | returns the rest of that line, often empty |
| two `nextInt` and one line `3 4` | both are read from that line |
| reading a variable not assigned on every path | compile error: might not have been initialized |
| a statement after `while (true) { }` | compile error: unreachable statement |

## 6. Runtime errors

Shown with Java's exception name followed by a plain explanation. **Previous** still works, so the
student can step back from the failure.

## 7. Limits

Unchanged from the current specification: 10,000 characters of source, nesting 64, 5,000 steps,
arrays of 100, strings of 1,000, 10,000 characters of output, 1,000,000 characters of stored text.

## 8. Differences from Java

| CodeLens | Java |
|---|---|
| stops at the limits above; arrays have 0 to 100 elements; a typed line has at most 1,000 characters | limited by memory |
| bodies need braces; a block or `;` on its own is rejected | allowed |
| an input call must be the whole right-hand side, so `input.next().charAt(0) == 'y'` or `switch (input.next().charAt(0))` is rejected | allowed |
| the only calls that may stand on their own are `input.nextLine();` and `input.close();`, neither of them in a `for` header | any call may |
| both choices of `?:` must be of one kind: two numbers, two `boolean`s, two `char`s or two `String`s | unrelated values are allowed in some places |
| `switch` uses `case value:` and `default:` only | also arrows and several values in one case |
| `equals` and `equalsIgnoreCase` take a `String` | `equals` takes anything and may answer `false` |
| casts are `(int)`, `(double)` and `(char)`; `long` cannot be declared | more casts and types |
| `toUpperCase` and `toLowerCase` change one character at a time, apart from `ß` and `İ` | a few other rare letters depend on their neighbours or become several |
| one Scanner, created from `System.in` | any number, from many sources |
| `nextInt` and `nextDouble` reject digit grouping such as `1,000` | accepted, depending on the computer's region |
| one variable per declaration | `int a, b;` is allowed |
| a `final` variable needs its value where it is declared | may be given later |
| a decimal number needs digits on both sides of the dot; a whole number cannot start with `0` | `.5` and `5.` are allowed; a leading `0` means octal |
| stages 1 and 2 reject `==` and `!=` between strings, and array assignment | compare or copy references |
| a variable cannot be named `Scanner`, `String`, `Math` or `System` | some are allowed |
| exception messages are worded for beginners, after Java's exception name | Java's own text and stack trace |

## 9. Not planned

Objects and your own classes, interfaces, inheritance, generics, collections such as `ArrayList`,
`long`, `float`, `byte`, `short`, `var`, exceptions you can catch, `printf`, other imports,
two-dimensional arrays (can be added if the course needs them), files and threads.

## 10. How we will check it

`JdkComparisonTests` holds whole programs with fixed input, written by the project: every
example, exercise and guide sample, and programs for the cases in section 5. It runs each with the
installed JDK and with CodeLens and compares the output, and checks that Java also refuses the
programs CodeLens refuses for a Java rule. It runs only those fixed programs, never text typed into
CodeLens, and is skipped unless switched on:

```powershell
$env:CODELENS_JDK_TESTS = "1"; dotnet test tests/CodeLens.Web.Tests; Remove-Item Env:CODELENS_JDK_TESTS
```
