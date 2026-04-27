---
spec: "0011"
name: "claim-notes"
status: merged
risk: LOW
source: "REQ-038"
channel: ""
harness_context: "the append-only writer from 0007"
created: "2026-04-27"
---

# Spec 0011 — Claim notes

## Goal
An adjuster can attach a free-text note to a claim; notes are read back in order.

## Why
Adjusters need a lightweight running record on a claim.

## Scope

### In scope
- Adding a note to a claim; reading notes in append order

### Out of scope
- Rich text / attachments (see 0012)

## Acceptance Checks
- [ ] A note added to a claim is returned in order on read.
- [ ] Adding a note to an unknown claim returns `404`.

## Risk Tier
**Tier:** LOW
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the append-only writer from 0007.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** none.

## Checking Plan
**Ladder depth:** LOW
**Specifics:** grader advisory + a light human look.

## Decision List
- none
