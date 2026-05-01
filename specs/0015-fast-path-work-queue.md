---
spec: "0015"
name: "fast-path-work-queue"
status: merged
risk: MEDIUM
source: "D-09"
channel: ""
harness_context: "the status machine (0008) and assignment (0009)"
created: "2026-05-01"
---

# Spec 0015 — Fast-path work queue (simple claims)

## Goal
Claims that match the 'simple' profile route to a fast-path queue so they clear without full adjuster review.

## Why
D-09: ~61% of claims are simple; routing them to a fast path is the biggest lead-time lever.

## Scope

### In scope
- A rule that flags a claim 'simple' and routes it to the fast-path queue

### Out of scope
- The simple-profile rule tuning (owned by the data team; this ships the mechanism)

## Acceptance Checks
- [ ] A claim matching the simple profile is enqueued on the fast path.
- [ ] A claim missing any simple criterion routes to the standard queue.
- [ ] Routing is recorded in the claim's audit trail.

## Risk Tier
**Tier:** MEDIUM
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the status machine (0008) and assignment (0009).
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** none.

## Checking Plan
**Ladder depth:** MEDIUM
**Specifics:** grader + a non-author Checker.

## Decision List
- none
