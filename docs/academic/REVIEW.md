# Final code review and security review (stage J7, 2026-12-05)

## Scope and method

The security-relevant parts of the engine and interface were searched and read again after the
move to Java, and the engine was probed with hostile programs through temporary tests. It is a
review by the project's own AI assistant, not a line-by-line audit, an independent review or a
penetration test.

## Findings of this review

| # | Finding | Effect | State |
|---|---|---|---|
| R1 | The heap panel drew every array in use. Within the limits, a recursion declaring 45 arrays of 100 in each of 100 calls keeps 4,500 arrays (450,000 elements) alive | the page would have had to draw them all; not tried in a browser | fixed: about 600 elements are drawn, the arrays the last step used first, and the panel says how many are left out |
| R2 | After a call, finding which values were already known searched a list for each value | a line with 1,024 calls took 4.6 s to run on desktop .NET | fixed: a dictionary the step already had is used; the same program took 0.3 to 0.5 s |

The unit and component tests for R1 were written first and did not compile before the fix; its
browser test was added afterwards. R2 changes no behaviour and is covered by the existing method
tests; its effect was measured, not tested.

## After the additions

Two-dimensional arrays, for-each and challenges came after this review. Temporary tests ran
programs that create grids endlessly, in every call of a deep recursion, or deeply nested; each
ended or was stopped by a limit. The slowest took 1.4 s in all on desktop .NET (Debug), and
building one view of the memory took up to 264 ms.

| # | Finding | Effect | State |
|---|---|---|---|
| R3 | Each row of a grid listed every variable that reached it, once for every waiting call, and a sentence named them all | with 150 names and 91 calls, 13,651 names a row and a 152,991-character explanation | fixed: each name once for a row, eight named in a sentence and the rest counted; tests written first |
| R4 | The editor scrolls to a marked line when the page is next measured; a shorter program could have replaced the text by then | an error in the browser console, seen while trying the application | fixed: the line is checked again at that moment; browser test written first |

## Probes after the J7 fixes

Desktop .NET, Release build, whole history kept. "Check" is four test cases, as an exercise would
run them. Times vary between runs.

| Program | Ends with | Run | Memory | Check x4 |
|---|---|---|---|---|
| a chain of thousands of `1+1+...` | `CL2010` before running | - | - | - |
| recursion to depth 100, an `int[100]` in each call, repeated | `CL4006` | 72 ms | 10 MB | 156 ms |
| the same with `String[100]` | `CL4006` | 124 ms | 10 MB | 305 ms |
| 45 arrays of 100 in each of 100 calls | completes | 166 ms | 30 MB | 553 ms |
| 600 variables and an endless loop | `CL4006` | 21 ms | 4 MB | 48 ms |
| 300 methods calling each other in a circle | `CL4015` | under 5 ms | under 1 MB | 4 ms |
| `switch` with 400 cases in an endless loop | `CL4006` | 74 ms | 3 MB | 287 ms |
| long text passed to a method in a loop | `CL4010` | 20 ms | 2 MB | 45 ms |
| one line with 1,024 calls | completes | 456 ms | 1 MB | 1.3 s |
| one line with 512 element reads and a call, repeated | `CL4006` | 1.5 s | 55 MB | 4.0 s |
| recursion with 512 calls on each line | `CL4006` | 867 ms | 5 MB | 1.8 s |

These are the heaviest shapes tried, not a proof of a maximum. WebAssembly is slower than desktop
.NET, and neither time nor memory was measured in the browser for these programs.

## Security checklist

| Question | Answer |
|---|---|
| Can student code run as Java, C# or JavaScript? | No: Java text is read only by our parser. A search of the source found no scripting, `eval`, process start or reflection over student input |
| Can it reach files or the network? | The subset has no such construct; the source has no `HttpClient` or file access |
| Can it inject markup? | No `MarkupString` or `innerHTML` in the source; Razor encodes text |
| Script policy | meta CSP without inline script, checked by a test; see [ARCHITECTURE.md](../ARCHITECTURE.md) |
| What is stored in the browser? | the chosen theme and, since additions after this review, the code in the editor with the name of its lesson, and the names of solved tasks |
| Secrets in the repository | a pattern search of the tracked files found none |
| Vulnerable packages | `dotnet list package --vulnerable --include-transitive` and `npm audit`: none reported on 2026-12-05; the .NET check was repeated after the additions |
| The JDK comparison test | compiles and runs only programs written in this repository, and only when switched on |
| Server side | there is none |

## Residual risks and limits

- Memory is bounded indirectly, by counting steps, calls and text, not measured while running.
- Execution shares the browser's one thread with the interface. A program written to put several
  hundred operations on one line can make stepping slow and can freeze the page for seconds,
  or longer in a browser, during an exercise check. There is no way to cancel a check.
- The memory panel draws every variable of every waiting call; a program made to declare
  thousands would make it slow. The list of notes under a calculation is not cut either.
- A meta tag cannot set `frame-ancestors`; a host should send that header.
- A static host needs a fallback to `index.html` and should make the browser revalidate
  `blazor.webassembly.js` and `dotnet.js`.

## Earlier review (Milestone 12, before the move to Java)

Four findings, all fixed then and still covered by tests: **Reset** was disabled after stepping
back to the start; very long tokens were copied whole into messages; long names widened the page
on a narrow screen; and the history had a limit on steps but not on size. For the last, a loop
creating long texts reached about 368 MB on desktop .NET, and a run may now store at most
1,000,000 characters of text (error `CL4010`).
