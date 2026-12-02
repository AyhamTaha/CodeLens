# Study notes, Milestone 5: compiler, interpreter and history

## Purpose

Turn a checked syntax tree into something that can run one step at a time, forwards and back.

```
source → ProgramChecker → Compiler → CompiledProgram → Interpreter.Step → DebugSession
```

## Important classes

| Class | Job |
|---|---|
| `Compiler` | Checks the source, then lowers statements to instructions |
| `Instruction` (`Declare`, `Assign`, `Output`) | One visible action, with its source position |
| `ExecutionState` | A complete, immutable picture of the program at one moment |
| `Scope`, `Variable` | Memory: variables in declaration order, found by name |
| `Interpreter` | `Start` and the pure function `Step` |
| `DebugSession` | The list of states and a cursor |

## Why instructions instead of walking the tree?

A tree-walking interpreter remembers where it is on the C# call stack, which cannot be paused,
copied or rewound. With a flat list, "where am I" is one integer, `InstructionPointer`, stored in
the state like any other data.

## Lowering

`x += 3`, `x++` and `x = x + 3` all become an `Assign` instruction. The interpreter therefore has
one assignment rule, and type checks, overflow and division by zero behave identically.

## Pure step function

`Step(program, state)` returns a new state and never edits the old one. It uses no clock,
randomness or I/O, so the same state always gives the same result. That makes it easy to test and
makes history correct by construction.

## Previous Step

The session stores every state: `history[0], history[1], ...` with a cursor.

| Action | Effect |
|---|---|
| Next, cursor at the end | compute `Step`, append, move forward |
| Next, cursor behind the end | move forward only (replay) |
| Previous | move back |
| Reset | discard all but a new starting state |

Previous does not "undo" anything. The earlier state still exists, so it is shown again.

## Data structures and complexity

Let `v` be variables in a scope, `d` open scopes, `e` the size of the expression, `s` steps.

| Operation | Structure | Cost |
|---|---|---|
| Find a variable | immutable dictionary + list per scope | O(d × log v) |
| Declare or assign | `ImmutableList` / `ImmutableDictionary` (balanced trees) | O(log v) new memory |
| One step | | O(e × d × log v), plus the cost of any string built |
| Next / Previous when replaying | list index | O(1) |
| History memory | shared structure | O(s × log v) |
| Compile | one pass over the tree | O(n) |
| Read all output as one string | concatenation | O(output length), at most 10,000 |

**Structural sharing:** changing one variable copies only the tree nodes on the path to it. All
other nodes are shared with the previous state.

## Safety

- At most 5,000 steps (`CL4006`) and 10,000 output characters (`CL4007`).
- The history therefore has at most 5,002 states.
- Student code only ever becomes our three instruction kinds; nothing can name a .NET member.

## Trade-offs

| Chosen | Alternative | Why |
|---|---|---|
| Keep snapshots | Undo log: less memory, but every instruction needs a correct inverse | Simpler and hard to get wrong |
| Keep snapshots | Replay from the start: almost no memory, Previous costs O(s) | Previous should be instant |
| Reject unrunnable programs (`CL5001`) | Run until the unsupported line | Never shows a half-supported run |

## Example trace

| Step | Executed | Next line | total | rate | Output |
|---|---|---|---|---|---|
| 0 | — | 1 | — | — | |
| 1 | `int total = 10;` | 2 | 10 | — | |
| 2 | `double rate;` | 3 | 10 | unassigned | |
| 3 | `rate = 3;` | 4 | 10 | 3 | |
| 4 | `total -= 4;` | 5 | 6 | 3 | |
| 5 | `total++;` | 6 | 7 | 3 | |
| 6 | `print("total: " + total * rate);` | — | 7 | 3 | `total: 21` |

This trace is the test `Trace_DeclareAndChangeVariables`.

## Limitations at this milestone

- `if`, loops, `break`, `continue` (M7), arrays (M8) and input (M9) are checked but cannot run.
- Only one scope exists while running, because blocks arrive with control flow.
- The step limit is tested with a small limit on straight-line code; the infinite-loop case can
  only be tested once loops run.
- The web page does not use the engine yet (M6).

## Questions a professor might ask

**What happens to memory when a step fails?** Nothing. The fault state keeps the variables and
output from before the instruction and records the diagnostic.

**Why can't Previous restore the wrong value?** It does not compute a value. It shows the object
that was current at that time, and that object is immutable.

**Is copying the state at every step expensive?** The record is copied shallowly (a fixed number
of fields), and its collections share their unchanged parts.

**Why is the history a mutable `List` if everything is immutable?** The states are immutable. The
session is the one deliberately mutable object: it remembers which states exist and which is shown.
