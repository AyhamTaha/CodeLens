# CodeLens Architecture

> The design as built. [PROGRESS.md](PROGRESS.md) records its history.

## 1. Platform decisions

| Decision | Choice | Why | Cost / alternative |
|---|---|---|---|
| Runtime | .NET 10 (LTS), SDK 10.0.402 installed | Long-term support, already present | none |
| Hosting | **Blazor WebAssembly standalone** | Student code is interpreted inside the user's own browser, never on a server; stepping has no network latency; deploys as static files; the engine is still pure C# | Larger first load. A Blazor Web App with Interactive Server would load faster but needs a server holding per-user execution history |
| Solution | 2 source projects + test projects | The compiler boundary stops UI code leaking into the engine | More projects (Application/Domain/Infrastructure) would be overengineering here |
| Editor | **CodeMirror 6** (MIT) | Small, accessible, works on touch screens, easy line decorations and custom highlighting | Bundled with esbuild from `tools/editor/`; the output is committed so .NET builds need no Node.js. Monaco (via BlazorMonaco, MIT) is much heavier and weaker on mobile |
| Styling | Hand-written CSS with design tokens, no Bootstrap | Distinct identity, small, themeable | We write our own components |

## 2. Dependency direction

```
CodeLens.Web  ──────►  CodeLens.Core  ◄──────  CodeLens.Core.Tests
(Blazor, JS interop)   (no UI, no JS, no I/O)
      ▲
CodeLens.Web.Tests  (xUnit + bUnit)

CodeLens.Browser.Tests  (Playwright): publishes the site and drives it in Microsoft Edge
```

`CodeLens.Core` must never reference ASP.NET or Blazor. A test enforces this.

### Publishing

The site is static files on GitHub Pages, built by `.github/workflows/pages.yml` on every push to
`main` after the engine and interface tests pass (browser and JDK tests are not run there). Two
changes are made to the published files: the base path becomes `/CodeLens/`, and `index.html` is
copied to `404.html` so that `/guide` opens directly. Opening `/guide` that way therefore shows the
page with HTTP status 404.

## 3. Pipeline

```
source text
  → Lexer            tokens + diagnostics
  → Parser           syntax tree (AST) + diagnostics
  → SemanticAnalyzer names, scopes, types
  → FlowAnalyzer     every variable assigned before use, every statement reachable
  → Compiler         flat instruction list
  → Interpreter      Step(state) → new state
  → DebugSession     history + cursor (Next / Previous / Reset)
  → Blazor UI        renders the state at the cursor
```

## 4. Modules in `CodeLens.Core`

| Folder | Responsibility | Key types |
|---|---|---|
| `Diagnostics` | Errors with positions | `SourceSpan`, `Diagnostic` |
| `Lexing` | Characters → tokens | `Lexer`, `Token`, `TokenKind` |
| `Syntax` | AST records | `Expression`, `Statement` |
| `Parsing` | Tokens → AST | `Parser` |
| `Semantics` | Scope and type checking; Java's initialization and reachability rules | `SemanticAnalyzer`, `FlowAnalyzer`, `TypeSymbol` |
| `Compilation` | AST → instructions | `Compiler`, `Instruction` |
| `Execution` | State machine | `Interpreter`, `ExecutionState`, `ExpressionEvaluator`, `ExecutionLimits` |
| `Debugging` | History and navigation | `DebugSession` |

## 5. Web project

| Folder | Responsibility |
|---|---|
| `Pages` | Routable screens |
| `Layout` | App frame |
| `Components` | Editor, toolbar, memory, heap, console, examples, exercise check, theme button |
| `Services` | `EditorInterop`, `ShortcutInterop`, `ThemeInterop`, `WorkStorage`, `WorkspaceController` (compile, step, run, pause), `WorkspaceViewBuilder`, `StepExplainer`, `ValueFormatter`, `RunSettings` |
| `Models` | View records such as `WorkspaceView`: what the panels draw |
| `Library` | Examples, exercises and guide text as data: `CodeExamples`, `Exercises`, `GuideContent`. They are teaching content for this interface, so they are not in the engine |
| `wwwroot` | CSS tokens of both themes, bundled editor JavaScript, `shortcuts.js`, `theme.js`, `storage.js` |

Services are registered with dependency injection in `Program.cs`. Pure classes such as the
lexer are constructed directly; an interface is added only where there is a real second
implementation or a test seam.

How one click travels:

```
toolbar → WorkspaceController → DebugSession → Interpreter
                 │ Changed
Home page ◄──────┘ View = WorkspaceViewBuilder.Build(state) → panels and editor markers
```

## 6. Security model

- The only thing that "executes" student code is our interpreter over our own instruction set.
  No Roslyn scripting, reflection, `eval`, processes, files or network.
- The accepted Java subset has no construct that can name a .NET type or member. Java text is
  read by our own parser; no Java compiler or virtual machine is involved. The developer test that
  compares with a JDK compiles only programs written in this repository.
- Resource limits ([JAVA_SPECIFICATION.md §7](JAVA_SPECIFICATION.md)) bound time and memory:
  steps, the size of each value, output, and the text stored over a whole run, because the
  history keeps every state ([review](academic/REVIEW.md)). The heap panel has its own bound: it
  draws about 600 elements at a time.
- Output and variable values are rendered as text through Razor (HTML-encoded). `MarkupString`
  must never be used with student data.
- CodeLens keeps three things in the browser's `localStorage`, and sends none anywhere: the
  chosen theme; the code in the editor with the name of its lesson, so a reload does not lose it;
  and the names of the solved exercises and challenges. On a shared computer the next person using
  that browser sees them, and anyone can edit them, so a solved mark proves nothing. Saved text is
  read back as text only, and unknown names are dropped; if storage is blocked or full the page
  says what was not saved.
- **Limitations:** execution is on the browser's single UI thread, so every operation must stay
  bounded. A user can still modify their own copy of a WebAssembly app; that affects only them.

### Content security policy

`wwwroot/index.html` states it in a meta tag, and `SecurityPolicyTests` checks it.

| Directive | Value | Why |
|---|---|---|
| `default-src`, `connect-src`, `img-src` | `'self'` | only CodeLens's own files |
| `script-src` | `'self' 'wasm-unsafe-eval'` | no inline or third-party script, no `eval` of text; WebAssembly may compile |
| `style-src` | `'self' 'unsafe-inline'` | CodeMirror creates style elements while running; a static site cannot issue nonces |
| `object-src` | `'none'` | no plug-ins |
| `base-uri`, `form-action` | `'self'` | injected markup could not redirect links or forms |

To allow this, the page no longer uses the .NET import map, which is an inline script that
changes with every build. The cost: `blazor.webassembly.js` and `dotnet.js` keep fixed names,
so a host should make the browser revalidate them (`Cache-Control: no-cache`).

A meta tag cannot set `frame-ancestors`; a host that supports headers should add
`frame-ancestors 'none'`.
