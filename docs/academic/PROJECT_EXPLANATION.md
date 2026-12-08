# CodeLens: project explanation

## 1. The problem

A beginner reads a program as text, but a computer runs it as a sequence of changes to memory.
CodeLens shows that sequence: one step at a time, forwards and backwards, with the current line,
the variables, the call stack, the heap, the input, the output, how each expression was worked
out, and a sentence saying what just happened.

## 2. What it is, and what it is not

It is a web application written in C# (.NET 10, Blazor WebAssembly) that **interprets a
first-course subset of Java** inside the student's browser. No Java compiler or virtual machine
is involved: CodeLens has its own lexer, parser, type checker, compiler and interpreter.

The rule it holds itself to: a program CodeLens accepts behaves as it does in Java 21, except for
the limits and the differences listed in the [specification](../JAVA_SPECIFICATION.md), section 8.
It has no classes of the student's own, no objects, no `long` or `float`, no collections and no
exceptions to catch. Anything outside the subset is rejected with a message.

## 3. Architecture

```
source text
  -> Lexer             tokens
  -> Parser            syntax tree
  -> SemanticAnalyzer  names, scopes, types
  -> FlowAnalyzer      assigned before use, no unreachable statement
  -> Compiler          a flat list of instructions for each method
  -> Interpreter       Step(program, state) -> new state
  -> DebugSession      history of states and a cursor
  -> Blazor interface  draws the state at the cursor
```

| Project | Contains | May depend on |
|---|---|---|
| `CodeLens.Core` | the language engine | only .NET; a test checks it |
| `CodeLens.Web` | pages, components, services, four small scripts | `Core` |
| `CodeLens.Core.Tests` | engine tests | `Core` |
| `CodeLens.Web.Tests` | interface tests without a browser, comparison with a JDK | `Web` |
| `CodeLens.Browser.Tests` | tests of the published site in Edge | the published files |

The engine knows nothing about the screen, so it can be tested alone and could be given another
interface.

## 4. The parts

In the complexity column, n is the length of the source or the number of syntax nodes.

### 4.1 Lexer (`Lexing/Lexer.cs`)

- **Purpose:** turn characters into tokens, each with line, column and length.
- **How:** one pass from left to right with a very short lookahead. Keywords are found in a
  dictionary.
- **Data:** `Token`, `TokenKind`, `SourceSpan`.
- **Complexity:** O(n).
- **Trade-off:** written by hand rather than generated, so it is short and every message is ours.

### 4.2 Parser (`Parsing/`)

- **Purpose:** check the grammar and build the syntax tree.
- **How:** recursive descent, one method per grammar rule. Operator precedence is one method per
  level, lowest first. After an error it skips to a safe point and continues, so several
  mistakes are reported.
- **Data:** immutable records for expressions, statements and methods.
- **Complexity:** O(n).
- **Safety:** nesting is limited to 64, which bounds the C# call stack in every later stage.
- **Trade-off:** easy to read and to debug; a grammar change means changing code by hand.

### 4.3 Semantic analyzer (`Semantics/`)

- **Purpose:** find mistakes that are grammatical but meaningless: unknown names, wrong types, a
  lossy conversion, a call with the wrong arguments.
- **How:** the method names and types are collected first, so a method may be called above its
  declaration. Then each body is walked with a stack of scopes. Types are checked before running
  (static typing), with Java's widening and constant-narrowing rules.
- **Data:** `ScopeStack` (a list of dictionaries), `TypeSymbol`, `SemanticInfo` (facts about
  single nodes for the compiler).
- **Complexity:** O(n x d), where d is the scope depth, at most the nesting limit. The "did you
  mean" suggestion adds an edit distance for each visible name, only after a mistake.
- **Design point:** an expression with a mistake has no type (`null`), and later checks stay
  silent about it, so one mistake gives one message.

### 4.4 Flow analyzer (`Semantics/FlowAnalyzer.cs`)

