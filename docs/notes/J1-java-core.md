# J1: the Java core

## Purpose

CodeLens used to run a language invented for it. Students in a first programming course write
Java, so what they step through must be Java: a program CodeLens accepts behaves as in Java 21,
apart from the [listed differences](../JAVA_SPECIFICATION.md#8-differences-from-java).

## Design

The pipeline kept its shape. One stage was added inside semantic analysis.

```
Lexer → Parser → SemanticAnalyzer → FlowAnalyzer → Compiler → Interpreter → DebugSession → UI
```

| Part | What changed |
|---|---|
| `Parser.Program.cs` | the shape around the statements: optional `import`, one class, `main`. Everything inside is parsed as before |
| `Parser` | `System.out.println`, `new Scanner(System.in)`, `do`-`while`, `final`, `++x` on its own, Java's reserved words |
| `SemanticAnalyzer` | Java's type rules; compound assignment may narrow (`i += 2.9`); one Scanner; `final` |
| `FlowAnalyzer` (new) | "might not have been initialized" and "unreachable statement" |
| `ConstantExpression` (new) | which conditions Java knows at compile time, such as `while (true)` |
| `ExpressionEvaluator`, `JavaDouble` | `int` wraps; `double` gives `Infinity` and `NaN`; numbers print as in Java |
| `Interpreter.Input.cs`, `ScannerText` | a Scanner that takes words or the rest of a typed line |

## Definite assignment

Java rejects reading a variable that might have no value. `FlowAnalyzer` walks the syntax tree
and carries a **point**: the set of variables certainly assigned, and whether the place can be
reached.

- In order: a statement's result is the next one's starting point.
- After `if` / `else`: only what **both** branches assigned (set intersection).
- After a loop: what was true when its condition became false, or at every `break`.
- A place that cannot be reached counts as having assigned everything, so it does not weaken an
  intersection. After `while (true)` without `break`, the next statement is unreachable.
- `if (true)` is special in Java: the compiler uses the constant for assignment, but never calls
  the other branch unreachable.

The sets are immutable, so branching costs nothing to copy. Time is O(statements × variables),
tiny at these program sizes.

## The Scanner

The state keeps `InputBuffer`: what is left of the last typed line.

1. A read first tries to take from the buffer. `nextInt`, `nextDouble`, `nextBoolean` and `next`
   skip spaces and take one word; `nextLine` takes everything left.
2. If that works, the step finishes without waiting.
3. Otherwise the state becomes `WaitingForInput`.

This is why `nextLine` after `nextInt` returns `""`: the buffer holds an empty rest, which is
different from holding nothing. The Input panel shows the buffer, so the student can see it.

A word of the wrong kind **stops** the program (`InputMismatchException`), as in Java. Only an
empty or too long line keeps it waiting.

## Order of evaluation

For `a[5] = 1 / 0` Java reports the division; for `a[5] += 1 / 0` it reports the index, because
`+=` must read `a[5]` first. A read into `a[5]` takes the input before checking the index.

## Checking against real Java

`JdkComparisonTests` runs the examples, exercises, guide samples and a set of edge cases with the
installed JDK and with CodeLens. It compiles only programs written in this repository. It is
skipped unless `CODELENS_JDK_TESTS=1`, and takes about four and a half minutes.

## Trade-offs and limits

- Writing our own interpreter means every Java rule must be copied by hand; the comparison test
  is how we find the ones we got wrong, but only for cases someone thought to write.
- Whole-line input differs from a real console only in that there is no end of input.
- Messages are written for beginners, so they are not Java's own words.
- Not yet: `char`, casts, `?:`, `switch`, `Math`, `String` methods, methods, references.

## Questions to be ready for

- **Why not run the real `javac`?** It would mean executing student code. The interpreter only
  ever runs our own instructions, and can keep every state for Previous.
- **Why does `while (true) { } x = 1;` fail before running?** Java proves the line unreachable
  from the constant condition; `FlowAnalyzer` does the same.
- **Why is `0.1 + 0.2` not `0.3`?** Binary floating point; C# and Java use the same IEEE 754
  doubles, and `JavaDouble` only lays out the digits Java's way.
