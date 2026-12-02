# Milestone 10: edge cases and error messages

## Purpose

A student learns from an error only if it says what is wrong, where, and what to try.

## Design

- A mistake is a `Diagnostic` value (code, message, span, suggestion). Each stage reports its own:
  CL1xxx lexer, CL2xxx parser, CL3xxx semantic analyzer, CL4xxx interpreter.
- Advice is chosen where the mistake is detected, because only that code knows the context.
- The parser recognises common words from other languages (`UnsupportedWords`, `MistypedTypes`)
  so that it can answer them specifically. It still rejects them; the language did not grow.
- After an error the parser skips to a safe point (`Synchronize`) so one mistake gives one message.
- `ErrorCatalogue` (tests) is one list used twice: as test cases and to write the document.

## Data structures

| Structure | Use | Cost |
|---|---|---|
| Dictionary of unsupported word to advice | specific messages | O(1) average lookup |
| Stack of scope dictionaries | names visible now | O(depth) lookup |
| Set of names from closed blocks | "declared inside a block" advice | O(1) average lookup |
| `DiagnosticBag`, at most 20 | a broken file cannot flood the screen | O(1) per report |

## Algorithm: "Did you mean ...?"

`NameSuggester` computes the Levenshtein edit distance to each visible name by dynamic
programming, keeping one row: O(a x b) time and O(b) memory per pair, for names of at most 64
characters. One change is allowed for names up to four characters, two for longer ones. It runs
only after an unknown name, never during normal execution.

## Trade-offs

- A golden file makes every wording change visible in review, but must be regenerated.
- A random test finds crashes that nobody thought of. The fixed seed makes a failure repeatable,
  but it only combines the lines in its list; it is not a proof.
- The suggestion is optional in `Diagnostic`. Making it required would force every call site to
  supply one; the tests check it by example instead.

## Limits

- Name and type checking waits until the grammar is right, to avoid messages caused by other
  messages.
- Advice is a guess at what the student meant and can miss.
- Only the first 20 problems are listed.

## Questions a professor may ask

- **Why not throw exceptions?** A student's mistake is expected input, and several can be
  reported at once. (The evaluator throws internally and converts at its boundary.)
- **How do you avoid error cascades?** Error recovery to the next statement, and a missing (null)
  type in the analyzer that later checks accept without reporting. An unknown name is reported once.
- **How do you know the document is true?** It is produced by running the engine, and a test
  compares it on every run.
