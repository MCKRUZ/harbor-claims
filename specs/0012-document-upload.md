---
spec: "0012"
name: "document-upload"
status: in-flight
risk: HIGH
source: "REQ-041"
channel: ""
harness_context: "the audit-log writer from 0007"
created: "2026-04-27"
---

# Spec 0012 — Document upload for a claim

## Goal
A claimant document (photo, PDF) can be attached to a claim and is recorded in the audit trail.

## Why
Claims need supporting evidence; documents carry PII and must be handled on the data path with care.

## Scope

### In scope
- Accepting an uploaded document reference against a claim; auditing it

### Out of scope
- Virus scanning / storage backend (infra, separate spec)
- OCR/extraction

## Acceptance Checks
- [ ] A document reference attached to a claim appears in that claim's audit trail with a timestamp.
- [ ] An upload to an unknown claim returns `404`; an unsupported type returns `400`.

## Risk Tier
**Tier:** HIGH
**Why this tier:** Default per the risk-tier map for this kind of change; confirmed by the Pod Lead at triage.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/**` and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the audit-log writer from 0007.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** the claim schema; the data path (PII) — security-reviewed.

## Checking Plan
**Ladder depth:** HIGH
**Specifics:** Full ladder: grader + correctness + security pass + named sign-off (in the security queue now).

## Decision List
- Retention window for documents — routed to Luis.
