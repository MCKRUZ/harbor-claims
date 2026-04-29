---
spec: "0014"
name: "adjuster-worklist-filtering"
status: merged
risk: LOW
source: "REQ-055"
channel: ""
harness_context: "the `ClaimsStore` read path"
created: "2026-04-29"
---

# Spec 0014 — Adjuster worklist filtering

## Goal
An adjuster can list their assigned claims filtered by status.

## Why
Adjusters need to see their own open work without scanning everything.

## Scope

### In scope
- `GET /claims?assignee=&status=` returning the caller's matching claims

### Out of scope
- Sorting / pagination beyond a simple cap (later)

## Acceptance Checks
- [ ] Filtering by assignee returns only that adjuster's claims.
- [ ] Combining assignee and status narrows correctly; an empty match returns `200` with `[]`.

## Risk Tier
**Tier:** LOW
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the `ClaimsStore` read path.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** none.

## Checking Plan
**Ladder depth:** LOW
**Specifics:** grader advisory + a light human look.

## Decision List
- none
