# Progress

## Status

| Milestone | State |
|---|---|
| 1 Setup | **Done** (2026-12-02) |
| 2 UI shell and prototype | **Done** (2026-12-02), student moved on to M3 |
| 3 Lexer and parser | **Done** (2026-12-02) |
| 4 Semantics and expressions | **Done** (2026-12-02) |
| 5 Compiler, interpreter and history | **Done** (2026-12-02) |
| 6 Connect the interface | **Done** (2026-12-02) |
| 7 Control flow | **Done** (2026-12-02) |
| 8 Arrays | **Done** (2026-12-02) |
| 9 Input, examples, exercises, guide | **Done** (2026-12-02) |
| 10 Edge cases and error messages | **Done** (2026-12-02) |
| 11 Polish, accessibility, responsive, CSP, browser tests | **Done** (2026-12-02) |
| 12 Final test run, reviews, academic pack | **Done** (2026-12-02), except the student's own rehearsal |

## Milestone 1

Delivered:
- `CodeLens.slnx` with `CodeLens.Core`, `CodeLens.Web` (Blazor WebAssembly), `CodeLens.Core.Tests`.
- First core types: `SourceSpan`, `Diagnostic`, `ExecutionLimits`.
- Placeholder page that states no code can run yet.
- Planning documents, `CLAUDE.md`, project skills, Git repository.

Verified:
- `dotnet build CodeLens.slnx`: 0 warnings, 0 errors.
- `dotnet test CodeLens.slnx`: 6 passed, 0 failed, 0 skipped.
- App loaded in the built-in browser at `http://localhost:5080`; no failed requests after
  removing a link to a not-yet-existing scoped stylesheet.

Not verified: other browsers, mobile widths, published (Release) build.

## Milestone 2

Delivered:
- Workspace layout: toolbar, code editor, problems list, step explanation, memory, arrays,
  output and input panels.
- CodeMirror 6 editor with CodeLens colouring, line numbers, current-line and error markers.
- Four preview screens (mid-run, waiting for input, error, empty) from `Preview/PreviewData.cs`.
  **All values, explanations and error messages are hand-written.** Execution buttons are disabled.

Verified:
- Build 0 warnings, 0 errors; 6 tests passed (no new tests: no engine logic was added).
- Release publish produced the editor bundle.
- Built-in browser at 1366x900: all four screens; typing in the editor; Esc then Tab leaves it;
  typed text survives switching screens. At 375px: no horizontal page scroll (mid-run screen,
  top of page inspected).
- A crash in `ArrayPanel` (Razor read `@array.ElementType[...]` as string indexing) was found
  in the browser and fixed.

Not verified: other browsers, real touch devices, screen readers, contrast ratios, the published
build running in a browser. No component tests yet (bUnit planned for Milestone 6).

## What to be able to explain

- **Two projects:** the engine can be tested without a browser, and a test fails if it ever
  references a UI framework.
- **`SourceSpan`, `Diagnostic`:** student mistakes are data with a position.
- **`ExecutionLimits`:** one place for every safety bound.
- **Components and `WorkspaceView`:** panels only draw the data passed in, so the interpreter can
  later replace the sample data without rewriting them.
- **JavaScript interop:** `CodeEditor` → `EditorInterop` → `editor.js`. C# sends text and line
  numbers; JavaScript sends typed text back. Colouring is cosmetic and separate from the C# lexer.

## Milestone 3

Delivered:
- `Lexer`, `TokenKind`, `Token` for all of specification section 2.
- Syntax tree records and a recursive descent `Parser` for the whole grammar (section 11),
  including `if`, loops and arrays, which are executed in later milestones.
- Diagnostics with codes (CL1xxx lexer, CL2xxx parser), error recovery, messages for common
  unsupported C# syntax, nesting limits.
- `SourceSpan` gained an `Offset` and `Through`.
- Study notes: `docs/notes/M3-lexer-and-parser.md`.

Verified:
- Tests were first run against empty stubs (187 failed, 9 passed), then against the
  implementation. Final: 208 passed, 0 failed, 0 skipped.
- `dotnet build CodeLens.slnx`: 0 warnings, 0 errors.

