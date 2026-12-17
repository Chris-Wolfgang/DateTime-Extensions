# Release Workflow Setup Guide

This guide describes what `.github/workflows/release.yaml` does when a `v*` release tag is pushed,
the one-time configuration it depends on, and how to verify and troubleshoot a release. It is
written for this repository; the same shape applies to every repository created from the template.

## Overview

`release.yaml` triggers on **`push: tags: ['v*']`** and runs a validation-then-publish pipeline that:

- rebuilds the tagged commit and checks that the tag matches the `<Version>` in the source project;
- runs every test project on every target framework it declares (Windows runner, so the .NET
  Framework 4.6.2–4.8.1 slices run too) with the same coverage gate as `pr.yaml`
  (`CODECOV_MINIMUM` for production assemblies, 100 % for test assemblies);
- packs the NuGet package, smoke-installs it into a fresh console project, generates the third-party
  notices, a CycloneDX SBOM, the reproducible-build manifest, `SHA256SUMS.txt` (the hash of every
  `.dll` and `.pdb` it built) and `BUILD-MANIFEST.txt` (the SDK and runner it built with);
- verifies that the DocFX site builds before anything is published;
- publishes to NuGet.org through **OIDC trusted publishing** — there is no stored API key — and
  records a SLSA build-provenance attestation for the package;
- deploys the versioned documentation to GitHub Pages and attaches the packages, SBOM,
  `SHA256SUMS.txt`, `BUILD-MANIFEST.txt`, reproducible-build manifest, provenance bundle and
  coverage report to a **draft** GitHub Release, then publishes it. The release is complete before
  it is published, so it can be **immutable** (Settings → General → Releases → Enable release
  immutability): an immutable release takes no asset changes after publishing.

Releases are serialised (`concurrency: release-<tag>`, never cancelled), so a tag push and a Release
event for the same tag cannot run two publish pipelines against NuGet and gh-pages at once.

A Release published directly in the UI ("Publish release") is refused by the first step of
`validate-release`, before anything is built: it is already published, so its assets could not be
attached. The same check stops the tag-push run that such a click also starts.

## Required configuration

### NuGet.org trusted publishing (no secret)

`publish-nuget` signs in with `NuGet/login` using the job's OIDC token and pushes with the
short-lived key that action returns. Nothing is stored in repository secrets; the only `secrets.*`
any workflow here reads are `GITHUB_TOKEN` and `SECURITY_ALERTS_TOKEN` (the latter for
`security-alerts.yml`, unrelated to releases).

One-time setup on nuget.org, once per repository:

1. Sign in to nuget.org as the package owner (`Chris-Wolfgang`, the `user:` the login step passes).
2. Account → **Trusted Publishing** → add a policy for the GitHub repository
   `Chris-Wolfgang/DateTime-Extensions` with workflow file `release.yaml` (no environment).
3. For a brand-new package id, the first push has to be made by an owner the policy resolves to; after
   that the policy covers every version.

`publish-nuget` needs `id-token: write` (OIDC) and `attestations: write` (provenance); both are
declared on that job only.

### GitHub Pages

`trigger-docs` calls `docfx.yaml`, which pushes the built site to the `gh-pages` branch. Pages must be
configured to serve from `gh-pages` (root): Settings → Pages → Source "Deploy from a branch",
branch `gh-pages`, folder `/ (root)`. This repository already is.

### Branch ruleset on `main`

`Settings → Rules → Rulesets → Protect main branch`. The release itself does not read the ruleset,
but everything a release ships must have crossed it. As configured today it requires a pull
request, linear history, and these status checks:

- `Stage 1: Linux Tests (.NET 5.0-10.0) + Coverage Gate`
- `Stage 2: Windows Tests (.NET 5.0-10.0, Framework 4.6.2-4.8.1)`
- `Stage 3: macOS Tests (.NET 6.0-10.0)`
- `Security Scan (DevSkim)`, `Security Scan (CodeQL) (csharp)`, `Secrets Scan (gitleaks)`
- `Detect .NET Projects`, `Protected Files Guard`
- `Native AOT publish + run (linux-x64, net8.0)` and `(linux-x64, net10.0)`
- `zizmor`, `actionlint`, `ReSharper InspectCode`

Added by the ARM64 test-matrix standard and still to be required once each has passed on `main`
(the owner adds them with `Add-RequiredCheck.ps1`): `Stage 4: Linux ARM64 Tests`, `Stage 5: Windows ARM64 Tests`,
and `Native AOT publish + run (linux-arm64, net8.0)` and `(linux-arm64, net10.0)`.

Deletions and force-pushes are blocked. Fleet-wide ruleset changes are made with the scripts in the
`claude-sessions` repository, not from this one.

## Cutting a release

1. Every change since the last release has a fragment in `changelog/unreleased/` (the
   `Changelog Fragment Check` enforces this for PRs that touch `src/`).
2. On the release branch, run `pwsh ./scripts/changelog.ps1 bump` to see the version the fragments
   imply, then `pwsh ./scripts/changelog.ps1 assemble` to fold them into `CHANGELOG.md`.
3. Set `<Version>` in `src/Wolfgang.Extensions.DateTime/Wolfgang.Extensions.DateTime.csproj` to that
   version. Leave `<PackageValidationBaselineVersion>` at the **last published** version — it is bumped
   in a follow-up PR after the new package is on NuGet.org (ADR-0004).
