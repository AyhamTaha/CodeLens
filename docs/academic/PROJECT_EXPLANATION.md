# CodeLens: project explanation

> **Not yet rewritten for Java.** This describes the version before the move to Java (commit
> `f93df9f`). It is rewritten in stage J7 of the [plan](../JAVA_PLAN.md).

## 1. The problem

A beginner reads a program as text, but a computer runs it as a sequence of changes to memory.
CodeLens shows that sequence: one step at a time, forwards and backwards, with the current line,
the variables, the arrays, the input, the output and a sentence saying what just happened.

## 2. What it is, and what it is not

It is a web application written in C# (.NET 10, Blazor WebAssembly) that **interprets its own
small teaching language** with C#-like syntax inside the student's browser. It is not C#: there
are no functions, classes, `char`, casts or `switch`. The exact language is the
[specification](../LANGUAGE_SPECIFICATION.md).

## 3. Architecture

```
source text
  -> Lexer             tokens
  -> Parser            syntax tree
  -> SemanticAnalyzer  names, scopes, types
  -> Compiler          flat list of instructions
  -> Interpreter       Step(program, state) -> new state
  -> DebugSession      history of states and a cursor
  -> Blazor interface  draws the state at the cursor
```

| Project | Contains | May depend on |
|---|---|---|
| `CodeLens.Core` | the language engine | only .NET; a test checks it |
| `CodeLens.Web` | pages, components, services, two small scripts | `Core` |
| `CodeLens.Core.Tests` | engine tests | `Core` |
| `CodeLens.Web.Tests` | interface tests without a browser | `Web` |
| `CodeLens.Browser.Tests` | tests of the published site in Edge | the published files |

The engine knows nothing about the screen, so it can be tested alone and could be given another
interface.

## 4. The parts

In the complexity column, n is the length of the source or the number of syntax nodes.

### 4.1 Lexer (`Lexing/Lexer.cs`)

- **Purpose:** turn characters into tokens, each with line, column and length.
- **How:** one pass from left to right, looking at most one character ahead. Keywords are found
  in a dictionary.
- **Data:** `Token`, `TokenKind`, `SourceSpan`.
- **Complexity:** O(n).
- **Trade-off:** written by hand rather than generated, so it is short and every message is ours.

### 4.2 Parser (`Parsing/`)

- **Purpose:** check the grammar and build the syntax tree.
- **How:** recursive descent, one method per grammar rule. Operator precedence is one method per
  level, lowest first. After an error it skips to a safe point and continues, so several
  mistakes are reported.
- **Data:** immutable records for expressions and statements.
- **Complexity:** O(n).
- **Safety:** nesting is limited to 64, which bounds the C# call stack in every later stage.
- **Trade-off:** easy to read and to debug; a grammar change means changing code by hand.

### 4.3 Semantic analyzer (`Semantics/`)

- **Purpose:** find mistakes that are grammatical but meaningless: unknown names, wrong types,
  `break` outside a loop.
- **How:** one walk of the tree with a stack of scopes. Types are checked before running
  (static typing). The only automatic conversion is `int` to `double`.
- **Data:** `ScopeStack` (a list of dictionaries), `TypeSymbol`.
- **Complexity:** O(n x d), where d is the scope depth, at most the nesting limit. The
  "did you mean" suggestion adds an edit distance for each visible name, only after a mistake.
- **Design point:** an expression with a mistake has no type (`null`), and later checks stay
  silent about it, so one mistake gives one message.

### 4.4 Compiler (`Compilation/`)

- **Purpose:** turn the tree into a flat list of instructions with jumps.
- **How:** `if`, `while` and `for` become tests and jumps; a jump forward is written first and
  its target filled in afterwards (backpatching). `x += e` and `x++` become plain assignments.
- **Complexity:** O(n).
- **Why compile at all:** the position in a program becomes one number. Pausing, going back and
  waiting for input are then easy, which they would not be inside a recursive tree walk.

### 4.5 Interpreter (`Execution/`)

- **Purpose:** carry out one step.
- **How:** `Step(program, state)` is a pure function. It reads a state and returns a new one.
  Silent instructions (open or close a scope, jump) run first, then one visible instruction.
  Expressions are evaluated by walking their tree; `&&` and `||` stop early.
- **Data:** `ExecutionState` (instruction pointer, scopes, output, what the step changed and
  read), `Scope` (an immutable list for order and an immutable dictionary for lookup), `Value`
  records for the five kinds of value.
- **Complexity:** a step costs O(size of the expression), plus the length of any text it builds.
  Finding a variable is O(d); replacing one is O(log v) for v variables in its scope.
- **Errors:** a runtime mistake is returned as data in a `Faulted` state; memory stays as before.
- **Input:** `Step` stops in a `WaitingForInput` state; `ProvideInput` finishes the line.

### 4.6 Debug session (`Debugging/DebugSession.cs`)

- **Purpose:** Next, Previous and Reset.
- **How:** it keeps every state in a list and moves a cursor. Previous restores a moment exactly
  because it never has to undo anything.
- **Complexity:** moving is O(1). Memory is proportional to the number of steps (at most 5,000),
  and states share everything a step did not change (structural sharing). New text is the one
  thing that could add up, so the text stored in a run is limited in total.
- **Trade-off:** the alternative, storing how to undo each step, uses less memory and needs
  correct reverse code for every instruction.

### 4.7 Interface (`CodeLens.Web`)

| Part | Job |
|---|---|
| `WorkspaceController` | owns the code and the session; Run, Pause, Next, Previous, Reset, input |
| `WorkspaceViewBuilder` | a pure function from a state to what the panels draw |
| `StepExplainer` | the sentence about the last step, read from the state |
| `Components/` | toolbar, editor, memory, arrays, output, input, problems, library |
| `editor.js`, `shortcuts.js` | the only hand-written JavaScript: the editor and the keys |

- **Run** is a loop that waits and then steps, on the browser's one thread. The wait is a
  function given to the controller, so tests run without real delays. A cancellation token stops
  exactly that run.
- **Explanations cannot disagree with execution**, because they are built from the same record
  of the step that the panels use.

## 5. Concepts of programming shown by the project

| Concept | Where to point |
|---|---|
| Tokens, grammar, syntax trees | lexer, parser, specification section 11 |
| Operator precedence and associativity | `Parser.Expressions.cs` |
| Static typing, type checking, widening | semantic analyzer |
| Scope, lifetime, blocks | `ScopeStack`, `Scope`, the scope instructions |
| Control flow as jumps | `Compiler.ControlFlow.cs`, trace 1 |
| State and state transition | `ExecutionState`, `Interpreter.Step` |
| Pure functions and immutability | the interpreter and the history |
| Short-circuit evaluation | `ExpressionEvaluator.Binary` |
| Interpretation after compilation | compiler and interpreter |

## 6. Limitations

- A teaching subset: no functions, so no call stack or recursion to visualize.
- At most 5,000 steps, 100 elements per array, 1,000 characters per text, and 1,000,000
  characters of text stored in one run.
- Name and type errors are reported only after grammar errors are fixed.
- Exercises are not checked automatically.
- Tested in Edge (and by hand in the Claude desktop app's browser), not in other engines, on real
  touch devices or with a screen reader.
- Not published to a hosting service; a host needs a fallback to `index.html` for `/guide`.

## 7. Possible extensions

Functions and a call stack, breakpoints, automatic exercise checking, a light theme, sharing a
program by link.
