# J2: more basics

## Purpose

J1 could not run much of what a first course writes after the first weeks: letters, casts,
menus with `switch`, `Math` and `String` methods. J2 adds them, with the same promise as before:
a program CodeLens accepts behaves as in Java 21, apart from the
[listed differences](../JAVA_SPECIFICATION.md#8-differences-from-java).

## Design

No stage was added. Each new construct passes through the same pipeline.

| Part | What changed |
|---|---|
| `Lexer` | `char` literals, `?`, `:`, `switch` words, numbers with an exponent |
| `Parser.Switch`, `Parser.Calls` (new) | `switch` sections; method calls and `.length` after a name or a text; casts and `?:` |
| `SemanticAnalyzer` | `char` rules, casts, the type of `?:`, case labels, which methods exist and what they take |
| `SemanticInfo` (new) | facts about single nodes that later stages need |
| `Compiler.Switch` (new) | a `switch` becomes a dispatch followed by its sections in order |
| `ExpressionEvaluator.Calls` (new) | `Math` and `String` methods, copying Java's corner cases |
| `Interpreter` | the switch step, falling through, a Scanner that can be closed |
| Interface | `char` shown as `'a'`; each switch decision explained in words |

## `char` is a number

A `char` holds a number from 0 to 65535. In arithmetic it becomes an `int`, so `'a' + 1` is
`98` and `(char) ('a' + 1)` is `'b'`. Putting a number back needs a cast, except when it is a
constant that fits (`char c = 65;`). `c++` and `c += 2` convert back by themselves.

`Math.round` of a `double` is a `long` in Java. CodeLens has a `long` value for that one result,
so that `int x = Math.round(2.5);` is refused as Java refuses it.

## `switch`

The whole body is one block. The compiler emits:

1. one `SwitchInstruction` holding a list of (case value, position to continue at);
2. the statements of every section, one after the other.

Falling through is then nothing special: execution simply continues. A `FallThroughInstruction`
is placed where one section runs into the next, only to give the student a step that says so.
Case positions point **after** it, so a chosen case never shows that message.

Because the body is one block, `case 2` may use a variable declared under `case 1`. Jumping
straight to `case 2` therefore adds that variable to the scope without a value. Each case keeps
the list of variables declared above it for this.

`break` inside a `switch` leaves the switch. `continue` looks past it for the enclosing loop. The
compiler's stack of contexts marks which entries are switches.

## Data structures

- `SemanticInfo`: two dictionaries keyed by **node identity**. Syntax nodes are records, so two
  identical pieces of source compare as equal; identity keeps them apart.
- `SwitchInstruction.Cases`: an immutable list searched in order.

## Complexity

- Choosing a case is O(c) for c cases. `javac` builds a jump table; with the handful of cases a
  student writes the difference cannot be seen, and a list is easier to explain.
- `substring`, `indexOf`, `equals` and case conversion are O(n) in the length of the text, and
  texts are bounded by the execution limits.

## Checking against real Java

- The permanent `JdkComparisonTests` gained samples for `char` and casts, the methods, `switch`,
  the two Scanner lines and the new compile errors.
- Once during J2, 161 rows of the new tests were also run with JDK 21. Every row about behaviour
  or a run-time failure matched. Java accepted 13 of the programs CodeLens refuses as mistakes;
  each is a deliberate restriction.

## Mistakes J2 found in J1

- `1e20` was not read as a number.
- Joining a number with a `String` element that is `null` crashed the evaluator instead of
  giving `null` as text.

## Trade-offs and limits

- Methods are a fixed list in the checker, not a general mechanism. It is small and gives precise
  advice; methods written by the student arrive in a later stage with their own design.
- Input is a step of its own and cannot sit inside an expression. `input.next().charAt(0)`, the
  usual way to read a letter, is therefore recognised by the parser as **one** reading method
  (`ScannerMethod.NextChar`): it takes a word like `next()` and stores its first character.
  `switch (input.next().charAt(0))` is still refused.
- Case conversion works one character at a time, apart from `ß` and `İ`.
- No arrow form of `switch`, no `long` variables, no `Math` constants.

## Questions to be ready for

- **Why does a missing `break` run the next case?** The sections are one run of instructions;
  `break` is the only thing that jumps out.
- **Why is `(char) -1` equal to 65535?** A cast to `char` keeps the lowest 16 bits.
- **Why is `Math.round(-2.5)` equal to `-2`?** Java rounds a half upwards, not away from zero.
- **Why use `equals` and not `==` for text?** In Java `==` asks whether two references are the
  same object. CodeLens refuses `==` between texts rather than give an answer that depends on
  how the text was made.
