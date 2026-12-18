# Wolfgang.Extensions.DateTime

A collection of extension methods for `DateTime` data type in .Net

[![NuGet](https://img.shields.io/nuget/v/Wolfgang.Extensions.DateTime.svg?logo=nuget&label=NuGet)](https://www.nuget.org/packages/Wolfgang.Extensions.DateTime)
[![NuGet downloads](https://img.shields.io/nuget/dt/Wolfgang.Extensions.DateTime.svg?logo=nuget&label=downloads)](https://www.nuget.org/packages/Wolfgang.Extensions.DateTime)
[![PR build](https://img.shields.io/github/actions/workflow/status/Chris-Wolfgang/DateTime-Extensions/pr.yaml?event=pull_request&label=PR%20build&logo=github)](https://github.com/Chris-Wolfgang/DateTime-Extensions/actions/workflows/pr.yaml)
[![Release](https://img.shields.io/github/actions/workflow/status/Chris-Wolfgang/DateTime-Extensions/release.yaml?label=release&logo=github)](https://github.com/Chris-Wolfgang/DateTime-Extensions/actions/workflows/release.yaml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-Multi--Targeted-purple.svg)](https://dotnet.microsoft.com/)
[![GitHub](https://img.shields.io/badge/GitHub-Repository-181717?logo=github)](https://github.com/Chris-Wolfgang/DateTime-Extensions)
[![OpenSSF Scorecard](https://api.scorecard.dev/projects/github.com/Chris-Wolfgang/DateTime-Extensions/badge)](https://scorecard.dev/viewer/?uri=github.com/Chris-Wolfgang/DateTime-Extensions)

---

## 📦 Installation

```bash
dotnet add package Wolfgang.Extensions.DateTime
```

**NuGet Package:** [Wolfgang.Extensions.DateTime](https://www.nuget.org/packages/Wolfgang.Extensions.DateTime)

---

## 📄 License

This project is licensed under the **MIT License**. See the [LICENSE](LICENSE) file for details.

---

## 📚 Documentation

- **GitHub Repository:** [https://github.com/Chris-Wolfgang/DateTime-Extensions](https://github.com/Chris-Wolfgang/DateTime-Extensions)
- **API Documentation:** https://Chris-Wolfgang.github.io/DateTime-Extensions/
- **CHANGELOG:** [CHANGELOG.md](CHANGELOG.md)
- **Contributing Guide:** [CONTRIBUTING.md](CONTRIBUTING.md)
- **Formatting Guide:** [docs/README-FORMATTING.md](docs/README-FORMATTING.md)
- **DocFX Version Picker Troubleshooting:** [docs/DOCFX-VERSION-PICKER.md](docs/DOCFX-VERSION-PICKER.md)
- **Release Workflow Setup:** [docs/RELEASE-WORKFLOW-SETUP.md](docs/RELEASE-WORKFLOW-SETUP.md)
- **Workflow Security:** [docs/WORKFLOW_SECURITY.md](docs/WORKFLOW_SECURITY.md)
- **Reproducible Builds:** [REPRODUCIBLE-BUILD.md](REPRODUCIBLE-BUILD.md)

---

## 🚀 Quick Start

```csharp
using System;                          // DateTime, DayOfWeek
using Wolfgang.Extensions.DateTime;

var now = DateTime.UtcNow;

now.TruncateMilliseconds();          // strips fractional seconds
now.TruncateSeconds();               // rounds down to the minute
now.FirstOfMonth();                  // → first day of this month, 00:00:00
now.EndOfMonth();                    // → last tick of this month
now.FirstOfYear();                   // → January 1 of this year, 00:00:00
now.EndOfYear();                     // → last tick of this year
now.FirstOfWeek();                   // → first day of the week (current culture)
now.FirstOfWeek(DayOfWeek.Monday);   // → first day of the week (explicit)
now.EndOfWeek();                     // → last tick of the week (current culture)
now.EndOfWeek(DayOfWeek.Monday);     // → last tick of the week (explicit)
now.FirstOfQuarter();                // → first day of this calendar quarter
now.EndOfQuarter();                  // → last tick of this calendar quarter
now.FirstOfHalf();                   // → first day of this calendar half-year
now.EndOfHalf();                     // → last tick of this calendar half-year
```

All methods are pure: they return a new `DateTime` and never mutate the input. The
returned value preserves the original's `DateTimeKind` (Utc / Local / Unspecified)
unless explicitly noted.

---

## ✨ Features

The table below is a snapshot of the public API at the time of writing. For the
authoritative list (kept in sync with source on every release), see the
[API documentation](https://Chris-Wolfgang.github.io/DateTime-Extensions/api/Wolfgang.Extensions.DateTime.DateTimeExtensions.html).

### Methods
| Method | Description |
|--------|-------------|
| `TruncateMilliseconds` | Removes fractional seconds, returning a DateTime accurate to the whole second. |
| `TruncateSeconds`| Strips seconds and smaller units, yielding a DateTime rounded down to the minute. |
| `FirstOfMonth`| Produces a new `DateTime` set to the first day of the month at midnight of the specified `DateTime`. |
| `EndOfMonth`| Computes the final tick of the month for the specified `DateTime`. |
| `FirstOfYear`| Creates a `DateTime` corresponding to January 1 of the same year as the specified `DateTime`. |
| `EndOfYear`| Returns the final tick of the year of the specified `DateTime`. |
| `FirstOfWeek()`| Uses the current culture’s first day of the week to locate the week’s starting `DateTime`. |
| `FirstOfWeek(DayOfWeek firstDayOfWeek)`| Uses the specified first day of the week to locate the week’s starting `DateTime`. |
| `EndOfWeek()`| Uses the current culture’s first day, calculates the final tick of the week. |
| `EndOfWeek(DayOfWeek firstDayOfWeek)`| Uses the specified first day, calculates the final tick of the week. |
| `FirstOfQuarter`| Returns the first day of the calendar quarter (Q1 Jan-Mar, Q2 Apr-Jun, Q3 Jul-Sep, Q4 Oct-Dec) at 00:00. |
| `EndOfQuarter`| Returns the final tick of the calendar quarter. Clamps at `DateTime.MaxValue` for Q4 of year 9999. |
| `FirstOfHalf`| Returns the first day of the calendar half-year (H1 Jan-Jun, H2 Jul-Dec) at 00:00. |
| `EndOfHalf`| Returns the final tick of the calendar half-year. Clamps at `DateTime.MaxValue` for H2 of year 9999. |



### Examples

```csharp
using System;                          // DateTime, DateTimeKind, DayOfWeek
using Wolfgang.Extensions.DateTime;

var ts = new DateTime(2026, 5, 26, 13, 45, 30, 123, DateTimeKind.Utc);

ts.TruncateMilliseconds();    // 2026-05-26 13:45:30.000 Utc
ts.TruncateSeconds();         // 2026-05-26 13:45:00.000 Utc
ts.FirstOfMonth();            // 2026-05-01 00:00:00.000 Utc
ts.EndOfMonth();              // 2026-05-31 23:59:59.9999999 Utc
ts.FirstOfYear();             // 2026-01-01 00:00:00.000 Utc
ts.EndOfYear();               // 2026-12-31 23:59:59.9999999 Utc

ts.FirstOfWeek(DayOfWeek.Sunday); // 2026-05-24 00:00:00.000 Utc
ts.EndOfWeek(DayOfWeek.Sunday);   // 2026-05-30 23:59:59.9999999 Utc

ts.FirstOfQuarter();              // 2026-04-01 00:00:00.000 Utc  (Q2: Apr-Jun)
ts.EndOfQuarter();                // 2026-06-30 23:59:59.9999999 Utc
ts.FirstOfHalf();                 // 2026-01-01 00:00:00.000 Utc  (H1: Jan-Jun)
ts.EndOfHalf();                   // 2026-06-30 23:59:59.9999999 Utc
```

Boundary safety: `EndOfMonth` / `EndOfYear` / `EndOfWeek` /
`EndOfQuarter` / `EndOfHalf` all clamp at `DateTime.MaxValue` instead
of throwing; `FirstOfWeek` clamps at `DateTime.MinValue`. See
[CHANGELOG.md](CHANGELOG.md) v1.2.0 for the month / year / week
boundary fixes and v1.3.0 for the quarter / half clamping added
with the new methods.

---

## 🎯 Supported Frameworks

This library targets:

- **.NET Framework:** 4.6.2
- **.NET Standard:** 2.0
- **.NET:** 8.0, 10.0, 11.0

See the [NuGet package page](https://www.nuget.org/packages/Wolfgang.Extensions.DateTime/) for the authoritative per-TFM compatibility matrix.

### Test matrix

Every pull request runs the test suite on five legs, each over the target frameworks that runtime supports there:

| Leg | Runner | Target frameworks tested |
|---|---|---|
| linux-x64 | `ubuntu-24.04` (Stage 1, coverage gate) | netcoreapp3.1 and net5.0 and later |
| windows-x64 | `windows-latest` (Stage 2) | every TFM, .NET Framework 4.6.2-4.8.1 included |
| macos-arm64 | `macos-latest` (Stage 3) | net6.0 and later |
| linux-arm64 | `ubuntu-24.04-arm` (Stage 4) | net6.0 and later |
| windows-arm64 | `windows-11-arm` (Stage 5) | net6.0 and later (.NET Framework runs on Stage 2) |

The native AOT smoke test publishes the whole unit test suite (`Tests.Aot`) as a net10.0 native binary and runs it on linux-x64 and linux-arm64.

---

## 🌍 Culture sensitivity

**Exactly two methods depend on the current culture**, and they are the two that have to:

| Method | What it reads | For a fixed answer |
|---|---|---|
| `FirstOfWeek()` | `CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek` | `FirstOfWeek(DayOfWeek)` |
| `EndOfWeek()` | `CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek` | `EndOfWeek(DayOfWeek)` |

The same instant therefore starts its week on Sunday under `en-US` and on Monday under `de-DE`. If
that matters, use the explicit-`DayOfWeek` overload rather than relying on whatever culture the
thread happens to be carrying.

**Every other method is culture-invariant by contract**, not by accident. The test suite invokes all
of them under `en-US`, `tr-TR`, `de-DE`, `zh-CN`, `ar-SA` and `ja-JP` — swapping both
`CurrentCulture` and `CurrentUICulture` — and fails if any answer differs from the invariant-culture
one. `ar-SA` is on that list because its default calendar is not Gregorian, which is the plausible
way a date library breaks under a culture even when it formats nothing. A method that starts reading
the culture without being added to the table above fails the suite.

The guarantee also holds in a trimmed or native-AOT publish: the AOT smoke test runs the unit suite as a native binary,
and a test there asserts that `de-DE` still starts its week on Monday, so a published binary that lost its culture data fails CI instead of
quietly answering as though every culture were invariant.

### Allocation

**Every method allocates zero bytes.** There is no opt-in hot-path subset: all fourteen take a
`DateTime`, do integer arithmetic, and return a `DateTime`, so none of them has a reason to allocate.
A test measures `GC.GetAllocatedBytesForCurrentThread()` around each call and fails with the byte
count and the call site if that ever stops being true. The measurement needs .NET Core 3.0 or later —
there is no .NET Framework equivalent — so it runs on those slices and is compiled out on `net4x`
rather than asserting something weaker there.

---

## 🔐 Verify the build

You do not have to take our word for what is in a published package.

- **Rebuild it yourself.** Every commit is verified to be *reproducible*, not merely deterministic:
  CI builds it on Windows in two different directories and on Linux. It fails if the two Windows
  builds differ in any assembly, PDB or package entry, or if any `.dll` or `.pdb` differs between
  Linux and Windows; the other package entries (XML docs, `.nuspec`, OPC metadata) are compared
  across operating systems and reported, because their newlines differ.
  [REPRODUCIBLE-BUILD.md](REPRODUCIBLE-BUILD.md) has the step-by-step
  procedure for checking a released package against its tag, including which differences are
  expected and which are worth reporting. Each release also attaches `SHA256SUMS.txt` (the hash of
  every `.dll` and `.pdb` it built) and `BUILD-MANIFEST.txt` (the SDK and runner it built with),
  both covered by its provenance attestation.
- **Check where it came from.** Each release carries a SLSA build-provenance bundle you can verify
  with `gh attestation verify`. See
  [Verifying a release](SECURITY.md#verifying-a-release) in the security policy.

---

## 🔍 Code Quality & Static Analysis

This project enforces **strict code quality standards** through **8 specialized analyzers**, an `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` Release gate, and custom async-first rules:

### Analyzers in Use

1. **Microsoft.CodeAnalysis.NetAnalyzers** — Built-in .NET analyzers for correctness and performance
2. **Roslynator.Analyzers** — Advanced refactoring and code quality rules
3. **AsyncFixer** — Async/await best practices and anti-pattern detection
4. **Microsoft.VisualStudio.Threading.Analyzers** — Thread safety and async patterns
5. **Microsoft.CodeAnalysis.BannedApiAnalyzers** — Prevents usage of banned synchronous APIs (see `BannedSymbols.txt`)
6. **Meziantou.Analyzer** — Comprehensive code quality rules
7. **SonarAnalyzer.CSharp** — Industry-standard code analysis
8. **Microsoft.CodeAnalysis.PublicApiAnalyzers** — Tracks the public API surface via `PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt`; surfaces additions/removals at compile time as a breaking-change review gate


---

## 🛠️ Building from Source

### Prerequisites
- [.NET 11.0 SDK](https://dotnet.microsoft.com/download) to build this repository (`global.json` pins 11.0.100 with `rollForward: latestFeature`). That is a build-tool requirement only: your own project can target any framework the package ships for (`net462`, `netstandard2.0`, `net8.0`, `net10.0` or `net11.0`)
- Optional: [PowerShell Core](https://github.com/PowerShell/PowerShell) for formatting scripts

### Build Steps

```bash
# Clone the repository
git clone https://github.com/Chris-Wolfgang/DateTime-Extensions.git
cd DateTime-Extensions

# Restore dependencies
dotnet restore

# Build the solution
dotnet build --configuration Release

# Run tests
dotnet test --configuration Release

# Run code formatting (PowerShell Core)
pwsh ./scripts/format.ps1
```

### Code Formatting

This project uses `.editorconfig` and `dotnet format`:

```bash
# Format code
dotnet format

# Verify formatting without changing files
dotnet format --verify-no-changes
```

See [docs/README-FORMATTING.md](docs/README-FORMATTING.md) for detailed formatting guidelines.

### Building Documentation

This project uses [DocFX](https://dotnet.github.io/docfx/) to generate API documentation:

```bash
# Restore the pinned DocFX local tool (.config/dotnet-tools.json)
dotnet tool restore

# Generate API metadata and build documentation
cd docfx_project
dotnet docfx metadata  # Extract API metadata from source code
dotnet docfx build     # Build HTML documentation

# Output is written to docfx_project/_site/ (not committed)
```

The documentation is built and deployed to GitHub Pages by `release.yaml` when a GitHub Release is
published (it calls `docfx.yaml`, which can also be run by hand from the Actions tab).

**Local Preview:**
```bash
# Serve documentation locally (with live reload)
cd docfx_project
dotnet docfx build --serve

# Open http://localhost:8080 in your browser
```

**Documentation Structure:**
- `docfx_project/` - DocFX configuration and source files
- `docfx_project/_site/` - Generated HTML output (deployed to GitHub Pages; not in the repository)
- `docs/` - Hand-written documentation, ADRs (`docs/adr/`) and migration guides (`docs/migrations/`)
- `docfx_project/index.md` - Main landing page content
- `docfx_project/docs/` - Additional documentation articles
- `docfx_project/api/` - Auto-generated API reference YAML files

---


## 🤝 Contributing

Contributions are welcome! Please see [CONTRIBUTING.md](CONTRIBUTING.md) for:
- Code quality standards
- Build and test instructions
- Pull request guidelines
- Analyzer configuration details
