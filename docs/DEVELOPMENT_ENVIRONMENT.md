# Development Environment

Audit date: 2026-12-02.

## 1. Machine

| Item | Found |
|---|---|
| OS | Windows 11 Pro 10.0.22631 |
| .NET SDK / runtime | 10.0.402 / 10.0.13 (pinned by `global.json`) |
| .NET global tools | none |
| IDEs | Visual Studio Community 2026, VS Code |
| Git | 2.50.1, user name and email configured |
| Node.js / npm | v25.3.0 present (needed only to bundle the editor). Odd-numbered Node releases are not LTS |
| Browsers | Chrome, Edge, Claude built-in browser |
| GitHub CLI (`gh`) | not installed |
| `claude` CLI on PATH | not found (Claude Code runs inside the desktop app; its version was not readable) |
| Playwright browsers | not downloaded; the browser tests use the installed Edge (157 when added) |
| PowerShell | Windows PowerShell 5.1 |

Side effect noted: the first `dotnet` command on this machine ran the .NET first-run setup,
which installed an ASP.NET Core HTTPS development certificate (not trusted). The .NET CLI
collects telemetry unless `DOTNET_CLI_TELEMETRY_OPTOUT=1` is set.

## 2. Claude Code tooling already available

| Name | Source | Purpose here | Scope |
|---|---|---|---|
| frontend-design | claude.ai plugin | UI direction (M2) | account |
| code-review-plugin | claude.ai plugin (description is partly Chinese; lists no C#) | Optional second opinion | account |
| claude-code-setup | claude.ai plugin | Automation advice, not needed now | account |
| `/code-review`, `/security-review`, `/simplify`, `run` | built-in skills | Review and verification | built in |
| Plan, Explore, general-purpose agents | built-in | Used only if requested | built in |
| Built-in browser | desktop app | Manual UI verification | session |

## 3. Connected MCP servers

Claude Docs and scheduled-tasks. Neither is required for CodeLens.

## 4. Added by this project

| Name | Source | Version | Purpose | Scope / permissions |
|---|---|---|---|---|
| `interpreter-development`, `blazor-ui`, `testing-standards` skills | written for this repo | — | Project standards | `.claude/skills/`, instructions only |
| `codelens-web` preview configuration | this repo | — | Run the app in the browser pane | `.claude/launch.json` |
| Microsoft.AspNetCore.Components.WebAssembly (+ DevServer) | NuGet, Microsoft | 10.0.13 | Blazor | project |
| xunit, xunit.runner.visualstudio | NuGet | 2.9.3, 3.1.4 | Tests | test project |
| Microsoft.NET.Test.Sdk | NuGet, Microsoft | 17.14.1 | Test host | test project |
| coverlet.collector | NuGet (template default) | 6.0.4 | Coverage | test project |
| bunit | NuGet, Egil Hansen, MIT (approved 2026-12-02) | 2.15.2 | Blazor component tests | `tests/CodeLens.Web.Tests` only, not shipped |
| @codemirror/state, view, language, commands | npm, MIT (approved 2026-12-02) | 6.7.6, 6.44.2, 6.13.1, 6.11.2 | Code editor | `tools/editor` |
| @lezer/highlight | npm, MIT | 1.2.5 | Syntax colour tags | `tools/editor` |
| esbuild | npm, MIT; runs an install script for its platform binary | 0.28.2 | Bundles the editor | `tools/editor`, development only |

`npm audit` reported 0 vulnerabilities. Licence texts for the shipped packages are in
`src/CodeLens.Web/wwwroot/js/THIRD-PARTY-NOTICES.txt`.

`dotnet list package --vulnerable --include-transitive` reported no known vulnerable packages
on the audit date, and none for `CodeLens.Web.Tests` after adding bUnit. Both package checks
were repeated on 2026-12-05 with the same result.

For the move to Java, a JDK 21 already used for the comparison test compiles and runs only
programs written in this repository.

## 5. Suggested, waiting for the student

| Item | Publisher | Why | Access to note |
|---|---|---|---|
| csharp-lsp plugin | Anthropic | C# code intelligence | Marked "privileged". Expected to need the `csharp-ls` .NET tool (third party), to be confirmed before installing |
| Superpowers plugin | obra (directory partner) | TDD and debugging workflow | Marked "privileged"; adds a session-start hook that influences every session where enabled |
| Microsoft Learn connector | Microsoft | Accurate .NET/Blazor documentation | Remote read-only documentation search; queries are sent to Microsoft |

## 6. Considered and not selected

| Item | Reason |
|---|---|
| Context7 | Overlaps Microsoft Learn for a .NET-only project |
| Playwright MCP plugin | Built-in browser covers manual checks; automated E2E will use Playwright for .NET |
| GitHub connector / `gh` | Not needed until you want a remote repository |
| Community "superpowers" variants | Duplicate skills |

## 7. Later steps needing approval

- M11: `Microsoft.Playwright` 1.65.2 package, approved 2026-12-02, using the installed Edge. No
  browser was downloaded.