Not done: the app does not call the parser yet. No semantic checks, so type errors, undeclared
names and `break` outside a loop are accepted for now.

## Milestone 4

Delivered:
- `ProgramChecker`, `SemanticAnalyzer`: names, block scopes, no shadowing, the operator type
  table, conditions, loop control and array rules for the whole grammar; "did you mean" hints.
- `Value` types and `ExpressionEvaluator` for every expression, with runtime diagnostics
  (CL4xxx) for unassigned reads, division by zero, overflow, bad index and long text.
- Specification clarified (array use, compound assignment, `double` overflow).
- Study notes: `docs/notes/M4-types-and-evaluation.md`.
- Fixed a parser bug found in review: a name in parentheses reported the wrong error position.

Verified:
- First run against stubs: 132 failed, 215 passed. The position test failed (2 cases) before
  its fix.
- `dotnet build CodeLens.slnx`: 0 warnings, 0 errors. `dotnet test`: 349 passed, 0 failed,
  0 skipped.

Not done: no statement is executed yet; the app does not call the checker.

## Milestone 5

Delivered:
- `Compiler` and the `Declare`, `Assign` and `Output` instructions; `x += e` and `x++` are
  rewritten as assignments.
- `ExecutionState`, `Scope`, `Variable`, `VariableChange` and the pure `Interpreter.Step`.
- `DebugSession`: Next, Previous and Reset over recorded states.
- Step limit (`CL4006`) and output limit (`CL4007`). Programs using features that cannot run yet
  are rejected (`CL5001`).
- Study notes: `docs/notes/M5-compiler-interpreter-history.md`.

Verified:
- First run against stubs: 43 failed, 349 passed.
- `dotnet build CodeLens.slnx`: 0 warnings, 0 errors. `dotnet test`: 392 passed, 0 failed,
  0 skipped.

Not done: `if`, loops, arrays and input cannot run; the app does not call the engine yet.

## Milestone 6

Delivered:
- `WorkspaceController`: edit, Next, Previous, Reset, Run and Pause over a `DebugSession`.
- `WorkspaceViewBuilder`, `StepExplainer`, `ValueFormatter`: everything shown is derived from
  the execution state.
- The page is connected: editor with current and error lines, toolbar, memory, output, problems
  and explanation. The hand-written preview screens were removed.
- `ExecutionState.Written`; limit numbers in messages no longer depend on the browser's culture.
- `tests/CodeLens.Web.Tests` with bUnit 2.15.2 (approved).
- Study notes: `docs/notes/M6-connecting-the-interface.md`.

Verified:
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test`: 434 passed, 0 failed, 0 skipped (395 engine, 39 interface).
- The culture test failed before its fix. The interface tests were written before the code but
  were not seen failing: the stubbed solution did not compile until the old panels were updated.
- Built-in browser at 1366x900: stepping the sample, Previous, Reset, Run, Pause, finishing,
  a divide-by-zero, a misspelled name. At 375px (error screen): no horizontal page scroll.

Not verified: other browsers, real touch devices, screen readers, the published build.

Behaviour to note: the first Next only checks the program and marks line 1; editing the code
discards the run; Reset returns to the start of the same program. Run speed is fixed at 600 ms.

Not done: `if`, loops, arrays and input; examples, guide, keyboard shortcuts.

## Milestone 7

Delivered:
- Compiler lowering for `if` / `else if` / `else`, `while`, `for`, `break`, `continue`
  (`Compiler.ControlFlow.cs`), with scope instructions and jumps.
- Interpreter: branches, loop control, block scopes; silent instructions run at the start of the
  following step. `ExecutionState.Control` records what a step decided.
- Interface: scopes named by block, explanations for conditions, `break` and `continue`, a new
  sample program. Font ligatures turned off after the editor drew `<=` as one symbol.
- Study notes: `docs/notes/M7-control-flow.md`.

Verified:
- First run before implementing: engine 33 failed, 394 passed; interface 14 failed, 40 passed.
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test`: 481 passed, 0 failed, 0 skipped (427 engine, 54 interface).
- The worked trace of the design document passes as a test. One row changed: the loop variable
  stays visible after the final false check and disappears on the next step.
