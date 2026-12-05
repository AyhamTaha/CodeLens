# UI / UX Guidelines

> Built (Milestones 6–11): editing, Run, Pause, Next, Previous, Reset, speed, keyboard shortcuts,
> current and error lines, memory, arrays, input, output, problems, step explanations, the
> examples and exercises list, the lesson card, exercise checks, dark and light themes and the
> guide page. The toolbar stays at the top while scrolling. Below 900px the panels stack in one
> column; this replaces the tabbed panels first planned, so that memory and heap can be seen
> together.

## 1. Visual direction: "the lens"

A calm developer tool where **one thing is lit at a time**: the line about to run and the
values that just changed. Everything else stays quiet.

## 2. Screens

1. **Workspace** (home, `/`): the product. No marketing landing page in the MVP.
2. **Library drawer**: examples and exercises by topic.
3. **Language guide** (`/guide`): supported syntax and concepts.
4. States: empty, compiling, error, waiting for input, finished, app loading.

## 3. Workspace layout (900px and wider)

```
┌──────────────────────────────────────────────────────────────┐
│ CodeLens              Workspace  Language guide  Light theme │
│ Examples and exercises          (lesson card, can be folded) │
│ Run  Pause  Previous  Next step  Reset  Speed        Step 4  │  stays at the top
├───────────────────────────────┬──────────────────────────────┤
│ What just happened            │ Input (only once asked for)  │
│ Code                          │ Memory                       │
│ Problems                      │ Heap                         │
│ How it was worked out         │ Output                       │
└───────────────────────────────┴──────────────────────────────┘
```

The left column says what happened and shows the code that did it; the right column shows what
the program holds now. Below 900px the right column moves under the left one, in the same order.

The heap draws about 600 elements at a time and says how many arrays are not drawn.

The code is saved in the browser at each change, and a line under the editor says so, or says
that it could not be saved. Reloading brings back the code and its lesson.

## 4. Component hierarchy

```
App → MainLayout → WorkspacePage
  AppHeader (page links, ThemeToggle)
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
| Background | `#0f1720` | `#eef2f6` |
| Surface | `#17222e` | `#ffffff` |
| Border | `#2a3949` | `#cfd9e3` |
| Text | `#e6edf3` | `#17222e` |
| Muted text | `#9fb0c0` | `#475a6d` |
| Accent (actions) | `#4cc2c4` | `#0a6669` |
| Lens (current line, changed value) | `#f2b84b` | `#7d4e00` |
| Error | `#ff7b72` | `#a8221b` |

- The theme follows the device until the student presses the theme button; the choice is then
  remembered. `theme.js` sets `data-theme` before the first paint.

- Font ligatures are off, so `<=` is shown as typed.
- Type: system UI stack for text; `Cascadia Code, Consolas, monospace` for code and values.
  No web font downloads.
- Spacing scale: 4, 8, 12, 16, 24, 32. Radius: 6px controls, 10px panels.
- Shadows only on overlays. Icons: inline SVG, drawn for this project.
- Buttons: one primary (Next Step); disabled buttons stay visible with reduced emphasis and
  the `disabled` attribute.

## 6. Accessibility

- WCAG 2.1 AA contrast: `ContrastTests` measures, for both themes, every text colour on every
  background and highlight (4.5:1) and the input borders (3:1) from `app.css`.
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
