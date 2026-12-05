# Interpreter and Execution Design

> Implemented, now for [Java stages 1 to 3](JAVA_SPECIFICATION.md). See [PROGRESS.md](PROGRESS.md)
> and the notes on [J1](notes/J1-java-core.md), [J2](notes/J2-more-basics.md),
> [J3](notes/J3-deeper-explanation.md), [J4](notes/J4-methods-and-memory.md),
> [J5](notes/J5-checked-exercises.md) and [J7](notes/J7-final.md).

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
   If that finds nothing, the **flow analyzer** checks that every variable has a value before it is
   read and that every statement can be reached, as `javac` does. What it works out about single
   nodes, the type of each `?:` and the value of each `case`, goes to the next stage in
   `SemanticInfo`, looked up by node identity.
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
| `ForEachInstruction` | element type, variable name, array expression, exit target | yes | implemented |
| `LoopControlInstruction` | break or continue, scopes to close, target | yes | implemented |
| `JumpInstruction` | target | silent | implemented |
| `EnterScopeInstruction` | scope kind | silent | implemented |
| `ExitScopeInstruction` | | silent | implemented |
| `NewArrayInstruction` | name, type, length expression or element list, whether it declares | yes | implemented |
| `CallInstruction` | a call that is a whole statement | yes | implemented |
| `ReturnInstruction` | optional value, whether it is the closing brace of a `void` method | yes | implemented |
| `AssignElementInstruction` | name, index, value expression | yes | implemented |
| `ReadInputInstruction` | name (none if the text is thrown away), Scanner method, declared type if new, index if an element | yes | implemented |
| `CreateScannerInstruction` | name | yes | implemented |
| `CloseScannerInstruction` | name | yes | implemented |
| `SwitchInstruction` | selector, cases with their targets, target when nothing matches | yes | implemented |
| `FallThroughInstruction` | the label being run into | yes | implemented |

Every instruction carries the `SourceSpan` it came from. There is no `Halt`: the program is
finished when no visible instruction remains in `main`.

Each method is compiled into its own list, with jump targets inside that list. A `void` method
ends with a `ReturnInstruction` for its closing brace.

Expressions stay as trees and are evaluated recursively. They have no side effects, so the
compiler lowers `x += e` to `x = x + e` and `x++` to `x = x + 1`, and does the same for an
array element (`a[i] += e` stores `a[i] + e` into `a[i]`).

Example lowering:

```
while (i < 3) {      0  Branch (i < 3) else → 6     [line 1]
    println(i);      1  EnterScope (while body)      silent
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

A for-each loop needs no condition or update. Its outer scope remembers the array and the next
index (`ForEachPlace`), not in a variable the program could see:

```
EnterScope (for loop) · T: ForEach, if none left → past · body · ExitScope · Jump → T ·
X: ExitScope
```

`ForEach` works out the array the first time (a call there is run like any other). If an element
is left, it opens the body scope and declares the loop variable in it, in the same step; if not,
it closes the loop scope and goes past X. `continue` closes the body scope and returns to T;
`break` goes to X. Each round is O(1), apart from the O(log v) of the immutable updates.

A `do`-`while` loop has its body first: `EnterScope · body · ExitScope · Branch else → past ·
Jump → start`.

A `switch` is one instruction that picks a target, followed by all its sections in order inside
one scope:

```
switch (k) {         0  EnterScope (switch)          silent
case 1:              1  Switch k: 1 → 2, 2 → 4, else → 6
    a = 1;           2  Assign a = 1
case 2:              3  FallThrough "case 2"
    break;           4  SwitchBreak → past 6
}                    5  (nothing else in this section)
                     6  ExitScope                    silent
