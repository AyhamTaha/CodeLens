# Final code review and security review (Milestone 12)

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
| F4 | The history has a limit on steps but not on size | see below | **open** |

### F4: history memory

A loop that declares a `string[100]` array and fills it with different texts of about 700
characters reaches the 5,000-step limit using about **368 MB** (3.6 s on desktop .NET).
Browsers give WebAssembly less room than a desktop process, so such a program could crash its
own tab. It takes a deliberately contrived program, loses only the unsaved code in that tab and
cannot affect anyone else. WebAssembly behaviour was not measured.

A fix is a further limit, for example on the total text kept in the history, with its own
runtime error. It changes section 9 of the language specification, so it needs approval.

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

- F4.
- Execution shares the browser's one thread with the interface, so each operation must stay
  bounded.
- A meta tag cannot set `frame-ancestors`; a host should send that header.
- A static host needs a fallback to `index.html` and should make the browser revalidate
  `blazor.webassembly.js` and `dotnet.js`.
