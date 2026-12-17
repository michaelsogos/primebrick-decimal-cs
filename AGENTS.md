# AI AGENT INSTRUCTIONS - PrimeBrick.Decimal (.NET)

## Documentation is the contract — code is the proof

- Docs (`AGENTS.md`, `docs/ai/`, `docs/dev-guide/`) are the source of truth for
  HOW work happens here. Source code is never documentation.
- Need to know how to do something? Find it in the doc FIRST. Read code only
  as the prova del 9 — to verify behavior matches the doc.
- Doc and code disagree? Report the discrepancy — do NOT fix docs silently
  and do NOT create new files in `docs/` on your own initiative: propose the
  text, write only after approval.

## Commit cadence — every change turn commits

A turn that modifies files ENDS with a commit, immediately pushed.

- Before every commit: `dotnet build` green AND `dotnet test` green.
- A green build alone is NEVER "verified" — run the tests and look at the
  output before claiming verification.

## Repository overview

`PrimeBrick.Decimal` is the **arbitrary-precision base-10 decimal library for
.NET** — the sibling port of `@primebrick/decimal` (TypeScript), filling the
BigDecimal gap the BCL never shipped (dotnet/runtime#83907, #118134 closed
not-planned). PostgreSQL `numeric` parity is the contract: what PG computes,
this library computes digit-for-digit.

**Hard invariants:**

- **Zero runtime dependencies** — BCL only. This package is a dependency
  foundation: it must stay clean forever.
- **PG parity over convenience** — division applies PostgreSQL
  `select_div_scale` semantics; scale is part of the value; never lose
  precision silently.
- **Invariant culture always** — `.` decimal separator in parse/format,
  never machine culture.
- **No implicit floating-point conversions** — `double`/`float` enter only
  through explicit, documented lossy paths.
- **NaN/Infinity are outside the domain** — construction throws.

**Governing plan** (workspace):
`primebrick-workspace/ai-plans/arch-polyglot-csharp-decimal.md` — read it
before any governed work.

**Documentation language:** English.

## Commands — the dev loop is the container, never the host

**Execution of compiled code on the Windows host is impossible by design**:
Smart App Control (enforcement) blocks loading unsigned locally-built DLLs —
every dev machine's own output. SAC is never disabled or weakened: the dev
loop runs inside the pinned SDK container, which is byte-identical to CI and
production packaging (dev-container doctrine, W21).

One-time setup:

```bash
docker build --target dev -t primebrick-decimal-cs:dev .
docker volume create primebrick-nuget-cache
```

Canonical loop — run from the repo root (git-bash: the `MSYS_NO_PATHCONV=1`
prefix is mandatory, MSYS rewrites posix-like `-v` paths):

| action | command |
|---|---|
| build | `MSYS_NO_PATHCONV=1 docker run --rm -v "$PWD:/src" -v primebrick-nuget-cache:/nuget-cache primebrick-decimal-cs:dev dotnet build` |
| test | `MSYS_NO_PATHCONV=1 docker run --rm -v "$PWD:/src" -v primebrick-nuget-cache:/nuget-cache primebrick-decimal-cs:dev dotnet test` |
| restore (locked) | `MSYS_NO_PATHCONV=1 docker run --rm -v "$PWD:/src" -v primebrick-nuget-cache:/nuget-cache primebrick-decimal-cs:dev dotnet restore --locked-mode` |
| pack | `MSYS_NO_PATHCONV=1 docker run --rm -v "$PWD:/src" -v primebrick-nuget-cache:/nuget-cache primebrick-decimal-cs:dev dotnet pack -c Release` |
| verify package (byte-level contract) | `MSYS_NO_PATHCONV=1 docker run --rm -v "$PWD:/src" -v primebrick-nuget-cache:/nuget-cache primebrick-decimal-cs:dev bash scripts/verify-package.sh` |
| gitflow audit | `bun ../primebrick-v3-sdk/tools/gitflow.ts audit` (host — never compiles .NET code) |

## Live PG parity harness (D-W05)

`PgLiveParityTests` compares every operation byte-exact against a real
PostgreSQL 18 — the database is the oracle, never frozen goldens. The tests
are **fail-closed**: without `PBD_PG_CONNECTION` they FAIL with instructions,
never skip silently.

Canonical throwaway oracle (any machine, identical to CI):

```bash
docker network create primebrick-decimal-test 2>/dev/null
docker run -d --name primebrick-decimal-pg --network primebrick-decimal-test   -e POSTGRES_PASSWORD=postgres postgres:18.4
MSYS_NO_PATHCONV=1 docker run --rm --network primebrick-decimal-test   -e PBD_PG_CONNECTION="Host=primebrick-decimal-pg;Username=postgres;Password=postgres;Database=postgres"   -v "$PWD:/src" -v primebrick-nuget-cache:/nuget-cache   primebrick-decimal-cs:dev dotnet test
```

In CI the oracle is a `postgres:18.4` service container on localhost — same
shape, no manual wiring.

## GitFlow

This repository follows GitFlow — canonical text in
`primebrick-v3-sdk/docs/gitflow.md`. Bases are merge-only; work lands on
`feature/*` branches; closing only via `gitflow finish`.

## Package versioning — FIXED versions only (MANDATORY)

All dependency versions in `Directory.Packages.props` MUST be exact — no
ranges, no floating. The SDK pin in `global.json` uses
`rollForward: disable`.

## Further documentation

- `docs/ai/README.md` — AI docs index
