---
spec: "0008"
name: "claim-status-transitions"
status: merged
risk: MEDIUM
source: "REQ-030"
channel: ""
harness_context: "the immutability-first convention (new state object per transition)"
created: "2026-04-22"
---

# Spec 0008 — Claim status transitions

## Goal
A claim moves through Open -> UnderReview -> Decided with only legal transitions allowed.

## Why
Adjusters and reporting need a claim's stage; illegal jumps corrupt the pipeline.

## Scope

### In scope
- A `ClaimStatus` and the legal transition set

### Out of scope
- Sub-statuses / SLA timers (later)

## Acceptance Checks
- [ ] A legal transition (Open -> UnderReview) succeeds.
- [ ] An illegal transition (Open -> Decided) returns `409`.

## Risk Tier
**Tier:** MEDIUM
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the immutability-first convention (new state object per transition).
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** none.

## Checking Plan
**Ladder depth:** MEDIUM
**Specifics:** grader + a non-author Checker.

## Decision List
- none
