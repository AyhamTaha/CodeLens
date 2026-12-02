# Study notes: type checking and expression evaluation (Milestone 4)

## What they do

- The **semantic analyzer** finds mistakes in grammatical programs: unknown names, wrong types,
  `break` outside a loop. It runs nothing.
- The **expression evaluator** computes the value of one expression while a program runs.

`ProgramChecker.Check(source)` runs lexer → parser → analyzer. If there are syntax errors, the
analyzer is skipped.

## Static and runtime errors

| Found before running (CL3xxx) | Found while running (CL4xxx) |
|---|---|
| `int x = "a";` | `10 / n` when `n` is 0 |
| `print(y);` with no `y` | `a[i]` when `i` is out of range |
| `break;` outside a loop | `int` overflow |
| `if (1) { }` | reading a variable that has no value |

The right column depends on values, which only exist while the program runs.

## Trace: checking `double r = i + 2.5;` where `i` is an `int`

1. Check the initializer before declaring `r`.
2. `i` → look up in the scope stack → `int`.
3. `2.5` → `double`.
4. `int + double` → `double`.
5. `double` accepts `double` → valid. Declare `r`.

Evaluating it with `i = 7`: `IntValue(7)` and `DoubleValue(2.5)` are not both `int`, so both are
converted to `double`: `DoubleValue(9.5)`.

## Important types

| Type | Purpose |
|---|---|
| `TypeSymbol` | A type; `Accepts` encodes the only implicit conversion |
| `ScopeStack` | One dictionary per open block |
| `SemanticAnalyzer` | Visits each node once |
| `NameSuggester` | "Did you mean" by edit distance |
| `Value` and subtypes | Immutable runtime values |
| `ExpressionEvaluator` | Recursive walk over an expression tree |
| `EvaluationResult` | A value or a diagnostic |

## Complexity

- Analysis: O(n × d) for n nodes and d open blocks (d ≤ 65). Each unknown name also costs one
  edit-distance comparison per visible name.
- Evaluation: O(nodes), plus the length of any text being joined.
- Edit distance: O(a × b) time, O(b) memory.

## Design points

- **One mistake, one message:** `TypeOf` returns null after reporting, and callers stay silent.
- **Overflow:** `int` arithmetic is done in 64 bits and then range checked.
- **Short circuit:** in `false && x / 0 > 1` the right side is never evaluated.
- **Culture:** numbers always print with a dot, whatever the computer's regional settings.
- **Agreement test:** thousands of random expressions that pass the checker are evaluated, to
  confirm the checker and the evaluator agree on types.

## Limitations

- The analyzer does not track whether a variable has been assigned; that is reported at run time.
- It does not evaluate constants, so `1 / 0` is accepted and fails when run.
- Programs still cannot run: statements are executed from Milestone 5.

## Likely questions

**What is the difference between syntax and semantics?** `int x = "a";` is grammatical but
meaningless: syntax passes, semantics fails.

**Why check types before running?** The student sees the mistake at once, even in a branch that
would never execute.
