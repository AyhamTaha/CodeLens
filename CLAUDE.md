# CodeLens — project instructions

University Concepts of Programming project: a step-by-step educational code visualizer.
The user is a CS student who must be able to explain the implementation.

## Read first
`docs/PROGRESS.md` (current state), `docs/ARCHITECTURE.md`, `docs/JAVA_SPECIFICATION.md`,
`docs/JAVA_PLAN.md`, `docs/INTERPRETER_DESIGN.md`.

## Commands
- Build: `dotnet build CodeLens.slnx`
- Test: `dotnet test CodeLens.slnx`
- Run: `dotnet run --project src/CodeLens.Web`
- Editor bundle (after editing `tools/editor/src`): `npm --prefix tools/editor run build`; commit the output

## Hard rules
- Application code is C#/.NET 10 and Blazor WebAssembly. JavaScript only for browser/editor interop.
- `CodeLens.Core` never references Blazor, ASP.NET or JS.
- Never execute student code through reflection, Roslyn scripting, `eval`, processes, files or network.
- Never use `MarkupString` with student-provided data.
- Only claim language features that are implemented and tested. Spec changes need the user's approval.
- Never claim tests passed without running them. Never hide failures.
- Ask before: new dependencies, installs, downloads, external accounts, destructive Git operations,
  or changes to academic scope.
- No secrets in the repository.

## C# standards
- Nullable enabled; warnings are errors.
- File-scoped namespaces; one main type per file (small related records and enums, such as
  syntax nodes, may share one); `sealed` by default.
- Immutable records for tokens, syntax nodes and execution state.
- Parse and format numbers with `CultureInfo.InvariantCulture`.
- Student mistakes are `Diagnostic` values, not thrown exceptions that reach the UI.
- Interfaces only where they provide a real seam. No speculative abstractions.

## Workflow
- Work one stage at a time (`docs/JAVA_PLAN.md`).
- Engine behaviour: test first.
- After each feature: build, test, review diff, update docs and `docs/PROGRESS.md`.
- Commit after stable milestones with meaningful messages.
- At each milestone, explain purpose, design, data structures, complexity, trade-offs and limits.

## Project skills
`.claude/skills/`: `interpreter-development`, `blazor-ui`, `testing-standards`.
