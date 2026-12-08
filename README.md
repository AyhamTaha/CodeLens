# CodeLens

An educational tool that shows beginners what their code does, one step at a time.
University project for Concepts of Programming, written in C# with .NET 10 and Blazor WebAssembly.

**Use it in the browser:** https://ayhamtaha.github.io/CodeLens/ (nothing to install; your code and
solved marks stay in your own browser).

**Current state:** CodeLens now runs a subset of **Java** ([plan](docs/JAVA_PLAN.md)); all stages, J1 to J7, are done. In
the browser you can write a Java program for a first course (variables including `char`, arrays with one or two dimensions,
`Scanner` input, output, `if`, `?:`, `switch`, loops (with for-each), casts, `Math` and `String` methods, your own
`static` methods and recursion), run it or step through it forwards and backwards, and watch the
current line, memory by block, the call stack, arrays and `String` objects in the heap, output, an
explanation of each step and how its expressions were worked out, line by line. There are built-in examples, a language guide, and exercises and challenges in three levels that
CodeLens checks by running your program with several inputs, marking the ones you solve.
Mistakes are reported with advice, listed in the
[error catalogue](docs/ERROR_CATALOGUE.md). The code is kept in the browser across reloads. There are a dark and a light theme. Keys: F10 next step, F9 previous,
Ctrl+Enter run or pause. See [docs/PROGRESS.md](docs/PROGRESS.md).

## Requirements

.NET SDK 10.0.402 or a later 10.0 feature band.

## Run

```powershell
dotnet run --project src/CodeLens.Web
```

Then open http://localhost:5080.

## Publish

Every push to `main` runs [the workflow](.github/workflows/pages.yml): engine and interface tests,
then a Release build published to GitHub Pages. A failing test stops the publish.

## Editor bundle

The JavaScript editor is committed as a built file, so Node.js is not needed to run CodeLens.
Rebuild it only after changing `tools/editor/`:

```powershell
npm --prefix tools/editor ci
```

```powershell
npm --prefix tools/editor run build
```

## Test

```powershell
dotnet test CodeLens.slnx
```

Browser tests and the comparison with an installed JDK are skipped unless switched on; see
[testing](docs/TESTING_STRATEGY.md).

## Layout

```
src/CodeLens.Core/          language and execution engine (no UI)
src/CodeLens.Web/           Blazor WebAssembly interface
tests/CodeLens.Core.Tests/  engine tests (xUnit)
tests/CodeLens.Web.Tests/   interface tests (xUnit, bUnit)
tests/CodeLens.Browser.Tests/  browser tests (Playwright, Microsoft Edge); skipped unless
                            CODELENS_BROWSER_TESTS=1, see docs/TESTING_STRATEGY.md
tools/editor/               source of the CodeMirror editor bundle
docs/                       design documents
.claude/                    project skills and preview configuration
```

## Documents

[Plan](docs/PROJECT_PLAN.md) ·
[Architecture](docs/ARCHITECTURE.md) ·
[Java subset](docs/JAVA_SPECIFICATION.md) ·
[Interpreter](docs/INTERPRETER_DESIGN.md) ·
[UI/UX](docs/UI_UX_GUIDELINES.md) ·
[Testing](docs/TESTING_STRATEGY.md) ·
[Environment](docs/DEVELOPMENT_ENVIRONMENT.md) ·
[Academic pack](docs/academic/README.md)
