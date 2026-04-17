---
spec: "0004"
name: "fnol-field-validation"
status: merged
risk: MEDIUM
source: "REQ-018"
channel: ""
harness_context: "boundary validation at the endpoint"
created: "2026-04-17"
---

# Spec 0004 — FNOL field validation

## Goal
Intake rejects a malformed FNOL with `400` and a field-level reason instead of opening a junk claim.

## Why
Bad reports at intake become bad claims that cost adjuster time downstream.

## Scope

### In scope
- Validation of `FnolReport` (required `PolicyNumber`, a plausible `LossDate`, a known `LossType`)

### Out of scope
- Cross-field business rules beyond field presence/format

## Acceptance Checks
- [ ] A `POST /claims` missing `PolicyNumber` returns `400` naming the field.
- [ ] A `LossDate` in the future returns `400`.
- [ ] A valid report still returns `201`.

## Risk Tier
**Tier:** MEDIUM
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** boundary validation at the endpoint.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** none.

## Checking Plan
**Ladder depth:** MEDIUM
**Specifics:** grader + a non-author Checker.

## Decision List
- none
