---
name: interpreter-development
description: Rules for changing the CodeLens lexer, parser, semantic analyzer, compiler, interpreter or execution history.
---

1. `docs/LANGUAGE_SPECIFICATION.md` is the contract. Do not add syntax without approval.
2. Pipeline stages stay separate: Lexing → Parsing → Semantics → Compilation → Execution.
3. Every token and node carries a `SourceSpan`.
4. `Step(program, state)` is pure: no mutation of the input state, no clock, randomness or I/O.
5. Expressions have no side effects; input is its own instruction.
6. Every loop or recursion over student input is bounded by `ExecutionLimits`.
7. Errors become `Diagnostic` values with a code, message, span and optional suggestion.
8. New behaviour needs a success test, a failure test and, if stateful, a Previous Step test.
9. Update `docs/INTERPRETER_DESIGN.md` when the state model or instruction set changes.
