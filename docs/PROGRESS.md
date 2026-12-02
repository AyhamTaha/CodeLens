# Progress

## Status

| Milestone | State |
|---|---|
| 1 Setup | **Done** (2026-12-02) |
| 2 UI shell and prototype | **Built** (2026-12-02), awaiting design review |
| 3–12 | Not started |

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

## Next: Milestone 3

Lexer and parser with tests, following the language specification.