- `while (true) { }` and `for (;;) { }` stop at 5,000 steps (tests).
- Built-in browser at 1366x900: the sample program stepped into the loop and run to the end
  (17 steps, output `Total: 14`); Run and Pause on an endless loop.

Not verified: reaching the step limit in the browser (about 50 minutes at the fixed Run speed),
phone width with nested scopes, other browsers.

Not done: arrays and input; speed control or "run to end".

## Milestone 8

Delivered:
- `DeclareArrayInstruction` and `AssignElementInstruction`; compound assignment and `++` / `--`
  on elements; length check (`CL4008`) before allocation; index check (`CL4004`).
- `ExecutionState.Reads` and `VariableChange.Index`.
- Interface: the array panel shows every element, marking the written one (with its old value)
  and the ones read; memory notes and explanations name the element; a new sample program.
- Study notes: `docs/notes/M8-arrays.md`.

Verified:
- First run before implementing: engine 40 failed, 425 passed; interface 12 failed, 54 passed.
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test`: 531 passed, 0 failed, 0 skipped (465 engine, 66 interface).
- Built-in browser at 1366x900: the sample program with read highlighting; an element write;
  an index outside the array. A 100-element array at 1366px and 375px scrolls inside its panel.
- Found in the browser and fixed: a long array made the whole page scroll sideways. No automated
  test covers it.

Not verified: other browsers, real touch devices, screen readers, the published build, speed
with many long arrays.

Behaviour to note: the array panel does not scroll to a changed element that is out of view.

Not done: input; speed control or "run to end".

## Milestone 9

Delivered:
- `ReadInputInstruction`, status `WaitingForInput`, `Interpreter.ProvideInput`,
  `DebugSession.SubmitInput`, input history in the state, rejection of unfit text (`CL4009`).
  The temporary "cannot run yet" rejection (`CL5001`) is gone: the whole language runs.
- Interface: input form with its error message, list of values read, Run continuing after an
  answer, output console that keeps the newest text in view.
- 10 examples, 5 exercises (with expected output, hint and one solution; not auto-checked), a
  question before replacing typed code, and a language guide at `/guide`.
- Study notes: `docs/notes/M9-input-and-library.md`.

Verified:
- First run before implementing: engine 43 failed, 462 passed; interface input tests 17 failed,
  67 passed. The test for leaving the page while a run waits failed before its fix. The library
  and guide tests were written together with the content and were not seen failing.
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test`: 620 passed, 0 failed, 0 skipped (505 engine, 115 interface).
- Every example, exercise solution, exercise starter and guide sample is run by a test.
- Built-in browser at 1366x900: an example with Run, two answers, a rejected one, keyboard focus
  on the input box; long output; the replace question; the guide, back, and a direct visit.
- At 375px: the replace question, an exercise, input into an array element with Previous and
  Next, and the guide; no horizontal page scroll where measured (question, array input, guide).

Not verified: other browsers, real touch devices, screen readers, the published build (in
particular a direct visit to `/guide` on a static host, which needs a fallback to `index.html`).

Behaviour to note: after Previous, Next replays the recorded input; Reset asks again. Typed
values are listed in the input panel and not echoed into the output.

Not done: speed control or "run to end", keyboard shortcuts, theme toggle.

## Milestone 10

Delivered:
- Better advice in the lexer, parser, semantic analyzer and runtime: habits from other languages
  (`String`, `boolean`, `Print`, `elif`, `and`, `Console.WriteLine`, `=+`), a name used after its
  block ended, a stray `;` before `{`, article-correct wording ("an int").
- Error catalogue: 94 example mistakes covering all 36 diagnostic codes, each checked to
  give exactly one problem with the expected advice. [ERROR_CATALOGUE.md](ERROR_CATALOGUE.md) is
  written from those runs and a test fails if it goes out of date.
- Robustness test: 3,000 seeded random programs; none may throw or run on, and every problem they
  produce must carry a suggestion.
- Interface: text typed but not sent is cleared by Reset, Previous or an edit; a full problem list
  says that only 20 are listed at a time.
