# Final code review and security review (Milestone 12)

> **Not yet rewritten for Java.** This describes the version before the move to Java (commit
> `f93df9f`). It is rewritten in stage J7 of the [plan](../JAVA_PLAN.md).

## Scope and method

The engine and interface source was read through, and the engine was probed with hostile
programs through temporary tests. It is a review by the project's own AI assistant, not an
independent audit or a penetration test.

## Findings

| # | Finding | Effect | State |
|---|---|---|---|
| F1 | After **Previous** back to the start, **Reset** was disabled | recorded input could not be asked again | fixed, with a test |
| F2 | Very long tokens were copied whole into messages (about 9,000 characters) | unreadable problem list | fixed: quoted text is cut at 40 characters |
| F3 | Long names or text widened the page on a narrow screen (636 px on 375 px) | sideways scrolling | fixed, with a browser test |
| F4 | The history had a limit on steps but not on size | see below | fixed after the review, with approval |

### F4: history memory

A loop that declares a `string[100]` array and fills it with different texts of about 700
characters reached the 5,000-step limit using about **368 MB** (3.6 s on desktop .NET).
Browsers give WebAssembly less room than a desktop process, so such a program could have crashed
its own tab.

**Fix:** a run may store at most 1,000,000 characters of text (specification section 9, error
`CL4010`). Measured again on desktop .NET with the whole history kept:

| Program | Stops with | Memory |
|---|---|---|
| a loop declaring arrays of 100 long, different texts | `CL4010` at step 53 | 2 MB |
| long texts written element by element | `CL4006` at 5,000 steps | 4 MB |
| arrays of 100 short, different texts | `CL4006` at 5,000 steps | 20 MB |
| arrays of 100 computed numbers | `CL4006` at 5,000 steps | 20 MB |
| `new int[100]` or `new string[100]` in a loop | `CL4006` at 5,000 steps | 14 MB |

These are the heaviest shapes tried, not a proof of a maximum. A browser test checks that the
published site stops such a program; its memory use in the browser was not measured.

The count is deliberately simple: a copied string counts again although it shares memory, so a
program can be stopped while using less than the limit suggests.

## Security probes

| Probe | Result |
|---|---|
| deeply nested brackets, 9,000 `!`, 900 blocks, 600 `else if`, long index chain | one message, CL2010 |
| 9,999 `{` | one message, CL2006 |
| `for (;;) {}`, also with `continue` | CL4006 at 5,000 steps, about 120 to 155 ms |
| `new int[2147483647]` | CL4008 at the first step |
| many arrays | finished within limits, 31 MB |
| many unknown names (suggestions) | 870 ms |
| markup in a printed string | shown as text |

## Security checklist

| Question | Answer |
|---|---|
| Can student code run as C# or JavaScript? | No: no reflection, scripting, `eval` or processes in the source |
| Can it reach files or the network? | The language has no such construct; the engine has no `HttpClient` |
| Can it inject markup? | No `MarkupString` or `innerHTML` in the source; Razor encodes text |
| Script policy | meta CSP without inline script; see [ARCHITECTURE.md](../ARCHITECTURE.md) |
| Secrets in the repository | none found among tracked files |
| Vulnerable packages | `dotnet list package --vulnerable --include-transitive` and `npm audit`: none reported at review time |
| Server side | there is none |

## Code review notes

- Recursion over student input is bounded by the nesting limit; `int` arithmetic is checked.
- The engine has no dependency on the interface, and a test keeps it so.
- Minor, left as is: input for a `double` also accepts `1.` and `.5`, slightly wider than the
  design text.
- The exact input formats are not written in the language specification.

## Residual risks and limits

- Memory is bounded indirectly, by counting steps and text, not measured while running.
- Execution shares the browser's one thread with the interface, so each operation must stay
  bounded.
- A meta tag cannot set `frame-ancestors`; a host should send that header.
- A static host needs a fallback to `index.html` and should make the browser revalidate
  `blazor.webassembly.js` and `dotnet.js`.
