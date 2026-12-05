# J6: a clearer design

## Purpose

After J3 to J5 the page had more to show than a beginner could find: the explanation of a step and
the output were often below the screen.

## Decisions

| Problem | Change |
|---|---|
| The explanation was under the code | it is above it, and keeps a fixed minimum height |
| Output and input were under both columns | they are in the right column |
| An unused Input panel took space | it appears when the program first reads |
| Controls scrolled away | the toolbar stays at the top |
| A long task pushed the code down | the lesson card folds |
| Only a dark theme | a light theme, chosen from the device or a button |

The idea of the first design stays: one thing is lit at a time, the amber "lens" on the next line
and on what just changed.

## How the theme works

- All colours are CSS variables. The light theme only gives the same names other values, so no
  component knows which theme is on.
- `theme.js` runs in the page head and sets `data-theme` on the root before anything is drawn, so
  the page does not flash. It is a file, not inline script, so the content security policy is
  unchanged.
- `ThemeInterop` is the only C# that calls it. The one thing stored is the word `light` or `dark`.
- `ContrastTests` reads both sets of colours from `app.css` and measures them.

## Cost

Switching theme changes one attribute; the browser repaints. Nothing in the engine changed.

## Trade-offs

- Input appears in the right column rather than beside the reading line. The box takes the keyboard
  focus when the program asks, and on a narrow screen the browser scrolls to it.
- A fixed minimum height for the explanation wastes a little space on short sentences; moving code
  would be worse.
- A long explanation of more than three lines still moves the code down.

## Questions a professor may ask

- *Why JavaScript here?* Reading the device's preference and remembering a choice are browser
  features. The rest is C#.
- *How do you know the colours are readable?* A test computes WCAG contrast ratios for both themes.
