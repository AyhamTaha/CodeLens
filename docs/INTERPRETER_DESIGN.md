# Interpreter and Execution Design

> Milestones 3–9 are implemented: the whole front end, and compiling and running every statement
> of the language, including input, with history. See [PROGRESS.md](PROGRESS.md).

## 1. Approaches considered

| Approach | Step support | Previous Step | Verdict |
|---|---|---|---|
| Compile with Roslyn / dynamic execution | Hard | Very hard | Rejected: unsafe, and hides the concepts being studied |
| Recursive tree-walking interpreter | Needs threads or `async`; position lives on the C# call stack | State cannot be copied | Rejected |
| Tree-walker with an explicit work stack | Good | Good | Workable, but control flow is harder to explain |
| **AST lowered to flat instructions with an instruction pointer** | Natural | Trivial: the state is plain data | **Chosen** |

## 2. Stages

1. **Lexer**: single pass, O(n). Produces tokens with line and column.
2. **Parser**: recursive descent, one method per grammar rule, so precedence is visible in the
   code. O(n). Enforces a nesting limit to avoid stack overflow. Recovers at `;`, `}` or a new
   statement line so several errors can be reported. See [notes](notes/M3-lexer-and-parser.md).
3. **Semantic analyzer**: scope stack of dictionaries; checks types before running. O(n) average.
4. **Compiler**: lowers statements to a flat list; blocks and loops become scope instructions
   and jumps, filled in after their targets are known (backpatching). O(n).
5. **Interpreter**: pure function `Step(program, state) → state`.

## 3. Instruction set

| Instruction | Fields | Visible? | State |
|---|---|---|---|
| `DeclareInstruction` | name, type, optional initializer | yes | implemented |
| `AssignInstruction` | name, value expression | yes | implemented |
| `OutputInstruction` | value, append newline | yes | implemented |
| `BranchInstruction` | kind, optional condition, false target | yes | implemented |
| `LoopControlInstruction` | break or continue, scopes to close, target | yes | implemented |
| `JumpInstruction` | target | silent | implemented |
| `EnterScopeInstruction` | scope kind | silent | implemented |
| `ExitScopeInstruction` | | silent | implemented |
| `DeclareArrayInstruction` | name, type, length expression or element list | yes | implemented |
| `AssignElementInstruction` | name, index, value expression | yes | implemented |
| `ReadInputInstruction` | name, input type, declared type if new, index if an element | yes | implemented |

Every instruction carries the `SourceSpan` it came from. There is no `Halt`: the program is
finished when no visible instruction remains.

Expressions stay as trees and are evaluated recursively. They have no side effects, so the
compiler lowers `x += e` to `x = x + e` and `x++` to `x = x + 1`, and does the same for an
array element (`a[i] += e` stores `a[i] + e` into `a[i]`).

Example lowering:

```
while (i < 3) {      0  Branch (i < 3) else → 6     [line 1]
    print(i);        1  EnterScope (while body)      silent
    i++;             2  Output i                     [line 2]
}                    3  Assign i = i + 1             [line 3]
                     4  ExitScope                    silent
                     5  Jump → 0                     silent
                     6  (end of list)
```

A `for` loop adds an outer scope for its header variables:

```
EnterScope (for loop) · initializer · Branch else → X · EnterScope (for body) · body ·
ExitScope · update · Jump → Branch · X: ExitScope
```

`continue` closes the scopes inside the loop and jumps to the update (or to the condition of a
`while`). `break` does the same and jumps to X, or past the loop.

## 4. What one "step" means

One **Next Step** first carries out any *silent* instructions that are waiting and then exactly
one *visible* instruction. The highlighted line is the visible instruction **about to run**; it
is found by following jumps without executing anything.

Silent work is deliberately done late. A variable declared on the last line of a block is still
on screen after its step, and disappears when execution moves on. At the end of a program the
remaining silent work is never needed, so the last blocks' variables stay visible.

**Termination:** every cycle in a compiled program passes through a `Branch` (a `for` without a
condition gets one that is always true). So a loop cannot repeat without taking a step, the
silent run before a step always ends, and the step limit stops every endless loop.

## 5. State model

`ExecutionState` is an immutable record:

