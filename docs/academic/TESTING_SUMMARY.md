# Testing summary

## Final run (Milestone 12, 2026-12-02)

`dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.

`dotnet test CodeLens.slnx` with `CODELENS_BROWSER_TESTS=1`:

| Suite | What it exercises | Passed | Failed | Skipped |
|---|---|---|---|---|
| `CodeLens.Core.Tests` | lexer, parser, semantics, compiler, interpreter, history, limits | 606 | 0 | 0 |
| `CodeLens.Web.Tests` | controller, view builder, explanations, components, CSP, contrast, examples | 159 | 0 | 0 |
| `CodeLens.Browser.Tests` | the published Release site in the installed Edge | 13 | 0 | 0 |
| **Total** | | **778** | **0** | **0** |

Without the environment variable the 13 browser tests are reported as skipped.

## Coverage

Measured with `--collect:"XPlat Code Coverage"` in the same run. Browser tests are not measured.

| Code | Measured by | Lines | Branches |
|---|---|---|---|
| `CodeLens.Core` | engine tests | 98.98% | 96.35% |
| `CodeLens.Web` | interface tests | 96.01% | 90.58% |

Coverage says a line ran, not that its result was checked well.

Size at this point: about 5,900 lines of application C# and Razor (about 3,900 of them the
engine) and about 5,000 lines of test C#.

## Kinds of test

| Kind | Example |
|---|---|
| Unit | one rule of the lexer, parser or interpreter |
| Whole program | source text in, final state and key steps checked |
| State restoration | step forward, step back, compare |
| Limits | endless loop, huge array, long text, deep nesting |
| Robustness | 3,000 random programs from fixed seeds; none may throw |
| Golden documents | the error catalogue and execution traces must match real runs |
| Architecture | `Core` has no ASP.NET reference |
| Interface (bUnit) | buttons, panels, input, keyboard, accessibility attributes |
| Browser (Playwright) | editor, keys, narrow screen, content security policy, the demo script |

## Method

Engine behaviour was written test first. In the final review the tests for the three fixed
problems were run before the fixes and failed: 3 engine tests, 1 interface test and 1 browser
test.

## Repeat it

```powershell
dotnet test CodeLens.slnx
```

```powershell
$env:CODELENS_BROWSER_TESTS = "1"; dotnet test CodeLens.slnx
```

## Not tested

- Browser engines other than Edge's (no Firefox or Safari).
- Real phones, tablets or touch input; narrow screens were emulated.
- Screen readers.
- A real hosting service.
- Performance in WebAssembly under load; the timing and memory figures in
  [REVIEW.md](REVIEW.md) were measured on desktop .NET.
- Whether students learn better with it.
