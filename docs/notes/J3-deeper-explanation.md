# J3: how each expression was worked out

## Purpose

"What just happened" says that `total` changed from 0 to 7. A beginner often needs the part in
between. After each step the page now shows the expression rewritten until only its value is
left:

```
  total + scores[i]
= 0 + scores[0]
= 0 + 7
= 7
```

## Design

The work is split by who knows what.

| Part | Responsibility |
|---|---|
| `ExpressionEvaluator` | while evaluating, can list each part and its value, in the order evaluated |
| `Interpreter.Step` | passes that list on, one `Calculation` per expression, with what it was for |
| `DebugSession.Calculations` | gets them for the step being shown |
| `ExpressionWriter` | writes a syntax tree back as Java, with chosen parts shown as values |
| `CalculationDescriber` | decides the lines and the notes |
| `CalculationPanel` | draws them |

The engine reports facts and no wording. The interface words them and evaluates nothing, so it
cannot disagree with the interpreter.

## Nothing extra is stored

The history keeps up to 5,000 states for **Previous**. Keeping every intermediate value as well
could take a great deal of memory, for example when a loop keeps joining long texts.

Instead, `DebugSession.Calculations` takes the state **before** the one shown and runs that one
step again, this time asking for the list. `Step` is a pure function: the same state gives the
same result. This is the same property that makes Previous exact.

The cost is one extra step per screen update, which is far cheaper than drawing the screen.

## Data structures

- `Calculation`: role, expression, list of (node, value), result (empty if it failed).
- A dictionary from **node identity** to value while lines are written. Two equal pieces of
  source, such as the two `a` in `a * a`, are different nodes.

## Making the lines

1. The expression as written.
2. All variables replaced at once. Expressions cannot change variables, so the order of reading
   them cannot matter.
3. One line for each further part, in Java's order of evaluation. A line equal to the one before
   is left out.

Because only evaluated parts are listed, the right side of a decided `&&` stays as source text,
and so does the side of `?:` that was not chosen.

Parentheses come from the tree: they are written where a looser operation sits inside a tighter
one, or on the right of an equally tight one. A negative value is enclosed where `5 - -2` would
be confusing.

## Notes

Added only where the lines alone may mislead: whole-number division that loses a remainder, an
`int` that wraps around, a `char` used as a number, a side that was not worked out, a value
changed by being stored (`7.9` into an `int`), and where a failed calculation stopped.

## Complexity

For an expression of n parts there are at most n lines of length O(n). At most 12 lines of at
most 6 calculations are written, so one step costs O(n) for the expressions of a student
program.

## Trade-offs and limits

- Lines are rewritten from the tree, not copied from the source, so spacing is normalised and
  parentheses that change nothing disappear.
- A value read from the keyboard has no expression; the step explanation describes it.
- Long texts are cut at 40 characters.
- A step is evaluated twice. This relies on `Step` staying pure.

## Questions to be ready for

- **How do you show the steps without storing them?** The step is repeated from the previous
  state, which is possible because states are immutable and a step has no side effects.
- **Why not evaluate again in the interface?** Then there would be two evaluators that could
  disagree.
- **Why does `false && 10 / x > 1` not fail when `x` is 0?** `&&` stops at the first `false`, and
  the lines show the right side never being replaced.
