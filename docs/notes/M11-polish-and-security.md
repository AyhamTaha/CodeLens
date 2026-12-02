# Milestone 11: polish, accessibility and a content security policy

## Content security policy

A list the browser enforces of where the page may load things from. Even if a bug put markup
into the page, an inline or foreign script would not run. It is a second line of defence: the
first is that Razor encodes all student text and the interpreter can only run our instructions.

Trade-off: `'unsafe-inline'` stays for styles because the editor library needs it, and removing
the import map gives up fingerprinted names for two script files.

## Keyboard shortcuts

`shortcuts.js` listens on the document in the capture phase, so it sees a key before the editor.
It only translates a key into a word; `KeyboardShortcuts.OnShortcut` raises a C# event and the
controller decides whether the action is allowed. The listener is removed when the page is left.

## Speed

The run loop asks for its delay before every step, so changing speed affects a run in progress.
The controller does not know about speed: it receives a "wait" function.

## Contrast

Relative luminance L = 0.2126 R + 0.7152 G + 0.0722 B on linearised channels; the ratio is
(L1 + 0.05) / (L2 + 0.05). Translucent highlights are first blended onto the background:
result = top x alpha + bottom x (1 - alpha). The test is O(colours x backgrounds).

## Scrolling

CodeMirror's `scrollIntoView` also scrolls the page. `revealLine` moves only the editor's own
box, so a student on a phone can keep watching memory while stepping.

## Browser tests

The fixture publishes the site, serves it with a small ASP.NET Core server on a free local port
and drives the installed Edge through Playwright. They check what bUnit cannot: the real editor,
the two scripts, scrolling, focus and the security policy. They are slower and depend on the
machine, so they run only when asked for.

## Limits

- Contrast covers text and input borders, not every decorative line.
- Screen readers were not tried; the tests check attributes, not what is spoken.
- Browser tests cover one browser (Edge, so the Chromium engine) without a visible window.

## Questions a professor may ask

- **Why allow `'wasm-unsafe-eval'`?** The browser needs it to compile WebAssembly. It does not
  permit `eval` of JavaScript text.
- **Does the policy make student code safe?** No; student code is safe because it is never given
  to the browser or to .NET to execute. The policy limits the damage of a mistake elsewhere.
- **Why is some JavaScript needed for keys?** To stop the browser's own action for a key, the
  decision must be made in the event handler itself.
