# Review flow map — DateTime-Extensions

The thorough code review (`claude-sessions/standards/code-review.md`) uses this map. A **file pass** reads every file. A **flow pass** traces each flow below end to end, through every file it crosses, and checks the invariants listed against it. When a reviewer finds a flow that is missing, they add it here in the ledger PR.

The library is one static class, `DateTimeExtensions`, so most of the repo is CI and release tooling. Two areas keep the review small.

## Areas

A file belongs to the first area whose pattern it matches.

| # | Area | Paths | Files | Lines (approx.) |
|---|---|---|---|---|
| 1 | library-docs | `src/`, `tests/`, `benchmarks/`, `examples/`, `docs/`, `docfx_project/`, `changelog/`, `assets/`, root `*.md`, `LICENSE` | 72 | 6,700 |
| 2 | ci-build | `.github/`, `scripts/`, `.githooks/`, `.config/`, and the root build and config files (`Directory.Build.*`, `.editorconfig`, `.globalconfig`, `BannedSymbols.txt`, `global.json`, `*.slnx`, `coverlet.runsettings`, `.gitleaks*`, `.gitattributes`, `.gitignore`, `.template-version`) | 75 | 15,000 |

## Invariants

| Id | Name | Meaning |
|---|---|---|
| I1 | kind-preserved | Every method returns a value with the same `DateTimeKind` as its input. No method converts between local, UTC and unspecified time. |
| I2 | boundary-exact | `FirstOf*` returns midnight of the period's first day. `EndOf*` returns the period's last tick (`.9999999`), never the next period's midnight. `Truncate*` drops exactly the named unit and everything below it. |
| I3 | range-edges | Inputs near `DateTime.MinValue` and `DateTime.MaxValue` never throw from arithmetic. `EndOf*` in year 9999 clamps to `MaxValue`; `FirstOfWeek` in the first days of year 1 clamps to `MinValue`, as the XML docs say. |
| I4 | week-rules | The `DayOfWeek` overloads reject undefined values with `ArgumentOutOfRangeException` (`ThrowIfUndefined`). The parameterless week overloads read `CultureInfo.CurrentCulture` at call time and nothing else is culture-dependent. |
| I5 | no-allocation | The methods are pure value arithmetic: no heap allocation, no shared state, safe from any thread. |
| I6 | docs-truthful | Every XML-doc `<example>` compiles (checked by `Tests.DocExamples`, which compiles the examples but never runs them) and its result comment states the real result (checked by hand in review; nothing runs the examples). README, docfx pages and ADRs describe the current API. |
| I7 | api-stability | Public-surface changes are tracked in `PublicAPI.*.txt`, pass package validation against the baseline version, and keep `AssemblyVersion` pinned to the major (ADR 0001, ADR 0004). |
| I8 | tfm-parity | Behaviour is identical on every target framework (`net462`, `netstandard2.0`, `net8.0`, `net10.0`, `net11.0`). Trim and AOT flags (`IsTrimmable`, `IsAotCompatible`) are only claimed where they hold, and the AOT smoke test proves them. |
| I9 | fail-closed | A CI or release gate that cannot evaluate fails instead of passing. Coverage, mutation and benchmark floors read real results. |

## Flows

| Id | Flow | Path | Invariants |
|---|---|---|---|
| F1 | Truncation | `TruncateMilliseconds` / `TruncateSeconds` → tick arithmetic → `new DateTime(ticks, Kind)` | I1 I2 I3 I5 I8 |
| F2 | Month and year boundaries | `FirstOfMonth` / `FirstOfYear` → `MidnightOf`; `EndOfMonth` / `EndOfYear` → `FirstOf*` → `AddMonths` / `AddTicks(-1)` or the year-9999 `MaxValue` clamp | I1 I2 I3 I5 |
| F3 | Quarter and half boundaries | `FirstOfQuarter` / `EndOfQuarter` / `FirstOfHalf` / `EndOfHalf` → `MidnightOf` → end-of-period arithmetic and clamp | I1 I2 I3 I5 |
| F4 | Week boundaries | `FirstOfWeek` / `EndOfWeek` (culture overloads → `CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek`) → `DayOfWeek` overloads → `ThrowIfUndefined` → tick arithmetic with the `MinValue` / `MaxValue` clamps | I1 I2 I3 I4 I5 I8 |
| F5 | Test suites | `Tests.Unit` (`DateTimeExtensionsTests`, `WeekCases`, `KindPreservationTests`, `Globalization/*`, `Performance/AllocationTests`) → `Tests.Fuzz` (`DateTimeProperties`) → Stryker (`stryker-config.json`) | I1 I2 I3 I4 I5 I9 |
| F6 | Doc examples | XML-doc `<example><code>` in `DateTimeExtensions.cs` → `DocExampleSource` extracts → `DocExampleCompiler` compiles → `DocExampleTests`; docfx site built from the same docs | I6 |
| F7 | AOT and trim | `IsTrimmable` / `IsAotCompatible` in the csproj → `Tests.Aot` (the whole unit suite, linked) published native by `aot-smoke.yaml` on PRs and before publishing in `release.yaml` | I8 I9 |
| F8 | Packaging and release | `Directory.Build.*` → pack → `PublicAPI.*.txt` analyzers → package validation baseline → SourceLink / reproducible build → `release.yaml` (validate, pack, docs, publish to NuGet, attach artifacts) → `docfx.yaml` | I7 I8 I9 |
| F9 | CI gates | `pr.yaml` (secrets scan, Detect .NET Projects, changelog fragment, InspectCode, Stages 1–5 with the coverage gate, DevSkim) → `scripts/build-pr.ps1` → stryker, fuzz, benchmarks, CodeQL, semgrep, scorecard, license audit, cross-platform differential | I9 I8 |
| F10 | Repo tooling | `scripts/` (`changelog.ps1`, `format.ps1`, `pin-actions.ps1`, `restack.ps1`, `security-alerts.ps1`, `tfm-parity.ps1`, `upgrade.ps1`, `Validate-DocsDeploy.ps1`) and `.githooks/pre-commit` | I9 |
