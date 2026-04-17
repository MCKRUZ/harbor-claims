---
spec: "0003"
name: "liveness-probe"
status: merged
risk: LOW
source: "NFR-02"
channel: ""
harness_context: "the minimal-API endpoint style"
created: "2026-04-17"
---

# Spec 0003 — Liveness probe

## Goal
`GET /health` returns `200` so the dev deploy can smoke-check the service is serving.

## Why
The deploy-dev rail needs a cheap liveness signal after it promotes an artifact.

## Scope

### In scope
- `GET /health`

### Out of scope
- Deep dependency health (readiness) — not now

## Acceptance Checks
- [ ] `GET /health` returns `200` with a small JSON body.
- [ ] The endpoint requires no auth and touches no store.

## Risk Tier
**Tier:** LOW
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the minimal-API endpoint style.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** none.

## Checking Plan
**Ladder depth:** LOW
**Specifics:** grader advisory + a light human look.

## Decision List
- none