- **Purpose:** two Java rules: a variable must have a value on every path that leads to a read of
  it, every statement must be reachable; and a method with a type must return on every path.
- **How:** one walk carrying a **set of variables that surely have a value** and whether the
  point is reachable. After `if`/`else` the sets are intersected.
- **Complexity:** O(statements x variables).
- **Trade-off:** like Java, it does not run the program: only constant conditions are used.

### 4.5 Compiler (`Compilation/`)

- **Purpose:** turn each method into a flat list of instructions with jumps.
- **How:** `if`, loops and `switch` become tests and jumps; a jump forward is written first and
  its target filled in afterwards (backpatching). `x += e` and `x++` become plain assignments.
- **Complexity:** O(n).
- **Why compile at all:** the position in a program becomes one number. Pausing, going back,
  waiting for input and calling a method are then easy, which they would not be inside a
  recursive tree walk.

### 4.6 Interpreter (`Execution/`)

- **Purpose:** carry out one step.
- **How:** `Step(program, state)` is a pure function. Silent instructions (open or close a scope,
  jump) run first, then one visible instruction. Expressions are evaluated by walking their tree;
  `&&`, `||` and `?:` evaluate only what Java would.
- **Data:** `ExecutionState`, `Scope` (an immutable list for order and an immutable dictionary
  for lookup), `Value` records.
- **Java behaviour:** `int` wraps on overflow, `double` gives `Infinity` and `NaN`, numbers print
  as in Java, `==` on `String`s compares objects.
- **Errors:** a runtime mistake is returned as data in a `Faulted` state, under Java's exception
  name; memory stays as before.
- **Input:** `Step` stops in a `WaitingForInput` state; `ProvideInput` finishes the line. What a
  read leaves on the typed line is kept for the next one, as `Scanner` does.
- **Complexity:** a step costs O(size of the expression), plus the text it builds. Finding a
  variable is O(d); replacing one is O(log v) for v variables in its scope.

### 4.7 Methods, call stack and heap (`Interpreter.Calls.cs`)

- **Purpose:** calls, returns, recursion and references.
- **How:** when evaluation meets a call without a value, it stops and asks for the method. The
  step pushes a `CallFrame` (method, scopes, position, values already worked out) and starts the
  method. After `return` the frame is popped and **the same line is run again**, now knowing the
  returned value.
