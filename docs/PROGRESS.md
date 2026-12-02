# Progress

## Status

| Milestone | State |
|---|---|
| 1 Setup | **Done** (2026-12-02) |
| 2 UI shell and prototype | **Done** (2026-12-02), student moved on to M3 |
| 3 Lexer and parser | **Done** (2026-12-02) |
| 4 Semantics and expressions | **Done** (2026-12-02) |
| 5 Compiler, interpreter and history | **Done** (2026-12-02) |
| 6–12 | Not started |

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

## Next: Milestone 6

Connect the interface to the engine: editor, toolbar, memory panel, current line.
