# Study notes, Milestone 6: connecting the interface

## Purpose

Show the engine's states in the browser and let the student control them.

## Who does what

| Part | Job | Knows about HTML? |
|---|---|---|
| `DebugSession` (Core) | States and cursor | No |
| `WorkspaceController` | Source text, compiling, stepping, the run loop | No |
| `WorkspaceViewBuilder` | `ExecutionState` → `WorkspaceView` (what to draw) | No |
| `StepExplainer`, `ValueFormatter` | Words and value text | No |
| `Home.razor` | Wires buttons to the controller, passes the view to panels | Yes |
| Panel components | Draw their parameters, raise events | Yes |

Data flows one way: click → controller → new view → components. Components never change program
state themselves.

## The controller's modes

| Situation | Status | Next | Previous | Run | Pause | Reset |
|---|---|---|---|---|---|---|
| Nothing prepared | Not started | yes | | yes | | |
| Compile errors | Fix errors to run | | | | | |
| Start of a run | Ready | yes | | yes | | |
| Middle | Paused | yes | yes | yes | | yes |
| Run active | Running | | | | yes | after step 1 |
| End | Finished | | yes | | | yes |
| Failed | Runtime error | | yes | | | yes |

After Previous from the end or from an error, Next and Run are available again and replay the
recorded states. Editing the source always discards the run, because line numbers and variables
would no longer match the text.

## The run loop

```
RunAsync(wait):
    prepare if needed
    while not cancelled and the session can step:
        await wait(token)        // the browser stays responsive here
        if not cancelled: StepForward, raise Changed
```

Blazor WebAssembly has one UI thread, so "running" cannot be a tight loop: `await` hands control
back to the browser between steps, which is why Pause can be clicked.

Each run has its own `CancellationTokenSource`. Pause, Reset and editing cancel it. Without that,
Run → Pause → Run could leave two loops stepping the same session.

The waiting function is a parameter. The page passes `Task.Delay`; tests pass a function that
returns immediately or never, so they do not depend on timing.

## Explanations cannot invent behaviour

`StepExplainer` reads `ExecutedSpan`, `Change`, `Written`, `Error` and `NextLine` from the state.
It does not look at the source code or guess what an instruction should have done.

## Cost per screen update

Building the view is O(v + out): all visible variables plus the output text (at most 10,000
characters). Blazor then compares the new render tree with the old one and updates only what
changed. The editor receives only changed text, read-only flag or marked lines.

## Testing

`CodeLens.Web.Tests` has two kinds of test:
- plain xUnit tests of the controller, view builder and explainer;
- bUnit tests that render the whole page and click its buttons. The JavaScript editor is replaced
  by a fake, so editor behaviour is checked by hand in a browser.

## Trade-offs and limitations

- The controller is a concrete class with no interface: there is only one implementation.
- Run speed is fixed (600 ms); a speed control is later polish.
- Reset keeps the prepared program. To leave a run entirely, edit the code.
- The editor's JavaScript has no automated test until browser tests (Milestone 11).

## Questions a professor might ask

**Where is the program's state?** In immutable `ExecutionState` objects inside `DebugSession`.
The page holds only a view built from the current one.

**Could student output inject HTML?** Razor encodes all text, and `MarkupString` is not used. A
test prints `<b>x</b>` and checks that no `b` element appears.

**Why not run the interpreter on a background thread?** Standalone Blazor WebAssembly runs on one
thread by default. Every step is bounded, so stepping with pauses is enough.