- **Data:** the call stack is an immutable list inside the state; the heap is an immutable list
  of arrays; a variable holds a reference (the array's number).
- **Why not recurse in C#:** a step could not stop in the middle of a C# call, and a student's
  endless recursion would overflow the interpreter's own stack. Here it is a
  `StackOverflowError` after 100 waiting calls.
- **Subtlety:** running a line again must not change its meaning, so elements read before a call
  are remembered: in `a[0] + change(a)` the old value is added, as in Java. Values are looked up
  by node identity.
- **Two-dimensional arrays:** an array of rank 2 holds references to row arrays, so
  `new int[2][3]` adds three objects to the heap. Aliasing a row, replacing it and Previous need
  nothing new. In `a[i][j] = v` the row is found before `v` is worked out, as in Java.
- **for-each:** the loop's scope remembers the array and the next index, so every method on the
  stack has its own place, and Previous restores it.
- **Trade-off:** arrays are never removed from the heap during a run; the interface draws only
  those still reachable, and a run may create at most 500,000 elements.

### 4.8 Debug session (`Debugging/DebugSession.cs`)

- **Purpose:** Next, Previous and Reset.
- **How:** it keeps every state in a list and moves a cursor. Previous restores a moment exactly
  because it never has to undo anything. How expressions were worked out is not stored: the step
  is repeated, which gives the same result because it is pure.
- **Complexity:** moving is O(1). Memory is proportional to the number of steps (at most 5,000),
  and states share everything a step did not change (structural sharing). New text could still
  add up, so the text stored in a run is limited in total.
- **Trade-off:** storing how to undo each step would use less memory and need correct reverse
  code for every instruction.

### 4.9 Checking exercises and challenges (`Checking/SolutionChecker.cs`)

- **Purpose:** tell a student whether an answer behaves as asked.
- **How:** the program is run once for each case (lines to type, expected output) with the same
  interpreter and limits, without history; output lines are compared.
- **Complexity:** O(cases x steps).
- **Challenges:** twelve problems in three levels. A challenge is an exercise with a level, whose
  solution is not shown. Passing every case marks a task solved; the marks are a set of ids kept in
  the browser.
- **Limit:** passing a few cases does not prove a program correct, and the check reads only the
  output, so it cannot require recursion or an array.

### 4.10 Interface (`CodeLens.Web`)

| Part | Job |
|---|---|
| `WorkspaceController` | owns the code and the session; Run, Pause, Next, Previous, Reset, input, check |
| `WorkspaceViewBuilder`, `HeapViewBuilder` | pure functions from a state to what the panels draw |
| `StepExplainer`, `CalculationDescriber` | the words about the last step, read from the state |
| `Components/` | toolbar, editor, memory, heap, output, input, problems, library, check results |
| `editor.js`, `shortcuts.js`, `theme.js`, `storage.js` | the only hand-written JavaScript: editor, keys, theme, saved code and solved marks |

- **Run** is a loop that waits and then steps, on the browser's one thread. The wait is a
  function given to the controller, so tests run without real delays. A cancellation token stops
  exactly that run.
- **Explanations cannot disagree with execution**, because they are built from the same record
  of the step that the panels use.
- **The heap draws about 600 elements at a time**, because a recursion can keep far more alive
  than a page can draw.

## 5. Concepts of programming shown by the project

| Concept | Where to point |
|---|---|
| Tokens, grammar, syntax trees | lexer, parser |
| Operator precedence and associativity | `Parser.Expressions.cs` |
| Static typing, conversions, casts | semantic analyzer |
| Scope, lifetime, blocks | `ScopeStack`, `Scope`, the scope instructions |
| Definite assignment, reachability | `FlowAnalyzer` |
| Control flow as jumps | `Compiler.ControlFlow.cs`, trace 1 |
| Call stack, parameters, recursion | `Interpreter.Calls.cs`, trace 4 |
| Values and references, aliasing, heap | `ArrayReference`, trace 5 |
| Identity and equality | `==` and `equals` on `String`s |
| State and state transition | `ExecutionState`, `Interpreter.Step` |
| Pure functions and immutability | the interpreter and the history |
| Short-circuit evaluation | `ExpressionEvaluator` |
| Interpretation after compilation | compiler and interpreter |

The traces are in [EXECUTION_TRACES.md](EXECUTION_TRACES.md).

## 6. Limitations

- A subset of Java; see the specification, sections 8 and 9.
- The list of course topics is an assumption, not the university's syllabus.
- At most 5,000 steps, 100 elements per array (1,000 in all for a new two-dimensional one,
  500,000 created in one run), 1,000 characters per text, 100 waiting calls, 10,000 characters of
  output and 1,000,000 characters of stored text in one run.
- Unusual programs with several hundred operations on one line make steps and exercise checks
  slow ([review](REVIEW.md)).
- Name and type errors are reported only after grammar errors are fixed.
- One program and the solved marks are saved, in the browser they were made in; there are no
  files or accounts, and the marks can be edited by hand.
- Tested in Edge (and by hand in the Claude desktop app's browser), not in other engines, on real
  touch devices or with a screen reader.
- Published as static files on GitHub Pages (https://ayhamtaha.github.io/CodeLens/); it needs a
  connection to load, and opening `/guide` directly answers with status 404 although the page shows.

## 7. Possible extensions

Classes and objects, breakpoints, `printf`, sharing a program by link, exercises for the real
syllabus, another language.
