# CodeLens

An educational tool that shows beginners what their code does, one step at a time.
University project for Concepts of Programming, written in C# with .NET 10 and Blazor WebAssembly.

**Current state:** Milestone 1 (project setup). Code cannot be run in the app yet.
See [docs/PROGRESS.md](docs/PROGRESS.md).

## Requirements

.NET SDK 10.0.402 or a later 10.0 feature band.

## Run

```powershell
dotnet run --project src/CodeLens.Web
```

Then open http://localhost:5080.

## Test

```powershell
dotnet test CodeLens.slnx
```

## Layout

```
src/CodeLens.Core/          language and execution engine (no UI)
src/CodeLens.Web/           Blazor WebAssembly interface
tests/CodeLens.Core.Tests/  xUnit tests
docs/                       design documents
.claude/                    project skills and preview configuration
```

## Documents

[Plan](docs/PROJECT_PLAN.md) ·
[Architecture](docs/ARCHITECTURE.md) ·
[Language](docs/LANGUAGE_SPECIFICATION.md) ·
[Interpreter](docs/INTERPRETER_DESIGN.md) ·
[UI/UX](docs/UI_UX_GUIDELINES.md) ·
[Testing](docs/TESTING_STRATEGY.md) ·
[Environment](docs/DEVELOPMENT_ENVIRONMENT.md)
