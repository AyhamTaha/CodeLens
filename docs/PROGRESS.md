# Progress

## Status

| Milestone | State |
|---|---|
| 1 Setup | **Done** (2026-12-02) |
| 2 UI shell and prototype | Not started |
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

Note: when the first component-scoped `.razor.css` file is added, restore
`<link href="CodeLens.Web.styles.css" rel="stylesheet" />` in `wwwroot/index.html`.

## What to be able to explain

- **Two projects:** the engine can be tested without a browser, and a test fails if it ever
  references a UI framework.
- **`SourceSpan`:** a small immutable value type; every token, node and error will carry one.
- **`Diagnostic`:** student mistakes are data, so several can be collected and displayed.
- **`ExecutionLimits`:** one place for every safety bound; tests can pass smaller values.

## Next: Milestone 2

Workspace layout and a prototype screen with clearly labelled sample data, CodeMirror editor
integration, design tokens. Needs approval for the npm packages.
