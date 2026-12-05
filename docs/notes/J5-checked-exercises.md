# J5: checked exercises

## Purpose

A student who finishes an exercise wants to know whether it is right, and if not, for which value
it goes wrong.

## Design

| Part | Responsibility |
|---|---|
| `SolutionChecker` (engine) | compile once, run once per case, compare the output |
| `CheckReport`, `CaseResult`, `TestCase` | what was tried and what happened, as plain data |
| `Exercises` | each task with its sample case and two or three more |
| `WorkspaceController.CheckSolution` | checks the editor's code; forgets the result when it changes |
| `CheckResults` | words and shows the report |

The checker is in `CodeLens.Core`, so it is tested without a browser and uses exactly the
interpreter the student steps through. Nothing is compiled to real code and nothing leaves the
browser.

## How a run is compared

The output is split into lines. Spaces at the end of each line and empty lines at the end are
dropped, then the lists must be equal. So `print` instead of `println` on the last line passes,
while a different word, capital letter, leading space or extra line does not.

## Data structures and cost

- Cases and results are immutable arrays of records.
- Unlike stepping, no history is kept: each new state replaces the last, so memory does not grow
  with the number of steps apart from the output.
- Time is O(cases × steps). Each run has the usual limits, so an endless loop ends after 5,000
  steps and is reported, and the page cannot hang for long.

## Trade-offs

- Comparing output is simple and works for any way of writing the answer. It cannot tell whether a
  method was really used.
- Calling the student's method directly with arguments would test methods better, but needs a new
  way into the interpreter and would not cover whole programs.
- Several cases with different answers stop the easiest cheat, printing the expected text. All
  cases are shown after a failure, so a determined student can still special-case them. This is a
  learning aid, not an examination.

## Questions a professor may ask

- *How do you run the student's code safely?* The same interpreter as for stepping: only the
  listed constructs, with step, memory and output limits. No Java, no reflection, no processes.
- *What if the program loops forever?* Each case stops at the step limit and says so.
- *Why not compare character by character?* A beginner would fail for an invisible space.
