---
spec: "0002"
name: "fetch-claim-by-id"
status: merged
risk: LOW
source: "REQ-013"
channel: ""
harness_context: "the `ClaimsStore` read path"
created: "2026-04-16"
---

# Spec 0002 — Fetch a claim by id

## Goal
`GET /claims/{id}` returns a claim on file, or `404` when the id is unknown.

## Why
Adjusters and callers need to read a claim back after intake.

## Scope

### In scope
- `GET /claims/{id:guid}`

### Out of scope
- Listing/searching claims (later)

## Acceptance Checks
- [ ] `GET /claims/{id}` for a known claim returns `200` with that claim.
- [ ] `GET /claims/{id}` for an unknown id returns `404`.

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
