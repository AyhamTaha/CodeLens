---
name: testing-standards
description: How to write and run CodeLens tests with xUnit.
---

1. Follow `docs/TESTING_STRATEGY.md`.
2. Failing test first for engine changes.
3. Names: `Method_Condition_Expectation`. Arrange, act, assert.
4. Prefer `[Theory]` for tables of inputs.
5. Integration tests run complete source programs and assert the final state and key steps.
6. Run `dotnet test CodeLens.slnx` and report the real counts, including failures and skips.
