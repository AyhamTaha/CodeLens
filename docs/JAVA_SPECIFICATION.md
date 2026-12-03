# CodeLens Java subset (draft, waiting for approval)

> **Nothing in this document is implemented yet.** The running application still uses
> [LANGUAGE_SPECIFICATION.md](LANGUAGE_SPECIFICATION.md). When approved, this document replaces it
> stage by stage.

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
(`int n = input.nextInt();`).

## 3. Stage 2: more of the basics

`char`; casts `(int)`, `(double)`, `(char)`; `?:`; `switch` with `case`, `break`, `default`;
`Math.abs`, `max`, `min`, `pow`, `sqrt`, `round`; `String` methods `length`, `charAt`, `equals`,
`equalsIgnoreCase`, `substring`, `indexOf`, `toUpperCase`, `toLowerCase`.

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
| stops at the limits above; arrays have 0 to 100 elements | limited by memory |
| bodies need braces | single statements are allowed |
| an input call must be the whole right-hand side | may appear inside any expression |
| stages 1 and 2 reject `==` and `!=` between strings, and array assignment | compare or copy references |
| a variable cannot be named like a CodeLens-reserved type (`Scanner`, `String`, `Math`, `System`) | some are allowed |

## 9. Not planned

Objects and your own classes, interfaces, inheritance, generics, collections such as `ArrayList`,
`long`, `float`, `byte`, `short`, `var`, exceptions you can catch, `printf`, other imports,
two-dimensional arrays (can be added if the course needs them), files and threads.

## 10. How we will check it

A set of whole programs with fixed input, written by the project. A developer test compiles and
runs them with the installed JDK and compares the output with CodeLens. This runs only those
fixed files, never text typed into CodeLens, and it is skipped unless switched on.
