# syntax=docker/dockerfile:1
# PrimeBrick.Decimal — ONE multi-stage Dockerfile (dev-container doctrine,
# W21 ratified 2026-12-15 in arch-polyglot-python-microservices.md §13.53):
# the `runtime` baseline IS the production toolchain exactly — the pinned
# .NET SDK that CI and `dotnet pack` use. `dev` is a purely additive layer
# activated at docker level (--target dev), never project files.
# Smart App Control is bypassed by architecture: the container world simply
# has no SAC — it is never disabled or weakened on the host.

# ── runtime — production baseline toolchain (pinned exact) ──────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0.404-noble AS runtime
WORKDIR /src

# ── dev — additive layer: dev-loop conveniences only ────────────────────────
# git already ships in the SDK image (2.43.0 verified 2026-12-16) — nothing
# to install. What dev adds: the canonical shared nuget cache path, so every
# dev-loop run reuses one named volume instead of re-downloading the world.
FROM runtime AS dev
ENV NUGET_PACKAGES=/nuget-cache
# unzip — the package-verification script inspects .nupkg archives byte-level
# (D-W07). Additive tooling, never a runtime concern.
RUN apt-get update && apt-get install -y --no-install-recommends unzip     && rm -rf /var/lib/apt/lists/*
