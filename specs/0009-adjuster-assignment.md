---
spec: "0009"
name: "adjuster-assignment"
status: merged
risk: MEDIUM
source: "REQ-034"
channel: ""
harness_context: "the `ClaimsService` -> `ClaimsStore` seam"
created: "2026-04-23"
---

# Spec 0009 — Adjuster assignment

## Goal
A claim can be assigned to an adjuster and the assignment is read back on the claim.

## Why
Work can't flow to people without an owner on each claim.

## Scope

### In scope
- Assigning an adjuster id to a claim; reading it back

### Out of scope
- Workload balancing / auto-assignment (later; see 0014)

## Acceptance Checks
- [ ] Assigning an adjuster to a claim persists on that claim in the store.
- [ ] Assigning to an unknown claim returns `404`.

## Risk Tier
**Tier:** MEDIUM
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the `ClaimsService` -> `ClaimsStore` seam.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** none.

## Checking Plan
**Ladder depth:** MEDIUM
**Specifics:** grader + a non-author Checker.

## Decision List
- none