- Study notes: `docs/notes/M10-errors.md`.

Verified:
- First run of the new engine tests before implementing: 61 failed, 540 passed. Of the later
  tests, the one-element index message, the leftover input text and the full problem list failed
  before their fixes. Previous and Reset after a runtime error already behaved correctly.
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test CodeLens.slnx`: 721 passed, 0 failed, 0 skipped (602 engine, 119 interface).
- Built-in browser at 1366x900: two misspellings with their advice; input, then an index fault,
  Previous, Reset; text typed but not sent, Reset, and an empty box on the next request.
- At 375px: 22 mistakes give 20 problems and the note, with no horizontal page scroll.

Not verified: other browsers, real touch devices, screen readers, the published build.

Known limits: while there are grammar errors, name and type errors are not reported yet. That
every message has advice is shown by tests on examples, not enforced by the type system.

## Milestone 11

Delivered:
- Content security policy (see [ARCHITECTURE.md](ARCHITECTURE.md)); the import map was removed
  so that no inline script is needed.
- Keyboard shortcuts (F10, F9, Ctrl+Enter), run speed (slow, normal, fast), `Esc` closes the
  examples list, screen-reader announcements are off during Run.
- Contrast: a weaker selection colour and a visible input border.
- Narrow screens: the toolbar stays at the top; a step no longer moves the page.
- The editor grows with the code up to 60% of the screen height, then scrolls inside.
- Study notes: `docs/notes/M11-polish-and-security.md`.

Verified:
- Before implementing: 19 contrast and policy tests failed; the keyboard, speed and
  announcement tests did not compile.
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test CodeLens.slnx`: 759 passed, 0 failed, 0 skipped (602 engine, 157 interface).
- Published build served by a local static server, in the built-in browser: it loads under the
  policy; an injected inline script was blocked; F10, F9, Ctrl+Enter, `Esc` then `Tab`, `Esc` in
  the list; shortcuts released on the guide page; a long program scrolls inside the editor and
  shows the current line.
- At 375px: 8 steps while reading memory left the page where it was; no horizontal page scroll.
- The development server also loads the page after these changes.

Browser tests (added after approval): `tests/CodeLens.Browser.Tests`, `Microsoft.Playwright`
1.65.2 with the installed Edge, 11 tests against the published site.
- `dotnet test CodeLens.slnx` with `CODELENS_BROWSER_TESTS=1`: 770 passed, 0 failed, 0 skipped
  (602 engine, 157 interface, 11 browser). Without it: 759 passed, 11 skipped.
- All 11 passed on their first run, as the behaviour already existed. As a check that they can
  fail, the narrow-screen test was run against the earlier editor script and failed.

Not verified: other browsers, real touch devices, screen readers, a real hosting service.

Known limits: a static host needs a fallback to `index.html` for a direct visit to `/guide`;
a keyboard user's focus is not moved when the focused button becomes disabled.

## Milestone 12

Delivered:
- Code review and security review: [academic/REVIEW.md](academic/REVIEW.md).
- Fixed: **Reset** stays available after stepping back to the start; long quoted text in
  messages is cut at 40 characters; long names and text wrap on narrow screens.
- Academic pack: [academic/README.md](academic/README.md). The execution traces are written by
  a test, and `DemoScriptTests` performs the demo script in Edge.

Verified:
- Before the fixes: 3 engine tests, 1 interface test and 1 browser test failed.
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test CodeLens.slnx` with `CODELENS_BROWSER_TESTS=1`: 778 passed, 0 failed,
  0 skipped (606 engine, 159 interface, 13 browser).
- Coverage: engine 98.98% of lines (engine tests), interface 96.01% (interface tests).

Not verified: other browsers, real touch devices, screen readers, a real hosting service. The
demo has been run by a test, not yet rehearsed by the presenter.

## History size limit (after Milestone 12, approved)

- A run may store at most 1,000,000 characters of text (specification section 9, `CL4010`).
  This fixes review finding F4.
- Before implementing: 16 engine tests and 1 interface test failed.
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test CodeLens.slnx` with `CODELENS_BROWSER_TESTS=1`: 798 passed, 0 failed, 0 skipped
  (625 engine, 159 interface, 14 browser).
