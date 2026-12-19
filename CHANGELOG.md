# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

Unreleased changes are kept as fragments in `changelog/unreleased/` and assembled into a version
section here by `scripts/changelog.ps1 assemble` at release time.

## [1.4.2] - 2026-12-18

### Documentation

- The docs site's "API Reference" links now stay within the version you are reading instead of jumping to the latest version's API. (#732)
- The README now says that CI fails when any `.dll` or `.pdb` differs between the Linux and Windows builds, matching REPRODUCIBLE-BUILD.md. (#730)
- REPRODUCIBLE-BUILD.md now says that `global.json` pins SDK 11.0.100 with `rollForward: latestFeature`, instead of saying the SDK is an unpinned 10.0.x. (#729)

### Internal

- `PackageValidationBaselineVersion` advances to 1.4.1 now that the release is on the NuGet CDN, so the next release validates its API surface against what actually shipped. (#692)

## [1.4.1] - 2026-12-07

### Added

- The package now ships a `net11.0` build (.NET 11, GA 2026-11-10), and the unit tests run on .NET 11. (#642)

### Documentation

- The `EndOfWeek(DateTime, DayOfWeek)` IntelliSense remarks no longer cite internal issue numbers. (#601)
- The NuGet package tags now include the quarter and half-year boundary methods (`FirstOfQuarter`, `EndOfQuarter`, `FirstOfHalf`, `EndOfHalf`). (#603)

## [1.4.0] - 2026-09-30

> **Behaviour change - read before upgrading.** Two methods now return different results for
> inputs that previously produced a value. The public API surface is unchanged and
> `AssemblyVersion` stays `1.0.0.0` (so .NET Framework consumers need no binding redirect),
> which is why this is a MINOR release - but both changes are observable at runtime:
>
> - `FirstOfWeek(DateTime, DayOfWeek)` and `EndOfWeek(DateTime, DayOfWeek)` now throw
>   `ArgumentOutOfRangeException` for a `DayOfWeek` outside `Sunday`..`Saturday`, where they
>   previously returned `DateTime.MinValue`. Only calls passing an undefined enum value are
>   affected, and they were getting a meaningless date.
> - `EndOfWeek(DateTime, DayOfWeek)` returns different - correct - values for 21
>   `(date, firstDayOfWeek)` pairs in the first six days of year 1.

### Added

- The net8.0 and net10.0 assemblies are marked `IsTrimmable` and `IsAotCompatible`, so consumers publishing trimmed or native-AOT builds get the analysers and the metadata that lets the trimmer trust this library. (#415)

### Fixed

- `EndOfWeek(DateTime, DayOfWeek)` now returns the correct week end in the first six days of year 1 - it no longer inherits `FirstOfWeek`'s `DateTime.MinValue` clamp, which made it report a day up to six days late for 21 `(date, firstDayOfWeek)` pairs - and is idempotent over the whole representable range (#436). (#521)
- The package no longer ships `icon.ico` as a content asset (five copies, 338 KB) that was copied into `packages.config` projects; `PackageIcon` is unchanged. (#492)
- `FirstOfWeek(DateTime, DayOfWeek)` and `EndOfWeek(DateTime, DayOfWeek)` now throw `ArgumentOutOfRangeException` for a `DayOfWeek` value outside `Sunday`..`Saturday` instead of silently walking back to `DateTime.MinValue`. (#496)

### Documentation

- Every public method now carries an XML-doc `<example>` showing a real call and its result, and a test project compiles every one of them so they cannot drift from the API. (#426)

### Internal

- Raised the production-code coverage floor (`CODECOV_MINIMUM`) from 90% to 95%, per the fleet coverage policy. Also synced `scripts/build-pr.ps1` to run ReportGenerator and DevSkim as the pinned local tools (`dotnet reportgenerator`/`dotnet devskim`) instead of unreliable global installs, so a missing tool now fails loudly locally instead of silently reporting a false pass. (#462)
- Implicit usings are disabled in every project, so each file states the `using` directives it needs on every target framework rather than inheriting a different set per framework. (#414)
- `FirstOfWeek`, `EndOfWeek`, `TruncateMilliseconds` and `TruncateSeconds` now use constant-time tick arithmetic instead of a day-by-day walk or a full calendar decomposition; results are unchanged. (#497)
- The build now runs `EnablePackageValidation` against the last published version, so an unintentional binary-breaking change fails before release. (#415)
- The package's copyright is a literal year rather than `$([System.DateTime]::UtcNow.Year)`, so `AssemblyCopyrightAttribute` and the nuspec no longer carry the year the build ran and a rebuild still matches the released binary. v1.3.2 shipped `Copyright (c) 2026`; this release ships `Copyright (c) 2025`, matching `LICENSE`. (#532)

## [1.3.2] - 2026-07-12

### Fixed

- `EndOfWeek`: kill equivalent Stryker mutant on the 7-day boundary (#217).

## [1.3.1] - 2026-05-28

### Added

- Docs site: version picker dropdown on the published DocFX site, with a
  landing-page redirect to the latest released version.
- Examples: `FirstOfQuarter` / `EndOfQuarter` / `FirstOfHalf` / `EndOfHalf`
  demos in both example apps.
- README: Quick Start + Examples now demonstrate the Q/H methods.

### Changed

- Internal: extracted a private `MidnightOf` helper to DRY up the
  `FirstOf*` midnight-construction pattern. No public-API impact.
- CHANGELOG / `DateTime-Extensions.slnx` housekeeping.
- CI: canonical workflow sync (Stage 2 coverage regex, ruleset
  enforcement, version-picker.js header).

### Fixed

- **Binding stability on .NET Framework consumers.** v1.3.0 inadvertently
  shipped with `AssemblyVersion=1.3.0.0` (SDK-derived from `<Version>`
  after the explicit `<AssemblyVersion>1.0.0.0</AssemblyVersion>` line was
  dropped in the v1.3.0 csproj cleanup). That changed the assembly's
  binding identity vs the 1.0 / 1.1 / 1.2 line, which all shipped with
  `AssemblyVersion=1.0.0.0`. Without a binding redirect, .NET Framework
  consumers upgrading from any of those to v1.3.0 would have hit
  `FileLoadException: Could not load file or assembly 'Wolfgang.Extensions.DateTime, Version=1.3.0.0, ...'`.

  v1.3.1 restores the explicit pin: `<AssemblyVersion>1.0.0.0</AssemblyVersion>`.
  Future minor/patch bumps on the 1.x line will keep this binding identity;
  `AssemblyVersion` will only change on a deliberate breaking API change
  (i.e., a 2.0 release). `<FileVersion>` now explicitly tracks
  `$(Version).0` so file-version metadata still reflects every release.

  Pre-1.3.0 → 1.3.1 consumers do not need a binding redirect (the binding
  identity is the same `1.0.0.0` they already linked against). v1.3.0 →
  1.3.1 consumers also do not need one going forward, but anyone on v1.3.0
  today is referencing `Version=1.3.0.0` and will need either a binding
  redirect or a re-reference + recompile to pick up 1.3.1. The damage from
  v1.3.0 cannot be fully undone after release; v1.3.1 stops the bleeding
  for everyone who hasn't yet adopted v1.3.0.
- `PublicAPI.Shipped.txt`: promoted the four Q/H entries that were left in
  `PublicAPI.Unshipped.txt` at the v1.3.0 tag. The methods themselves
  shipped in v1.3.0; this is a metadata correction, not an API change.

## [1.3.0] - 2026-05-26

### Added

- `FirstOfQuarter()` / `EndOfQuarter()` extension methods returning the
  first day (at 00:00) and last tick of the calendar quarter containing
  the input. Quarters: Q1 Jan-Mar, Q2 Apr-Jun, Q3 Jul-Sep, Q4 Oct-Dec.
  `EndOfQuarter()` clamps at `DateTime.MaxValue` for Q4 of year 9999.
- `FirstOfHalf()` / `EndOfHalf()` extension methods returning the
  first day (at 00:00) and last tick of the calendar half-year
  containing the input. Halves: H1 Jan-Jun, H2 Jul-Dec. `EndOfHalf()`
  clamps at `DateTime.MaxValue` for H2 of year 9999.
- All four new methods preserve the input's `DateTimeKind` and are
  covered by unit tests across every TFM (Theory cases for all 12
  input months on Quarter, all 12 on Half, plus boundary + Kind tests)
  and by gh-pages benchmark chart series.
- `PublicApiAnalyzer` baseline activated. `PublicAPI.Shipped.txt`
  captures the v1.3.0 public surface (14 extension method overloads +
  the static class); future surface changes will surface as RS0016
  / *REMOVED* diffs at compile time.
- BenchmarkDotNet baseline project
  (`benchmarks/Wolfgang.Extensions.DateTime.Benchmarks`) plus
  `benchmarks.yaml` workflow that publishes trend charts to gh-pages
  `/dev/bench/`.
- `<RepositoryUrl>` and `<PackageTags>` package metadata in src csproj.

### Changed

- Analyzer `PackageReference`s consolidated back into `Directory.Build.props`
  (reverses the v1.2.0 per-project split — see the v1.2.0 entry below). The
  consolidated location is the single source of truth for the canonical
  template-sync flow; per-project opt-out is still available via overrides
  in a project's own csproj.
- README rewritten: filled Quick Start + Examples, added NuGet / build /
  release badges, moved DocFX troubleshooting out of README into
  `docs/DOCFX-VERSION-PICKER.md`, corrected analyzer count (7 → 8 with
  PublicApiAnalyzer), bumped build prereq from .NET 8.0 → 10.0 SDK.
- `<AssemblyVersion>` dropped from src csproj — let SDK derive from
  `<Version>` so all version metadata stays in lock-step on every bump
  (the previously-hardcoded `1.0.0` was stale relative to released
  package versions from v1.1.0 onward).
- CHANGELOG seeded with v1.0.0 / v1.1.0 / v1.2.0 entries from git tag
  history.

### Removed

- `REPO-INSTRUCTIONS.md` template scaffolding (its own opening said
  "delete this file after setup"; the repo has been live since v1.0.0).
- `TEMPLATE-PLACEHOLDERS.md` and `TEMPLATE-REPO-PLACEHOLDERS-EXPLANATION.md`
  template scaffolding files (also from initial setup, no longer needed).

## [1.2.0] - 2026-04-27

### Fixed

- Boundary crashes in `FirstOfMonth`, `EndOfMonth`, `FirstOfYear`,
  `EndOfYear`, `FirstOfWeek`, `EndOfWeek` near `DateTime.MaxValue` and
  `DateTime.MinValue` — methods now return the boundary value instead of
  throwing.
- `FirstOfWeek` no longer carries the input's time-of-day into the
  returned value (now consistently returns `00:00:00.0000000`).

### Changed

- Analyzer `PackageReference`s moved from `Directory.Build.props` into
  individual csproj files for this release (reverted in 1.3.0 - see
  above - when the canonical template-sync settled on
  `Directory.Build.props` as the fleet-wide source of truth).

## [1.1.0] - 2026-03-31

### Changed

- Dropped `netcoreapp3.1` target. Supported frameworks are now
  `net462`, `netstandard2.0`, `net8.0`, and `net10.0`.

### Fixed

- `TruncateMilliseconds` and `TruncateSeconds` now use the 8-parameter
  `DateTime` constructor with explicit `millisecond=0`, removing an
  ambiguity that surfaced under some culture settings.
- XML documentation corrections (`EndOfWeek` previously said "end of
  the month").

### Removed

- `StyleCop.Analyzers` PackageReference removed in favour of the
  consolidated analyzer set (Roslynator, Meziantou, SonarAnalyzer).

## [1.0.0] - 2026-01-18

### Added

- Initial release with `TruncateMilliseconds`, `TruncateSeconds`,
  `FirstOfMonth`, `EndOfMonth`, `FirstOfYear`, `EndOfYear`,
  `FirstOfWeek`, `EndOfWeek` extension methods on `System.DateTime`.
- Multi-framework targeting: `net462`, `netstandard2.0`,
  `netcoreapp3.1`, `net8.0`, `net10.0`.

[Unreleased]: https://github.com/Chris-Wolfgang/DateTime-Extensions/compare/v1.4.2...HEAD
[1.4.2]: https://github.com/Chris-Wolfgang/DateTime-Extensions/compare/v1.4.1...v1.4.2
[1.4.1]: https://github.com/Chris-Wolfgang/DateTime-Extensions/compare/v1.4.0...v1.4.1
[1.4.0]: https://github.com/Chris-Wolfgang/DateTime-Extensions/compare/v1.3.2...v1.4.0
[1.3.2]: https://github.com/Chris-Wolfgang/DateTime-Extensions/compare/v1.3.1...v1.3.2
[1.3.1]: https://github.com/Chris-Wolfgang/DateTime-Extensions/compare/v1.3.0...v1.3.1
[1.3.0]: https://github.com/Chris-Wolfgang/DateTime-Extensions/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/Chris-Wolfgang/DateTime-Extensions/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/Chris-Wolfgang/DateTime-Extensions/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/Chris-Wolfgang/DateTime-Extensions/releases/tag/v1.0.0
