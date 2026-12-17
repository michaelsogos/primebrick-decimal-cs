# Release process — publishing to nuget.org (D-W09)

> The publish gate is a **semver tag push** — user-ratified 2026-12-17.
> Authentication is NuGet Trusted Publishing: no long-lived API key exists
> anywhere, by design. Do not reintroduce one.

## The contract

| piece | where it lives |
|---|---|
| trigger | push of a bare semver tag (`1.0.0` — **no `v` prefix**, ratified) |
| enforcement | `.github/workflows/release.yml` refuses non-semver tags AND any tag ≠ csproj `<Version>` — version drift is a hard fail before any push |
| authentication | `NuGet/login@v1` OIDC → one-hour key; the trusted policy on nuget.org binds repo owner + repo + this exact workflow filename (`release.yml`) |
| nuget username | repo variable `NUGET_USER` (Settings → Secrets and variables → Actions → **Variables**) — public info, not a secret |
| verification | the pipeline re-runs EVERYTHING before pushing: restore, build, full test suite against live PostgreSQL 18.4, byte-level package contract |

## Cutting a release

1. work lands on `develop` through the governed gitflow as always
2. bump `<Version>` in `src/PrimeBrick.Decimal/PrimeBrick.Decimal.csproj` on a
   feature branch (SemVer — the public API promise holds since 1.0.0)
3. open the release branch: `git checkout -b release/X.Y.Z` from develop
4. close it with the governed tool: `bun ../primebrick-v3-sdk/tools/gitflow.ts finish`
   (release branches merge into `main` per the tool's `BASE` table)
5. tag the main commit: `git tag X.Y.Z <sha>` — bare form, no `v`
6. `git push origin X.Y.Z` — **this push is the publish gate**: the workflow
   fires, verifies everything, pushes to nuget.org
7. watch the run: Actions → Release — green means the package is live
   (nuget.org indexing takes a few minutes after push)

## First-time setup (done once for 1.0.0 — recorded here for future repos)

- nuget.org → account → **Trusted Publishing** → Add policy:
  Repository Owner `michaelsogos`, Repository `primebrick-decimal-cs`,
  Workflow File `release.yml` (exact filename, case-insensitive match)
- public repos: the policy is permanent immediately (private repos get a
  7-day temporary activation until the first successful publish)

## Post-publish hardening — recommended, owner action

- request **prefix reservation** for `PrimeBrick.*` on nuget.org: nobody else
  can ever squat the namespace of future Primebrick packages