- The heaviest program shapes tried keep at most 20 MB of history on desktop .NET.

## Open

- The exact input formats are not written in the language specification.

## Move to Java (approved 2026-12-03)

Plan: [JAVA_PLAN.md](JAVA_PLAN.md). The work was done on branch `java` and merged into `main` on
2026-12-05; the version before the move is commit `f93df9f`. The repository is at
<https://github.com/AyhamTaha/CodeLens>.

| Stage | State |
|---|---|
| J1 Java core | **Done** (2026-12-03) |
| J2 More basics | **Done** (2026-12-05) |
| J3 Deeper explanation | **Done** (2026-12-05) |
| J4 Methods and memory drawing | **Done** (2026-12-05) |
| J5 Checked exercises | **Done** (2026-12-05) |
| J6 New design | **Done** (2026-12-05) |
| J7 Final | **Done** (2026-12-05), except the student's own rehearsal |

### Published on GitHub Pages (2026-12-08)

Delivered: https://ayhamtaha.github.io/CodeLens/, published by `.github/workflows/pages.yml`.

Verified:
- The workflow run for commit 29e2747 succeeded: tests, publish and deploy.
- By hand in the built-in browser: the page loads (about 3 MB on the first visit), Next step,
  Previous, Run, a challenge check (an unsolved starter fails its 5 cases), the guide opened
  directly and the way back; at 375 wide no sideways scrolling. The only console error was the
  expected 404 status of the directly opened guide.

Not verified there: solving a challenge, reading input, other browsers, real phones.

### Additions after J7

Chosen on 2026-12-05, in this order: saved code, for-each, more array exercises, two-dimensional
arrays, challenges. The work was done on branch `additions` and merged into `main` on 2026-12-05.

| Addition | State |
|---|---|
| Saved code | **Done** (2026-12-05) |
| for-each | **Done** (2026-12-05) |
| Array examples and exercises | **Done** (2026-12-05) |
| Two-dimensional arrays | **Done** (2026-12-05) |
| Challenges | **Done** (2026-12-05) |

Saved code: the editor's code and lesson are kept in `localStorage` (`storage.js`, `WorkStorage`,
`AutoSave`) and restored when the page opens, unless something was already typed.

Verified: `dotnet build CodeLens.slnx` 0 warnings, 0 errors. `dotnet test CodeLens.slnx`: 1078
engine and 331 interface tests passed, 0 failed, 2 skipped (JDK comparison). Browser tests with
`CODELENS_BROWSER_TESTS=1`: 18 passed, including one that reloads the published page. The new
interface tests did not compile or failed before their code; the browser test was added after it.

for-each: `for (int x : a)` over any array, as in
[JAVA_SPECIFICATION.md](JAVA_SPECIFICATION.md), end of section 4. One new instruction
(`ForEachInstruction`); the loop's place in the array is part of its scope, so Previous restores it
and each method on the call stack keeps its own. The heap draws an array that only a loop still
holds. The language guide shows the loop.

Verified: `dotnet build CodeLens.slnx` 0 warnings, 0 errors. `dotnet test CodeLens.slnx` with
`CODELENS_BROWSER_TESTS=1`: 1128 engine, 344 interface and 18 browser tests passed, 0 failed, 2
skipped (JDK comparison). With `CODELENS_JDK_TESTS=1` the comparison with JDK 21, now with
for-each programs, passed: 2 of 2. A method-returned array was stepped through in the browser.
Engine and interface tests were written first and seen to fail.

Array examples and exercises: four new examples (counting with for-each, linear search, reversing
in place, bubble sort) and four checked exercises (count the passing marks, find a value, reverse an
array in a method, sort). Content only; the engine is unchanged. For each exercise one common mistake
is tested to fail the check. The check compares output only, so it cannot tell how a result was
reached (for example, whether `reverse` really changed the array or `main` printed it backwards).