4. Merge the release PR to `main`, then push the tag `vX.Y.Z` on that commit. Either:
   - **CLI:** `git tag vX.Y.Z origin/main` then `git push origin vX.Y.Z`. The workflow creates a
     draft release with generated notes.
   - **UI notes first:** on the **Releases** page choose **Draft a new release**, enter the tag
     `vX.Y.Z` targeting `main`, write the title and notes (the new CHANGELOG section is a good body)
     and click **Save draft**, *not* **Publish release**. Then push the tag as above; the workflow
     reuses your draft and appends the generated notes.

   `validate-release` fails immediately if the tag and `<Version>` disagree.
5. Do **not** click **Publish release** in the UI: that run fails by design (see above).

A test run can use a prerelease tag (for example `v0.0.1-test`; the csproj `<Version>` must match).
A tag containing `-` is published as a prerelease and never marked latest; the pipeline otherwise
runs identically.

## What the workflow does, job by job

```
push: tags: ['v*']
        │
        ▼
validate-release (windows)        refuse a release already published in the UI; tag ==
        │                          <Version>; restore; build Release; every test
        │                          project × every TFM; coverage gate (src ≥ CODECOV_MINIMUM,
        │                          tests = 100 %); upload coverage report
        ▼
pack-and-validate (windows)       build; third-party notices; dotnet pack; SHA256SUMS.txt and
        │                          BUILD-MANIFEST.txt; smoke-install the .nupkg into a net8.0
        │                          console app; CycloneDX SBOM; reproducible-build manifest;
        │                          upload packages
        ▼
verify-docs-build (windows)       docfx metadata + build, no deploy - a docs failure blocks
        │                          publishing instead of landing after the package is live
        ▼
publish-nuget (windows)           attest build provenance; NuGet/login (OIDC); dotnet nuget push
        │                          --skip-duplicate
        ├──────────────► trigger-docs        docfx.yaml: build and deploy versions/<tag> + latest
        │                                     to gh-pages (only after a successful publish)
        └──────────────► update-release-artifacts (ubuntu)
                                              attach .nupkg/.snupkg, *.bom.json (SBOM),
                                              SHA256SUMS.txt, BUILD-MANIFEST.txt,
                                              reproducible-build-manifest.json, the
                                              provenance bundle and the zipped coverage
                                              report to the draft Release (a saved UI
                                              draft, or one created here), then publish
                                              it and report whether it is immutable
```

Every job except `trigger-docs` (a reusable-workflow call) carries a `timeout-minutes`.

## Monitoring

- **Actions tab** → `Release on Tag Push` shows the run; each job's log names the step that
  failed.
- **Artifacts**: `release-coverage`, `nuget-packages`, `provenance-bundle`.
- **Releases page**: assets appear when `update-release-artifacts` finishes.
- **NuGet.org**: the package is indexed a few minutes after `publish-nuget`; the flat-container CDN
  can lag by 20–30 minutes, so a `dotnet add package` immediately afterwards may still see the old
  version.

## Troubleshooting

### "Release tag does not match csproj version"

`validate-release` compares the tag (without the leading `v`) to `<Version>`. Fix `<Version>` on
`main`, delete the draft Release (if any) and the tag, and push the tag again on the fixed commit —
do not re-run the failed workflow, it would still build the old commit.

### "Release ... was published directly in the GitHub UI" / "is already published"

The release was published before the workflow could attach its assets. Delete the release and the
tag, then push the tag again (optionally after saving a **draft** release in the UI).

### Tests fail on one framework

Read the job log for the TFM named in the failure and reproduce locally with
`dotnet test tests/<project> -c Release -f <tfm>`. The .NET Framework slices only run on Windows.

### "Zero tests ran for <tfm>"

`dotnet test` exits 0 when the adapter finds no tests; the guard fails the job instead. Usually the
`xunit.runner.visualstudio` version pinned for that TFM in the test csproj no longer supports it.

### Coverage gate failed / "ran but produced no coverage row"

Open the `release-coverage` artifact (`Summary.txt`). A module below its threshold needs tests; a test
assembly that ran but has no row means coverage collection broke for it — check that
`coverlet.collector` is still referenced and `coverlet.runsettings` still includes test assemblies.

### `publish-nuget` fails with 401/403

The trusted-publishing policy on nuget.org does not match this repository or workflow file, or the
package id is owned by a different account. Check Account → Trusted Publishing on nuget.org. There is
no `NUGET_API_KEY` secret to check; the workflow never had one.

### Smoke test fails to install the package

The `.nupkg` packed but a fresh net8.0 console project could not restore it. Look at the
`pack-and-validate` log for the NuGet error; typical causes are a dependency that is not on
NuGet.org yet or a `<TargetFrameworks>` change that removed the asset the consumer needed.

### Docs did not deploy

`trigger-docs` runs only after `publish-nuget` succeeded. If the package is live but the site is
stale, re-run the `Deploy DocFX Pages` workflow by hand (`workflow_dispatch`) with the tag name.

## After the release

- Open the baseline PR: `<PackageValidationBaselineVersion>` → the version just published
  (ADR-0004). Wait until the package is on the CDN, or the build cannot download the baseline.
- Prune the release branch; leave `main` and `gh-pages`.
