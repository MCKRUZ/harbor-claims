---
spec: "0010"
name: "intake-rate-limiting"
status: merged
risk: MEDIUM
source: "NFR-11"
channel: ""
harness_context: "the built-in rate-limiting middleware"
created: "2026-04-24"
---

# Spec 0010 — Intake rate limiting

## Goal
`POST /claims` is rate-limited per caller so a runaway integration can't flood intake.

## Why
A storm-week surge or a broken upstream must not take intake down.

## Scope

### In scope
- A fixed-window limiter on the intake endpoint

### Out of scope
- Per-tenant quotas / billing (out of scope)

## Acceptance Checks
- [ ] Requests over the window limit receive `429`.
- [ ] Requests under the limit are unaffected (`201`).

## Risk Tier
**Tier:** MEDIUM
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the built-in rate-limiting middleware.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** none.

## Checking Plan
**Ladder depth:** MEDIUM
**Specifics:** grader + a non-author Checker.

## Decision List
- none
