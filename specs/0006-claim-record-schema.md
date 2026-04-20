---
spec: "0006"
name: "claim-record-schema"
status: merged
risk: HIGH
source: "ADR-002"
channel: ""
harness_context: "the immutability-first convention"
created: "2026-04-20"
---

# Spec 0006 — Claim record shape v1

## Goal
The `Claim` record carries the fields every later capability reads: id, policy, loss date, type, description, received-at.

## Why
The claim shape is read by intake, fetch, audit, and merge — changing it later is expensive, so v1 is deliberate.

## Scope

### In scope
- The `Claim` record fields and their types

### Out of scope
- Persisted/migrated schema (there is no DB yet)

## Acceptance Checks
- [ ] `Claim` exposes `Id`, `PolicyNumber`, `LossDate`, `LossType`, `Description`, `ReceivedAt`.
- [ ] `Claim` is an immutable `record`; consumers re-create rather than mutate.

## Risk Tier
**Tier:** HIGH
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the immutability-first convention.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** the claim schema itself (this spec owns it).

## Checking Plan
**Ladder depth:** HIGH
**Specifics:** grader + correctness + a non-author Checker; schema is hard to undo.

## Decision List
- none
