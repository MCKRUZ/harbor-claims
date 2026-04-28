---
spec: "0013"
name: "coverage-decision-recording"
status: merged
risk: MEDIUM
source: "REQ-052"
channel: ""
harness_context: "the status machine from 0008"
created: "2026-04-28"
---

# Spec 0013 — Coverage-decision recording

## Goal
An adjuster records a coverage decision (covered / denied / partial) that moves the claim to Decided.

## Why
The outcome clock the client steers on stops when a decision is recorded.

## Scope

### In scope
- Recording a decision + reason; transitioning to Decided

### Out of scope
- Payment / disbursement (out of scope)

## Acceptance Checks
- [ ] Recording a decision transitions the claim to `Decided` and stores the reason.
- [ ] Recording a decision on a claim not `UnderReview` returns `409`.

## Risk Tier
**Tier:** MEDIUM
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the status machine from 0008.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** none.

## Checking Plan
**Ladder depth:** MEDIUM
**Specifics:** grader + a non-author Checker.

## Decision List
- none
