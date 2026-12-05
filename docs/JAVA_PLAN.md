# Plan for the move to Java

Deadline: less than two weeks from 2026-12-03. The days below are working days, counted from
approval. Each stage ends with all tests passing and a commit, so there is always a version that
can be presented. The current version stays at commit `f93df9f`; the work happens on a branch.

| Stage | Days | Delivers |
|---|---|---|
| J1 Java core (**done** 2026-12-03) | 1 to 4 | [specification](JAVA_SPECIFICATION.md) section 2: new lexer and parser rules, Java type and value behaviour, definite assignment, `Scanner`, examples, messages, tests |
| J2 More basics (**done** 2026-12-05) | 5 and 6 | section 3, `input.nextLine();` / `input.close();` on their own, and `input.next().charAt(0)` |
| J3 Deeper explanation (**done** 2026-12-05) | 7 | each step shows how the expression was worked out: `i < 5` then `2 < 5` then `true` |
| J4 Methods and memory drawing (**done** 2026-12-05) | 8 to 10 | section 4: call stack, recursion, stack and heap picture |
| J5 Checked exercises (**done** 2026-12-05) | 11 | exercises run against fixed inputs and compare the output |
| J6 New design (**done** 2026-12-05) | 12 | clearer layout for beginners, light theme |
| J7 Final (**done** 2026-12-05, rehearsal left to the student) | 13 | full tests, documents and academic pack rewritten for Java, demo |

## If time runs short

Cut in this order: the new design (J6), then checked exercises (J5), then recursion drawing in
J4. J1, J3 and J7 are never cut.

## What stays and what changes

| Part | Change |
|---|---|
| History, Previous, limits, panels | mostly kept |
| Lexer, parser | rewritten rules for Java |
| Type checker, values, evaluator | changed to Java behaviour |
| Compiler, interpreter | extended; J4 adds call frames |
| Examples, guide, error catalogue, academic pack | rewritten |

## Risks

- J4 is the largest and least certain stage.
- The topic list is assumed. A real syllabus may move things between stages.
- The deadline leaves little time for the student to study the new code; study notes are written
  at the end of every stage.