Verified: `dotnet build CodeLens.slnx` 0 warnings, 0 errors. `dotnet test CodeLens.slnx` with
`CODELENS_BROWSER_TESTS=1`: 1128 engine, 378 interface and 18 browser tests passed, 0 failed, 2
skipped (JDK comparison). With `CODELENS_JDK_TESTS=1` the comparison, which includes every new
program and test case, passed: 2 of 2, about nine minutes.

Two-dimensional arrays, as in [JAVA_SPECIFICATION.md](JAVA_SPECIFICATION.md), end of section 4
(approved 2026-12-05). The heap model did not change: the outer array holds references to row
arrays. The heap draws the rows as objects of their own, reached as `grid[0]`, and explanations
name rows and places. Two examples, two checked exercises and a part of the language guide.
Limits: 100 rows, 100 in a row, 1,000 elements in one new array, and 500,000 array elements in one
run; the last one was added while implementing, to bound the memory of the history, and
one-dimensional programs cannot reach it. Two earlier expectations changed: `int[][]` is no longer
rejected, and `a[0].length` on a `String[]` is now reported as "not an array" with advice to write
`length()`.

Verified: `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
`dotnet test CodeLens.slnx` with `CODELENS_BROWSER_TESTS=1`: 1197 engine, 409 interface and 18
browser tests passed, 0 failed, 2 skipped (JDK comparison). With `CODELENS_JDK_TESTS=1` the
comparison with JDK 21, with new programs that use two dimensions, passed: 2 of 2. One example was
stepped through in the browser, with no console errors. The engine tests were written first and
seen to fail; most interface tests were run only together with their code.

Challenges (specification approved 2026-12-05): twelve problems, four each at Easy, Medium and
Hard (`Library/Challenges.cs`). A challenge is an `Exercise` with a `Level`; its solution is kept
for the tests and not shown. Passing every run marks an exercise or challenge as solved; the marks
are a set of ids in the controller, kept in `localStorage` (`codelens-solved`), and can be cleared
after a question. The engine did not change. The check compares output only, so it cannot require
recursion or an array, and the marks live in one browser; with two tabs open, the last one to save
wins.

After the challenges, hostile programs with two-dimensional arrays were run through temporary
tests, all of which ended or were stopped by a limit. One fault was found by reading the code and
confirmed by a test: a recursion passing one grid on under 150 names gave each row 13,651 names,
and the explanation of a write was 152,991 characters long. A row now lists each name once, and a
sentence names eight and counts the rest. The new tests were seen to fail first.

Trying the features by hand in the browser showed an error in the console: the editor scrolled to a
marked line after the text had been replaced by a shorter one. Fixed in `editor.js`; its browser
test was seen to fail first.

Verified on 2026-12-05: clean build with 0 warnings; with browser tests on, 1197 engine, 499
interface and 20 browser tests passed, none failed, and the 2 Java comparisons were skipped. Run
separately with JDK 21, after the last change to the engine and the library, they passed: 2 of 2.

### J7: final

Delivered:
- A code and security review of the Java version with hostile programs
  ([academic/REVIEW.md](academic/REVIEW.md)). Two findings fixed: the heap panel now draws about
  600 elements at a time and says how many arrays it leaves out; finding the values already known
  after a call is no longer quadratic.
- The demo script rewritten with scenes for the call stack, a shared array and a checked
  exercise; two more execution traces (a method that calls itself, two names for one array).
- The academic pack rewritten for Java; study notes in [notes/J7-final.md](notes/J7-final.md).

Verified:
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test CodeLens.slnx` with `CODELENS_BROWSER_TESTS=1`: 1412 passed, 0 failed, 2 skipped
  (1078 engine, 317 interface, 17 browser). The 2 skipped are the JDK comparison.
- JDK comparison (`CODELENS_JDK_TESTS=1`, JDK 21): 2 passed, 0 failed.
- Coverage: engine 97.55% of lines and 93.90% of branches by its own tests; interface 96.22% and
  90.68%.
- No vulnerable NuGet or npm package reported.
- The heap tests did not compile before the fix. The browser test for the heap was added after it.

Not verified: other browser engines, real touch devices, screen readers, a hosting service, time
and memory of heavy programs in the browser, the real course syllabus. The demo has been run by a
test, not rehearsed by the student.

