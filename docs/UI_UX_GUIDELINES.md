# UI / UX Guidelines

> Built (Milestones 6–11): editing, Run, Pause, Next, Previous, Reset, speed, keyboard shortcuts,
> current and error lines, memory, arrays, input, output, problems, step explanations, the
> examples and exercises list, the lesson card and the guide page. Not built: theme toggle (a
> second theme is optional). Below 700px, panels stack under a toolbar that stays at the top;
> this replaces the tabbed panels first planned, so that memory and arrays can be seen together.

## 1. Visual direction: "the lens"

A calm developer tool where **one thing is lit at a time**: the line about to run and the
values that just changed. Everything else stays quiet.

## 2. Screens

1. **Workspace** (home, `/`): the product. No marketing landing page in the MVP.
2. **Library drawer**: examples and exercises by topic.
3. **Language guide** (`/guide`): supported syntax and concepts.
4. States: empty, compiling, error, waiting for input, finished, app loading.

## 3. Workspace layout (desktop ≥ 1100px)

```
┌──────────────────────────────────────────────────────────────┐
│ CodeLens        Example ▾          Guide   Theme             │
├──────────────────────────────────────────────────────────────┤
│ ▶ Run  ❚❚ Pause  ◀ Previous  Next ▶  ↺ Reset   Step 4 · speed│
├───────────────────────────────┬──────────────────────────────┤
│ Code editor                   │ Memory                       │
│  1  int total = 0;            │ name   type   value          │
│ ▶2  for (...)                 ├──────────────────────────────┤
│                               │ Arrays   [0][1][2][3]        │
├───────────────────────────────┴──────────────────────────────┤
│ What just happened: "1 <= 2 is true, entering the loop."     │
├──────────────────────────────────────────────────────────────┤
│ Output                         │ Input                       │
└──────────────────────────────────────────────────────────────┘
```

Below 1100px the right column moves under the editor. Below 700px panels become tabs and the
toolbar stays fixed.

## 4. Component hierarchy

```
App → MainLayout → WorkspacePage
  AppHeader (ExamplePicker, ThemeToggle)
  ExecutionToolbar
  CodeEditor          (CodeMirror interop, current line, error markers)
  DiagnosticsList
  MemoryPanel → ScopeTable   (the call stack while a method runs)
  HeapPanel                  (arrays and their cells, String objects)
  StepExplanation
  CalculationPanel    (how the last step's expressions were worked out)
  OutputConsole
  InputPanel
  LibraryDrawer
  LessonCard → CheckResults  (the answer to an exercise, run against its cases)
```

Components receive state through parameters and raise events. Only `WorkspaceController`
talks to `DebugSession`.

## 5. Design tokens

| Token | Dark | Light |
|---|---|---|
| Background | `#0f1720` | `#f5f7f9` |
| Surface | `#17222e` | `#ffffff` |
| Border | `#2a3949` | `#d5dde5` |
| Text | `#e6edf3` | `#17222e` |
| Muted text | `#9fb0c0` | `#52667a` |
| Accent (actions) | `#4cc2c4` | `#0b7a7d` |
| Lens (current line, changed value) | `#f2b84b` | `#9a6200` |
| Error | `#ff7b72` | `#b3261e` |
| Success | `#7ec98f` | `#1e7a3c` |

- Font ligatures are off, so `<=` is shown as typed.
- Type: system UI stack for text; `Cascadia Code, Consolas, monospace` for code and values.
  No web font downloads.
- Spacing scale: 4, 8, 12, 16, 24, 32. Radius: 6px controls, 10px panels.
- Shadows only on overlays. Icons: inline SVG, drawn for this project.
- Buttons: one primary (Next Step); disabled buttons stay visible with reduced emphasis and
  the `disabled` attribute.

## 6. Accessibility

- WCAG 2.1 AA contrast: `ContrastTests` measures every text colour on every background and
  highlight (4.5:1) and the input borders (3:1) from `app.css`.
- Never colour alone: current line has a ▶ marker; changed values get a label and border.
- Full keyboard operation: `F10` next, `F9` previous, `Ctrl+Enter` run or pause; `Esc` then
  `Tab` leaves the editor; `Esc` closes the examples list.
- Step explanation and output use `aria-live="polite"`, switched off while Run is active.
- Visible focus ring; respect `prefers-reduced-motion`.

## 7. Memory and heap visualization model

- `MemoryPanel` is a view of `ExecutionState.Scopes`, grouped by scope, innermost last.
- Each row: name, type, value (`unassigned` if none), and `was 3` when the last step changed it.
- While a method runs, each frame is a box headed by its method; the running one is on top and
  outlined, the others say which line is waiting.
- A variable of an array type shows `array #1`. The array is drawn once, in the heap, with the
  names that refer to it. `String` objects are listed there with their users.
- Arrays: one cell per element with the index above. The written index is "lens" highlighted;
  indexes read by the last step get a dashed outline. Long arrays scroll horizontally.
- All highlights come from `ExecutionState.Change` and `Reads`, so stepping backwards shows them
  correctly.

## 8. Writing style

Plain sentences. Errors say what happened, where, and what to try:
"Line 4: `totl` is not declared. Did you mean `total`?"
