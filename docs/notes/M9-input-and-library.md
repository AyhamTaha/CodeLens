# Study notes, Milestone 9: input, examples, exercises and guide

## Purpose

Let a program ask the user for values without breaking stepping or Previous, and give a beginner
something to start from.

## The problem with input

The interpreter must not wait: `Step` is a pure function, and the browser has one thread. So a
reading line is split in two.

```
Step           runs silent work, checks the index of a[i], returns status WaitingForInput
ProvideInput   parses the text; stores it and completes the step, or keeps waiting with a reason
```

Both are pure. "Waiting" is just another state, so nothing is blocked while the user thinks.

## History

`DebugSession.SubmitInput` **replaces** the waiting state with the result. One reading line is
therefore one step in the history. Previous goes to the moment before the line, and Next replays
the recorded result without asking again. To try another value, press Reset or edit the code.

The accepted inputs are part of the state (`Inputs`), so the list in the input panel also goes
backwards correctly.

## Why input is its own statement

`readInt()` may only be the whole right-hand side. If it could appear inside an expression, the
evaluator would have to stop in the middle of a calculation and remember half of it. With the
rule, expressions stay free of side effects and a step can only pause between two clear points.

## Accepted text

| Reader | Accepts | Rejects, for example |
|---|---|---|
| `readInt` | digits with an optional sign, within `int` | `2.5`, `1,000`, `ten`, empty |
| `readDouble` | digits, optional sign and dot | `2,5`, `1e5`, `NaN`, `Infinity` |
| `readBool` | `true`, `false` | `True`, `yes`, `1` |
| `readString` | exactly what was typed, may be empty | more than 1,000 characters |

Spaces around numbers and bools are ignored. Parsing uses the invariant culture, so a computer
set to a language with decimal commas behaves the same. A rejection is `CL4009`; it does not end
the run and does not count as a step.

## Run and input

Run stops at a request. The controller remembers that it was running, and continues after a
valid answer. Previous, Reset, Pause, editing or leaving the page forget this.

## Library and guide

Examples, exercises and the guide's sample programs are data (`CodeLens.Web/Library`). Tests run
every one with its sample inputs and compare the output, so the text cannot quietly promise
something the engine does not do. The tests cannot check the wording of the explanations, only
the behaviour and the claim about parentheses in the input example.

Exercises are not checked automatically: the card shows the expected output, a hint and one
possible solution. Loading an entry over code the student typed asks first.

## Complexity

| Operation | Cost |
|---|---|
| Parse an input of length k (at most 1,000) | O(k) |
| Record it | O(log m) for m inputs so far, shared between states |
| Draw the input list | O(m); m is at most the 5,000-step limit |

## Trade-offs and limitations

- Typed values are listed in the input panel and are not echoed into the output, unlike a
  console window. Output stays exactly what the program printed.
- Replaying means you cannot go back one step and answer differently.
- The input box is one line, so `readString` cannot receive a line break.
- Examples are compiled into the application. Students cannot save their own programs.

## Questions a professor might ask

**How does the program wait without freezing the browser?** It does not wait. The engine returns
a state that says what it needs, and nothing runs until the form is submitted.

**What if the index of `a[i] = readInt()` is wrong?** It is checked before asking, so nobody
types a value that has nowhere to go.

**Can input injected as HTML run in the page?** No. Everything is rendered through Razor as text;
a test sends `<b>` and checks that no element is created.
