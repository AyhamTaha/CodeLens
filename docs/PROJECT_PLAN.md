# Project Plan

> The original plan of 2026-12-02, kept for history. The project then moved to Java:
> see [JAVA_PLAN.md](JAVA_PLAN.md) and [PROGRESS.md](PROGRESS.md).

## 1. Goal

CodeLens: a step-by-step visualizer for beginners, written in C# with Blazor WebAssembly.

## 2. MVP and optional features

**MVP:** the language in [LANGUAGE_SPECIFICATION.md](LANGUAGE_SPECIFICATION.md); Run, Pause,
Next, Previous, Reset; current line; memory and array panels; input and output; diagnostics;
examples and a few exercises; one polished theme; responsive layout.

**Optional (only after MVP):** second theme, breakpoints, automatic exercise checking,
functions and call stack, `char` and casts, array aliasing, shareable links, local saving.

## 3. Milestones

Order adjusted so each milestone builds on tested code.

| # | Milestone | Done when |
|---|---|---|
| 1 | Setup: solution, projects, Git, tests, docs | Builds, tests pass, shell loads |
| 2 | UI shell + prototype with sample (clearly labelled) data + CodeMirror | Design reviewed by the student |
| 3 | Lexer and parser for the whole grammar's basic statements | Parser tests pass |
| 4 | Semantics, types, expression evaluation | Type rules and expression tests pass (whole programs run from M5) |
| 5 | Compiler, interpreter, state, DebugSession (including Previous at engine level) | Traces and history tests pass |
| 6 | Connect UI: editor, toolbar, memory panel, current line | A straight-line program can be stepped both ways |
| 7 | `if`/`else`, `while`, `for`, `break`, `continue`, step limit | Worked trace test passes |
| 8 | Arrays and array panel | Bounds and update tests pass |
| 9 | Input, output console, examples, exercises, guide | Every example has a passing test |
| 10 | Edge cases, error messages, suggestions, Reset/Previous in the UI | Error catalogue reviewed |
| 11 | Polish, accessibility, responsive, CSP, browser tests | Checklist complete |
| 12 | Full test run, code review, security review, academic pack | Demo rehearsed |

If time runs short, cut in this order: exercises, theme toggle, `break`/`continue`.
A first end-to-end demo exists at Milestone 6.

## 4. Technical risks

| Risk | Impact | Mitigation |
|---|---|---|
| Editor JavaScript interop (cursor, highlighting, bundling) | Delays UI | Keep one small interop module; plain `textarea` fallback |
| Run loop freezes the single browser thread | Unusable UI | Timer-based stepping, bounded operations, limits |
| History memory growth | Slow tab | Immutable sharing, 5,000-step cap, measure in M5 |
| Scope creep in the language | Unfinished MVP | Spec is the contract; changes need approval |
| Parser stack overflow on deep input | Crash | Nesting limit with tests |
| Explanations drift from behaviour | Teaches wrong ideas | Generate explanations from execution data |
| Student cannot explain the code | Academic risk | Explanation notes per milestone in `docs/notes/` |

## 5. Academic deliverables (Milestone 12)

Project explanation, architecture overview, execution traces, demo script, testing summary,
likely professor questions with answers. Notes are collected from Milestone 3 onward.

## 6. Open questions for the student

- Submission deadline and demo length?
- Does the course require a particular syntax or topic order?
- Must the project be on GitHub?