```

(The numbers are positions; line 5 is shown only to keep the exit at 6.) `FallThrough` is
reached only by running on from the section above, because every case target lies after it. It
is a step of its own so that a missing `break` can be seen. Jumping to a later section adds the
variables declared above it to the scope without a value, since Java gives the whole body one
block.

`continue` closes the scopes inside the loop and jumps to the update (or to the condition of a
`while`). `break` does the same and jumps to X, or past the loop.

## 4. What one "step" means

One **Next Step** first carries out any *silent* instructions that are waiting and then exactly
one *visible* instruction. The highlighted line is the visible instruction **about to run**; it
is found by following jumps without executing anything.

Silent work is deliberately done late. A variable declared on the last line of a block is still
on screen after its step, and disappears when execution moves on. At the end of a program the
remaining silent work is never needed, so the last blocks' variables stay visible.

**Termination:** every cycle in a compiled program passes through a `Branch` or a `ForEach` (a
`for` without a condition gets a `Branch` that is always true). So a loop cannot repeat without taking a step, the
silent run before a step always ends, and the step limit stops every endless loop.

## 5. State model

`ExecutionState` is an immutable record:

| Field | Meaning |
|---|---|
| `Status` | `Ready`, `Paused`, `WaitingForInput`, `Completed`, `Faulted` |
| `InstructionPointer` | Where the next step starts (possibly silent work); after a fault, the failing instruction |
| `NextLine` | Line to highlight; null when completed |
| `StepCount` | Steps taken; used by the step limit |
| `Scopes` | Immutable stack of scopes (outermost first); each has a kind, lists variables in declaration order and maps name → position. The scope of a started for-each loop also has its `Place`: the array and the next index |
| `Output`, `OutputLength` | Immutable list of output chunks and their total length |
| `StoredTextLength` | Characters of text stored by all steps so far; bounds the history |
| `ExecutedSpan` | Source of the last step, for explanations |
| `Change` | What the last step wrote: name, old value, new value, whether it declared, and the index for an array element |
| `Reads` | Array elements the last step read, without repeats; used for highlighting |
| `Written` | Text the last step added to the output; null for other steps |
| `Control` | For a condition, `break` or `continue`: its kind and the condition's value. For a for-each header: also which element of which array |
| `Pending` | While waiting: the variable, Scanner method, index, and why the last line was not accepted |
| `InputBuffer` | What the Scanner has not yet taken from the last typed line; null if no line |
| `CreatedScanner` | The name, if the last step created the Scanner |
| `ScannerClosed`, `ClosedScanner` | Whether the Scanner is closed, and its name if the last step closed it |
| `Inputs` | Immutable list of accepted inputs, in order |
| `Received` | The input the last step stored; null for other steps |
| `Error` | Runtime diagnostic, if faulted |
| `Heap` | Every array created so far; the one numbered n is at position n - 1 |
| `Method` | The method being run; null for `main` |
| `Callers` | The frames waiting for a call to return, the oldest first |
| `Known` | Values the next instruction already has: returned calls and elements read before them |
| `Called`, `Returned` | What the last step did, if it entered or left a method |

A variable declared without a value is shown as unassigned. The flow analyzer guarantees that it
is never read in that condition. Java's `null`, found in a new `String[]`, is a value of its own.

"Running" is not a state of the program; it is the UI repeatedly asking for the next step.

### Heap and references

An array lives in `Heap`; a variable holds an `ArrayReference` with the array's number and element
type. Assigning or passing it copies the reference only. Writing an element replaces that one
array in the heap, so every variable referring to it shows the change. Nothing is removed from the
heap during a run; the interface draws only what can still be reached, and of that about 600
elements at a time, starting with the arrays the last step used.

A `String` value is immutable, so it is held directly. Java's `==` on two `String`s is reference
equality of the two .NET objects: the checker keeps one object for each distinct constant text,
and joining text always makes a new object.

### Two-dimensional arrays

An array of rows is an ordinary `ArrayValue` of rank 2 whose elements are references to other
arrays in the heap. `new int[2][3]` therefore adds three objects: the outer array, then its rows.
Nothing else is new in the memory model, so aliasing a row, replacing one and Previous work as they
do for any array.

Writing `a[i][j] = v` follows Java: the row `a[i]` first (which checks `i`), then `j`, then `v`,
and only then is `j` checked. The row that was found is kept (in `Known` across a call, in
`PendingInput` while waiting), so a method that replaces `a[i]` in the meantime does not move the
write. `a[i][j] += v` uses the same syntax node for the row it reads and the row it writes.

A run also counts the elements it has allocated (`HeapElements`, at most 500,000), because rows
let one step create far more than before and no array is ever removed from the history.

### Methods and the call stack

Expressions are still evaluated recursively, but a method takes many steps. When the evaluator
reaches a call without a value, it stops with a `CallRequest` holding the evaluated arguments. The
step then pushes a `CallFrame` (the caller's method, scopes, instruction position and `Known`
values) and starts the method with a new scope for its parameters. On return the frame is popped
and **the same instruction is run again**, now with the returned value in `Known`. A call that is
a whole statement is not run again: the caller moves to the next instruction.

Running an instruction again must not change its meaning. Variables of the caller cannot be
changed by the method, but arrays can, so elements read before the call are remembered in `Known`
too: in `a[0] + change(a)` the old `a[0]` is added, as in Java. Values are looked up by **node
identity**, so two calls written the same way are two calls.

The call stack is data in the state, so Previous works unchanged and deep recursion never deepens
the C# call stack. More than 100 waiting calls is a `StackOverflowError` (`CL4015`).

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

### How the last step was worked out

`Step` can be given a list to fill with one `Calculation` per expression it evaluates: what the
expression was for, every part except literals with its value in evaluation order, and the
result. The history does not keep this. `DebugSession.Calculations` repeats the step from the
state before the one shown, which gives the same result because `Step` is pure.

### Checking an exercise

`SolutionChecker` compiles the source once and runs it once for each `TestCase` (lines to type,
expected output) with the same `Interpreter` and limits, keeping only the current state, not a
history. A case passes if the program finishes and its output lines match; spaces at the ends of
lines and empty lines at the end are ignored. It fails with a reason if the output differs, the
run is stopped by an error or a limit, or the program asks for more input than the case has. A
program with compile errors is not run. The cost is O(cases × steps), at most 5,000 steps a case.

## 7. Input

Reading works like Java's `Scanner` and runs in two pure functions, so nothing ever blocks.

1. `Step` reaches a `ReadInputInstruction`. If `InputBuffer` still holds what the method needs, it
   takes it and the step is complete. Otherwise the status becomes `WaitingForInput`, without
   advancing or counting a step.
2. `ProvideInput(program, state, line)` takes from the typed line and keeps the rest in the buffer.
   An empty line (for a word) or one over 1,000 characters leaves the state waiting, with a
   `CL4011` reason in `Pending`. A word of the wrong kind faults with `CL4009`, as Java throws
   `InputMismatchException`.

`DebugSession.SubmitInput` replaces the waiting state in the history with the result, so one
reading line is one step and Next replays it without asking. `CanStepForward` is false while the
newest state waits.

`nextInt` takes a whole number with an optional sign; `nextDouble` also a dot, an exponent, `NaN`
or `Infinity`; `nextBoolean` takes `true` or `false` in any capitals. `next` takes one word and
`nextLine` the whole rest of the line.

## 8. Errors

- Compile-time diagnostics (lexer, parser, semantics, flow) block execution and carry a code,
  message, position and optional suggestion.
- Runtime errors produce a `Faulted` state that stays in history, so the student can step back
  and inspect what led there. Where Java would throw, the message starts with the exception name.
- Array lengths are checked (0 to 100, and 1,000 elements in all for a new two-dimensional array,
  `CL4008`) before anything is allocated, and every index
  is checked (`CL4004`), in the order Java evaluates.
- Text methods are checked the same way (`CL4013` for `null`, `CL4014` for a position outside
  the text), and reading from a closed Scanner is `CL4012`.
- An `int` wraps around on overflow and a `double` can become `Infinity` or `NaN`; neither is an
  error.
- A failing instruction changes nothing: memory and output stay as they were before it, and it
  remains the highlighted line.
- Hitting the step limit (`CL4006`) is reported as a probable infinite loop. Too much output is
  `CL4007`, too much stored text `CL4010`.

## 9. Worked trace

The statements of `main`, numbered from the first:

```
1  int total = 0;
2  for (int i = 1; i <= 2; i++) {
3      total += i;
4  }
5  System.out.println(total);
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
| 10 | loop scope closes, `System.out.println(total)` | — | 3 | — | `3` |
