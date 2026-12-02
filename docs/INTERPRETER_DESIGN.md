# Interpreter and Execution Design

> The lexer, parser, semantic analyzer and expression evaluator exist (Milestones 3–4). The
> compiler, interpreter and history are design only; see
> [PROGRESS.md](PROGRESS.md).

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
4. **Compiler**: turns control flow into jumps.
5. **Interpreter**: pure function `Step(program, state) → state`.

## 3. Instruction set (planned)

`Declare`, `Assign`, `AssignElement`, `ReadInput`, `Output`, `Branch` (condition, false target),
`Jump`, `EnterScope`, `ExitScope`, `Halt`.

Expressions stay as trees and are evaluated recursively. They have no side effects, so the
compiler can lower `x += e` to `x = x + e` (including for array elements).

Example lowering:

```
while (i < 3) {          0  Branch (i < 3) else → 5     [line 1, visible]
    print(i);            1  EnterScope
    i++;                 2  Output i                    [line 2, visible]
}                        3  Assign i = i + 1            [line 3, visible]
                         4  ExitScope ; Jump → 0
                         5  Halt
```

(Shown compactly: `ExitScope` and `Jump` are two instructions in the implementation.)

## 4. What one "step" means

One **Next Step** executes exactly one *visible* instruction (declaration, assignment, output,
input or condition check) and then any silent instructions (scope and jump) up to the next
visible one. The highlighted line is the instruction **about to run**.

## 5. State model

`ExecutionState` is an immutable record:

| Field | Meaning |
|---|---|
| `InstructionPointer`, `CurrentLine` | Position |
| `Status` | `Ready`, `Paused`, `WaitingForInput`, `Completed`, `Faulted` |
| `Scopes` | Immutable stack of scopes; each holds name → (type, value) |
| `Output` | Immutable list of output chunks |
| `Inputs` | Values consumed so far |
| `Changes` | What the last step wrote (variable, array index) for highlighting |
| `LastCondition` | Result of the last condition, for explanations |
| `StepCount` | Used by the step limit |
| `Error` | Runtime diagnostic, if faulted |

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
array write copies at most that array's references, O(log n) with `ImmutableList` (n ≤ 100).

Alternatives: an *undo log* uses less memory but needs a correct inverse for every instruction;
*replay from the start* uses almost none but makes Previous O(steps). With a 5,000-step limit,
snapshots are the simplest correct option.

## 7. Input

When a `ReadInput` instruction has no value available, `Step` returns the state with status
`WaitingForInput` without advancing. The UI submits text; it is parsed to the required type;
invalid text leaves the state waiting and shows a message.

## 8. Errors

- Compile-time diagnostics (lexer, parser, semantics) block execution and carry a code,
  message, position and optional suggestion.
- Runtime errors produce a `Faulted` state that stays in history, so the student can step back
  and inspect what led there.
- Hitting the step limit is reported as a probable infinite loop.

## 9. Worked trace

Program:

```
1  int total = 0;
2  for (int i = 1; i <= 2; i++) {
3      total += i;
4  }
5  print(total);
```

Expected states (this becomes an integration test in Milestone 7):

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
| 9 | `3 <= 2` → false | 5 | 3 | — | |
| 10 | `print(total)` | — | 3 | — | `3` |
