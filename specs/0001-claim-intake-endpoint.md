---
spec: "0001"
name: "claim-intake-endpoint"
status: merged
risk: HIGH
source: "REQ-012"
channel: ""
harness_context: "the minimal-API endpoint style"
created: "2026-04-16"
---

# Spec 0001 — Claim intake endpoint (FNOL)

## Goal
`POST /claims` accepts a first notice of loss and opens a claim, returning it with a new `Id`.

## Why
Every downstream capability needs a claim of record; intake is the front door.

## Scope

### In scope
- `POST /claims` in `src/HarborClaims.Api`
- the `FnolReport` request record
- the `Claim` record + in-memory `ClaimsStore`

### Out of scope
- Persistence to a real store
- duplicate detection (its own spec, later)

## Acceptance Checks
- [ ] `POST /claims` with a valid FNOL returns `201 Created` and a claim with a non-empty `Id`.
- [ ] The created claim echoes the reported `PolicyNumber`, `LossDate`, `LossType`, and `Description`.

## Risk Tier
**Tier:** HIGH
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the minimal-API endpoint style.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** the claim schema (additive only).

## Checking Plan
**Ladder depth:** HIGH
**Specifics:** grader + a non-author Checker; this is a public API contract, so tight review.

## Decision List
- none