### J6: a clearer design

Delivered:
- A light theme beside the dark one, following the device until the student chooses.
- "What just happened" now stands above the code, with room for three lines so the code does not
  jump. The right column holds what the program has: input (shown only once the program reads),
  memory, heap and output.
- The toolbar stays at the top at every width; two columns from 900px; a smaller header; the lesson
  card can be folded; no more all-capital labels.
- Study notes in [notes/J6-design.md](notes/J6-design.md).

Verified:
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test CodeLens.slnx` with `CODELENS_BROWSER_TESTS=1`: 1406 passed, 0 failed, 2 skipped
  (1078 engine, 312 interface, 16 browser). The 2 skipped are the JDK comparison, not run again:
  this stage changed neither the engine nor any program it compares.
- The new bUnit tests did not compile before the theme button existed. The two new browser tests
  were written before the change but not run against the old page.
- Built-in browser: light and dark at 1024 wide with two columns, the guide in light, the light
  workspace at 1366, waiting for input and a folded lesson; at 375 wide the page was measured to
  be no wider than the screen. No console errors.

Not verified: screen readers, other browsers, real touch devices. The new layout has not been
tried with students.

### J5: checked exercises

Delivered:
- **Check my solution** on every exercise: the program is run once for each of 3 or 4 cases and
  each result shows what was typed, and for a failure the expected output, the student's output and
  why a run was stopped. Steps already shown are not disturbed; editing removes old results.
- Four exercises now read their values (fix the loop, smallest value, write a method, change an
  array), so that printing the shown answer does not pass.
- Study notes in [notes/J5-checked-exercises.md](notes/J5-checked-exercises.md).

Verified:
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test CodeLens.slnx` with `CODELENS_BROWSER_TESTS=1`: 1383 passed, 0 failed, 2 skipped
  (1078 engine, 291 interface, 14 browser). The 2 skipped are the JDK comparison.
- JDK comparison (`CODELENS_JDK_TESTS=1`, JDK 21), now running every case of every exercise
  solution: 2 passed, 0 failed.
- Built-in browser: a failing check at 1280 and 375 wide (no sideways scrolling at 375), a compile
  error, and a repaired program passing all its cases. No console errors.

Not verified: screen readers, other browsers, real touch devices. The browser tests do not press
the check button. The exercises have not been tried with students.

Known limits: a check looks only at output, so a program that works out the answer in an
unintended way passes, and so does one that recognises the listed inputs. Progress is not saved.

### J4: methods, the call stack and the heap

Delivered:
- `static` methods with parameters, return values and recursion; a call stack that Previous steps
  back through.
- Arrays are references: assigning, passing, returning and comparing them. `==` between `String`s
  behaves as in Java.
- Memory draws the call stack; a Heap panel draws each array once, with the names that refer to
  it, and lists `String` objects.
- Examples (4 new), exercises (2 new), guide sections, editor colouring, error catalogue and
  execution traces. Study notes in [notes/J4-methods-and-memory.md](notes/J4-methods-and-memory.md).
- A check in the built-in browser found the method's name written twice in each frame. A test was
  changed, failed, and passed after the fix.

Verified:
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test CodeLens.slnx` with `CODELENS_BROWSER_TESTS=1`: 1345 passed, 0 failed, 2 skipped
  (1064 engine, 267 interface, 14 browser). The 2 skipped are the JDK comparison.
- JDK comparison (`CODELENS_JDK_TESTS=1`, JDK 21), now with programs for methods, references and
  `==`: 2 passed, 0 failed.
- Built-in browser: recursion, two names for one array, and `==` on text at 1280 wide; the call
  stack and heap also at 375 wide, with no sideways scrolling there. No console errors.

Not verified: screen readers, other browsers, real touch devices. The browser tests do not look at
the call stack or the heap. The pictures have not been tried with students.

The stage 3 restrictions in
[section 8 of the specification](JAVA_SPECIFICATION.md#8-differences-from-java) were approved on
2026-12-05.

### J3: deeper explanation

Delivered:
- A panel "How it was worked out": each expression of the last step rewritten line by line, from
  the source to its value. It follows Previous.
- Notes on whole-number division, `int` wrap-around, `char` used as a number, a side of `&&` or
  `||` that was not worked out, a value changed by being stored, and where a failure happened.
- The engine lists the evaluated parts; the history stores nothing new, because the step is
  repeated from the state before it. Study notes in
  [notes/J3-deeper-explanation.md](notes/J3-deeper-explanation.md).

Verified:
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test CodeLens.slnx` with `CODELENS_BROWSER_TESTS=1`: 1200 passed, 0 failed, 2 skipped
  (947 engine, 239 interface, 14 browser). The 2 skipped are the JDK comparison.
