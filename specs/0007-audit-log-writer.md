---
spec: "0007"
name: "audit-log-writer"
status: merged
risk: MEDIUM
source: "NFR-07"
channel: ""
harness_context: "the immutability-first convention"
created: "2026-04-21"
---

# Spec 0007 — Audit-log writer

## Goal
Claim actions append to an in-memory audit trail so who-did-what-when is reconstructable.

## Why
NFR-07 requires audited claim actions; later specs (merge) build on this writer.

## Scope

### In scope
- An append-only audit entry per claim action

### Out of scope
- Durable/queryable audit store (later, with persistence)

## Acceptance Checks
- [ ] An intake appends one audit entry with a timestamp and the action.
- [ ] The audit trail is append-only — no entry is mutated or removed.

## Risk Tier
**Tier:** MEDIUM
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the immutability-first convention.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** none.

## Checking Plan
**Ladder depth:** MEDIUM
**Specifics:** grader + a non-author Checker.

## Decision List
- none
