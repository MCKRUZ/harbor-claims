---
spec: "0005"
name: "loss-type-catalog"
status: merged
risk: LOW
source: "REQ-021"
channel: ""
harness_context: "the intake validation added in 0004"
created: "2026-04-20"
---

# Spec 0005 — Loss-type catalog

## Goal
Intake accepts only a `LossType` from Harbor's known catalog (Water, Fire, Wind, Theft, Liability, Other).

## Why
A free-text loss type fractures reporting and triage.

## Scope

### In scope
- A `LossType` allow-list checked at intake

### Out of scope
- Sub-typing / peril codes (later)

## Acceptance Checks
- [ ] A `LossType` outside the catalog returns `400`.
- [ ] Each catalog value is accepted.

## Risk Tier
**Tier:** LOW
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the intake validation added in 0004.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** none.

## Checking Plan
**Ladder depth:** LOW
**Specifics:** grader advisory + a light human look.

## Decision List
- none