- JDK comparison (`CODELENS_JDK_TESTS=1`, JDK 21): 2 passed, 0 failed.
- The panel was looked at in the built-in browser at desktop and mobile widths, with no console
  errors and no sideways scrolling.

Not verified: screen readers, other browsers, real touch devices. The browser tests do not look
at the new panel. Whether the lines help a student has not been tried with students.

### J2: more basics

Delivered:
- `char`, casts `(int)` `(double)` `(char)`, `?:`, `switch` with `case`, `break` and `default`,
  `Math.abs` `max` `min` `pow` `sqrt` `round`, and `String` `length` `charAt` `equals`
  `equalsIgnoreCase` `substring` `indexOf` `toUpperCase` `toLowerCase`.
- `input.nextLine();` and `input.close();` on their own lines, and
  `input.next().charAt(0)` to read one character (approved 2026-12-05).
- Switch decisions and falling through are explained step by step; 4 new examples, guide
  sections and editor colouring; study notes in [notes/J2-more-basics.md](notes/J2-more-basics.md).
- Two J1 mistakes fixed: `1e20` was not read as a number, and joining a number with a `null`
  `String` element crashed the evaluator.
- A check in the built-in browser found that the list of values read lost its spaces. A test was
  added, failed, and passed after the fix.

Verified:
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- Tests: 928 engine, 186 interface and 14 browser passed (`CODELENS_BROWSER_TESTS=1`). The
  interface project skips the 2 JDK comparison tests unless they are asked for.
- JDK comparison (`CODELENS_JDK_TESTS=1`, JDK 21): 2 passed.
- In one run of everything at once, with the JDK comparison loading the machine,
  `HomeTests.Run_ShortProgram_Finishes` failed because its one second wait ran out. The
  interface tests passed when run again without the comparison.
- Reading a character was tried in the built-in browser, with no console errors.

Restrictions added while implementing J2, listed in
[section 8 of the specification](JAVA_SPECIFICATION.md#8-differences-from-java) and approved on
2026-12-05: both choices of `?:` of one kind; only `case value:` labels; `equals` takes a
`String`; only three casts and no `long` variables; case conversion one character at a time.

Not verified: the same gaps as for J1.

### J1: Java core

Delivered:
- Java program shape, `int`, `double`, `boolean`, `String`, `final`, `System.out`, `Scanner`,
  `if`, `while`, `do`-`while`, `for`, `break`, `continue`, one-dimensional arrays.
- Java behaviour: wrapping `int`, `double` printing, definite assignment, unreachable statements,
  exception names, `Scanner` reading from the typed line.
- Interface, examples (13), exercises (5), guide and editor colouring in Java. The Input panel
  shows what is still on the typed line.
- `JdkComparisonTests`; study notes in [notes/J1-java-core.md](notes/J1-java-core.md).

Verified:
- `dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test CodeLens.slnx` with `CODELENS_BROWSER_TESTS=1`: 896 passed, 0 failed, 2 skipped
  (713 engine, 169 interface, 14 browser). The 2 skipped are the JDK comparison.
- JDK comparison (`CODELENS_JDK_TESTS=1`, JDK 21): 2 passed, 0 failed.

- A check in the built-in browser found that the Input panel showed the text `View.LeftOnLine`
  instead of its value. A test was added, failed, and passed after the fix.

Not verified: other browsers, real touch devices, screen readers. The topic list is assumed, not
taken from the course syllabus. Academic documents other than the traces and demo script still
describe the earlier version.