| Field | Meaning |
|---|---|
| `Status` | `Ready`, `Paused`, `WaitingForInput`, `Completed`, `Faulted` |
| `InstructionPointer` | Where the next step starts (possibly silent work); after a fault, the failing instruction |
| `NextLine` | Line to highlight; null when completed |
| `StepCount` | Steps taken; used by the step limit |
| `Scopes` | Immutable stack of scopes (outermost first); each has a kind, lists variables in declaration order and maps name → position |
| `Output`, `OutputLength` | Immutable list of output chunks and their total length |
| `StoredTextLength` | Characters of text stored by all steps so far; bounds the history |
| `ExecutedSpan` | Source of the last step, for explanations |
| `Change` | What the last step wrote: name, old value, new value, whether it declared, and the index for an array element |
| `Reads` | Array elements the last step read, without repeats; used for highlighting |
| `Written` | Text the last step added to the output; null for other steps |
| `Control` | For a condition, `break` or `continue`: its kind and the condition's value |
| `Pending` | While waiting: the variable, type, index, and why the last text was rejected |
| `Inputs` | Immutable list of accepted inputs, in order |
| `Received` | The input the last step stored; null for other steps |
| `Error` | Runtime diagnostic, if faulted |

A variable declared without a value has a null value, shown as unassigned.

"Running" is not a state of the program; it is the UI repeatedly asking for the next step.

## 6. History and Previous Step

`DebugSession` keeps `List<ExecutionState> history` and a `cursor`.

- **Next**: if the cursor is behind the end, move forward; otherwise compute `Step` and append.
- **Previous**: move the cursor back. The earlier state is restored exactly: variables, arrays,
  output, input and error.
- **Reset**: keep only the initial state.
- Stepping back and forward replays recorded states, so input is not asked twice.

Immutable collections use **structural sharing**: a new state reuses everything that did not
change. A variable update costs O(log v). History memory is O(steps × log v) for scalars. An
array write creates O(log n) new tree nodes in an `ImmutableList` (n ≤ 100) and shares the rest.

Alternatives: an *undo log* uses less memory but needs a correct inverse for every instruction;
*replay from the start* uses almost none but makes Previous O(steps). With a 5,000-step limit,
snapshots are the simplest correct option.

The history holds at most `MaxSteps + 2` states (start, 5,000 steps, one limit fault).

A bound on states is not a bound on memory: each step may create new text. So the interpreter also
adds up the characters every step stores (`Change.NewValue`) and stops the run past 1,000,000
(`CL4010`). The count is simple and repeatable rather than exact: a copy is counted although it
shares the original's memory. Output has its own limit.

## 7. Input

A reading line runs in two pure functions, so nothing ever blocks.

1. `Step` reaches a `ReadInputInstruction`, checks the index if the target is `a[i]`, and returns
   status `WaitingForInput` without advancing or counting a step.
2. `ProvideInput(program, state, text)` parses the text. Valid text is stored and the step is
   completed. Invalid text leaves the state waiting, with a `CL4009` reason in `Pending`.

`DebugSession.SubmitInput` replaces the waiting state in the history with the result, so one
reading line is one step and Next replays it without asking. `CanStepForward` is false while the
newest state waits.

Accepted text: `int` is digits with an optional sign; `double` adds an optional dot (invariant
culture, no exponent, `NaN` or `Infinity`); `bool` is `true` or `false`; surrounding spaces are
ignored for these three. A `string` is taken exactly, up to 1,000 characters.

## 8. Errors

- Compile-time diagnostics (lexer, parser, semantics) block execution and carry a code,
  message, position and optional suggestion.
- Runtime errors produce a `Faulted` state that stays in history, so the student can step back
  and inspect what led there.
- An array length is checked (1 to 100, `CL4008`) before anything is allocated, and every index
  is checked (`CL4004`).
- A failing instruction changes nothing: memory and output stay as they were before it, and it
  remains the highlighted line.
- Hitting the step limit (`CL4006`) is reported as a probable infinite loop. Too much output is
  `CL4007`, too much stored text `CL4010`.

## 9. Worked trace

Program:

```
1  int total = 0;
2  for (int i = 1; i <= 2; i++) {
3      total += i;
4  }
5  print(total);
```

The states, checked by the test `Trace_ForLoop_MatchesTheDesignDocument`:

| Step | Executed | Next line | total | i | Output |
|---|---|---|---|---|---|
| 0 | — | 1 | — | — | |
| 1 | `int total = 0` | 2 (init) | 0 | — | |
| 2 | `int i = 1` | 2 (check) | 0 | 1 | |
| 3 | `1 <= 2` → true | 3 | 0 | 1 | |
| 4 | `total += 1` | 2 (update) | 1 | 1 | |
| 5 | `i++` | 2 (check) | 1 | 2 | |
| 6 | `2 <= 2` → true | 3 | 1 | 2 | |
| 7 | `total += 2` | 2 (update) | 3 | 2 | |
| 8 | `i++` | 2 (check) | 3 | 3 | |
| 9 | `3 <= 2` → false | 5 | 3 | 3 | |
| 10 | loop scope closes, `print(total)` | — | 3 | — | `3` |
