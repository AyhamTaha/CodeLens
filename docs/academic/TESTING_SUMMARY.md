# Testing summary

## Final run (after the additions, 2026-12-05)

`dotnet build CodeLens.slnx --no-incremental`: 0 warnings, 0 errors.

`dotnet test CodeLens.slnx` with `CODELENS_BROWSER_TESTS=1`:

| Suite | What it exercises | Passed | Failed | Skipped |
|---|---|---|---|---|
| `CodeLens.Core.Tests` | lexer, parser, semantics, flow, compiler, interpreter, history, checking, limits | 1197 | 0 | 0 |
| `CodeLens.Web.Tests` | controller, view builders, explanations, components, CSP, contrast, examples | 499 | 0 | 2 |
| `CodeLens.Browser.Tests` | the published Release site in the installed Edge | 20 | 0 | 0 |
| **Total** | | **1716** | **0** | **2** |

The 2 skipped are the comparison with a JDK, run separately. Without the environment variable the
browser tests are reported as skipped too.

Comparison with Java (`CODELENS_JDK_TESTS=1`, JDK 21): 2 passed, 0 failed, about eleven minutes.
It runs every example, every guide sample, every exercise and challenge starter that ends and
every solution with all its cases, and programs written for particular Java behaviours, and compares the output.
A second test checks that Java refuses programs that CodeLens refuses for a Java rule.

## Coverage

Measured with `--collect:"XPlat Code Coverage"` at stage J7, before the additions, and not
measured again. Browser tests are not measured.

| Code | Measured by | Lines | Branches |
|---|---|---|---|
| `CodeLens.Core` | engine tests | 97.55% | 93.90% |
| `CodeLens.Web` | interface tests | 96.22% | 90.68% |

Coverage says a line ran, not that its result was checked well.

Size at stage J7, counting every line: about 7,300 lines of engine C#, 3,600 of interface C#
and Razor, and 8,500 of test C#.

## Kinds of test

| Kind | Example |
|---|---|
| Unit | one rule of the lexer, parser or interpreter |
| Whole program | Java source in, final state and key steps checked |
| Java behaviour | wrapping, printing of doubles, `Scanner`, `==` on `String`s |
| State restoration | step forward, step back, compare |
| Limits | endless loop, endless recursion, huge array, long text, deep nesting |
| Robustness | thousands of random programs from fixed seeds; none may throw |
| Golden documents | the error catalogue and execution traces must match real runs |
| Against a JDK | the same programs run by Java and by CodeLens |
| Architecture | `Core` has no ASP.NET reference |
| Interface (bUnit) | buttons, panels, input, keyboard, themes, accessibility attributes |
| Browser (Playwright) | editor, keys, narrow screen, theme, content security policy, the demo script |

## Method

Engine behaviour was mostly written test first. Where a test was not seen to fail before its code,
[PROGRESS.md](../PROGRESS.md) or [REVIEW.md](REVIEW.md) says so for the later stages.

## Repeat it

```powershell
dotnet test CodeLens.slnx
```

```powershell
$env:CODELENS_BROWSER_TESTS = "1"; dotnet test CodeLens.slnx; Remove-Item Env:CODELENS_BROWSER_TESTS
```

```powershell
$env:CODELENS_JDK_TESTS = "1"; dotnet test tests/CodeLens.Web.Tests; Remove-Item Env:CODELENS_JDK_TESTS
```

## Not tested

- Browser engines other than Edge's (no Firefox or Safari).
- Real phones, tablets or touch input; narrow screens were emulated.
- Screen readers.
- The published site on GitHub Pages beyond one check by hand on 2026-12-08 (see
  [PROGRESS.md](../PROGRESS.md)).
- Time and memory in WebAssembly under heavy programs; the figures in [REVIEW.md](REVIEW.md) were
  measured on desktop .NET.
- Java programs beyond those written for the comparison.
- The real course syllabus, and whether students learn better with CodeLens.
