# Testing Strategy

## 1. Levels

| Level | Tool | Scope | Starts |
|---|---|---|---|
| Unit | xUnit 2.9 | Lexer, parser, semantics, evaluator, interpreter, session | M1 |
| Integration | xUnit | Source text → full trace → final state | M5 |
| Component | bUnit 2.15 | Workspace page, controller, view building, explanations | M6 |
| Browser E2E | Microsoft.Playwright 1.65 for .NET with the installed Microsoft Edge | Published site: policy, run, step, input, keys, scrolling, guide | M11 |
| Manual | Built-in browser pane | Visual and keyboard checks | M2 |

## 2. Required coverage

- Tokens, positions, comments, strings, bad characters.
- Every grammar rule; rejected Java features with their messages; error recovery.
- Operator precedence, int division, concatenation, short-circuit, wrapping, division by zero,
  printing of doubles.
- Declarations, scopes, definite assignment, reachability, type mismatches.
- `if` / `else if`, `while`, `for`, `break`, `continue`, nesting.
- Array creation, read, write, bounds errors, length limits.
- Input: waiting, each Scanner method, what stays on the line, mismatches.
- History: Previous restores variables, arrays, output, input, errors; Next after Previous gives
  equal states; Reset.
- Limits: step limit on `while (true) { }`, output limit, nesting limit.
- Examples: every built-in example compiles and has an expected output test.
- Messages: every diagnostic code has an example in `ErrorCatalogue` with its expected advice.
- Robustness: seeded random programs never throw or run on.
- Site: the content security policy and the colour contrast are read from the real files.
- Scripts (`editor.js`, `shortcuts.js`) are exercised by the browser tests.
- The demo script is performed by a browser test; the execution traces must match real runs.

- Java: `JdkComparisonTests` compares CodeLens with an installed JDK.

## 3. Rules

- Write the failing test first for engine behaviour.
- Name tests `Method_Condition_Expectation`.
- No test may depend on culture, clock or order.
- After each feature: `dotnet build`, `dotnet test`, review the diff, update PROGRESS.md.
- Report only results that were actually run.

## 4. Commands

The browser tests publish the site, serve it on this computer and drive Edge. They take about a
minute and a half, so `dotnet test CodeLens.slnx` lists them as skipped. To run them:

```powershell
$env:CODELENS_BROWSER_TESTS = '1'; dotnet test tests/CodeLens.Browser.Tests; Remove-Item Env:CODELENS_BROWSER_TESTS
```

```powershell
dotnet build CodeLens.slnx
```

```powershell
dotnet test CodeLens.slnx
```

The comparison with Java needs a JDK (21 was used) and takes about four and a half minutes. It
compiles and runs only programs written in this repository:

```powershell
$env:CODELENS_JDK_TESTS = '1'; dotnet test tests/CodeLens.Web.Tests; Remove-Item Env:CODELENS_JDK_TESTS
```

After changing a message, rewrite `docs/ERROR_CATALOGUE.md`, then review its diff:

```powershell
$env:CODELENS_WRITE_CATALOGUE = '1'; dotnet test tests/CodeLens.Core.Tests; Remove-Item Env:CODELENS_WRITE_CATALOGUE
```

After changing what a step does or says, rewrite `docs/academic/EXECUTION_TRACES.md`:

```powershell
$env:CODELENS_WRITE_TRACES = '1'; dotnet test tests/CodeLens.Web.Tests; Remove-Item Env:CODELENS_WRITE_TRACES
```
