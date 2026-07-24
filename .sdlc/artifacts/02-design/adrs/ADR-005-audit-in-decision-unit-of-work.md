# ADR-005: Write the audit record in the decision's unit of work; no decision commits without it

**Status:** Accepted
**Date:** 2026-07-24
**Deciders:** Maya Chen (approver), Harbor Claims pod; Priya Nadler (audit-field authority, Q-07)
**Supersedes:** N/A
**Answers:** AQ-04 · Implements FR-12, FR-13, BR-06, NFR-14; mitigates R-06

---

## Context

Harbor Mutual is SOC 2 in scope; inconsistent duplicate-closure trails drew two audit exceptions (FR-12 source). BR-06 is non-waivable: no intake decision — `Created`, `MatchedExisting`, or `Rejected` — may occur without its audit record written in the **same unit of work**. Fire-and-forget logging is therefore closed (NFR-14): a decision that committed while its audit write was still in flight (or failed) would be exactly the un-evidenced decision the auditor rejected. The record must also be queryable by claim id (reconstruct history, FR-13) and by report id (trace one report, FR-13), and it must carry a fixed field set adequate for the auditor (Q-07, signed off by Priya Nadler) so R-06 (missing field) is closed.

## Decision

We will treat the audit write as part of the decision's atomic unit of work: `IntakeService`, after the store resolves the decision (create/append/reject), constructs the immutable `AuditRecord` and commits it through `IAuditStore.Append` **before** returning success. If the audit append fails, the intake returns a `Result` failure (`/problems/audit-unavailable`, 503) and the decision is **not** surfaced as committed — the caller may safely retry (BR-06). The audit store is append-only and maintains two indexes — by `claimId` and by `reportId` — so FR-13 reads are direct lookups. The record carries the fixed field set from `requirements.md` (Q-07), including `ruleVersion` and `specId` for traceability and replay (NFR-15). Rejections (FR-02) write a `Rejected` audit record on the same path.

## Rationale

Binding audit to the decision's unit of work is the only shape that makes BR-06 true rather than merely intended — the decision and its evidence succeed or fail together, so there is no window in which a committed decision lacks a record. Ordering it after the store's atomic resolve (ADR-002) but before returning success means the winning claim is known (so `claimId` is real) while the caller has not yet been told the decision "happened." Making the audit store append-only with by-claim and by-report indexes turns FR-13 history reconstruction into O(1) lookups instead of a scan, and keeps the store's contract symmetrical with the immutable claim aggregate (ADR-004). A fixed, signed-off field set is what actually closes R-06 — an open-ended record would leave the "auditor wanted one more field" risk live.

## Alternatives Considered

### Alternative 1: Fire-and-forget async logging to App Insights only
**Description:** Emit the audit event asynchronously to telemetry and let the decision commit immediately.
**Why rejected:** Violates BR-06 and NFR-14 — a decision could commit while its audit event is dropped (telemetry sampling, transient failure), recreating the SOC 2 exception. Telemetry is a *sink*, not the system of record; the audit store is the system of record and must be transactional with the decision.

### Alternative 2: Periodic batch reconciliation (write decisions now, backfill audit later)
**Description:** Commit decisions to the claim store and reconcile an audit log on a schedule.
**Why rejected:** Leaves a window where a decision exists without evidence — precisely what the auditor flagged. It also complicates replay and introduces a reconciliation failure mode. The atomic same-unit-of-work write removes the window entirely.

## Consequences

**Positive:**
- BR-06 holds by construction: no committed decision without its record (NFR-14).
- FR-13 history reconstruction is a direct by-claim lookup; single-report trace is a by-report lookup.
- Fixed, signed-off field set closes R-06; `ruleVersion`/`specId` make decisions replayable (NFR-15).
- Rejections are audited on the same path — no un-logged rejections (Constitution Principle 4).

**Negative / Trade-offs:**
- Audit availability becomes part of intake availability: if the audit store cannot accept a write, intake returns 503 and cannot complete. This is the intended safety posture (better to fail closed than lose evidence) but must be visible in the availability story (NFR-11 fallback).
- In v1 both stores are in-memory in one process, so the "unit of work" is a coordinated in-process commit, not a distributed transaction. A durable/split store later must preserve the same atomicity (called out in ADR-007's seam).

**Risks:**
- A split store in v2 could reintroduce a partial-commit window (claim written, audit not). Mitigation: ADR-007 requires the durable seam to expose a transaction spanning both writes, or an outbox; the invariant test (no committed decision lacks a record, NFR-14) guards it.

## Implementation Notes

`IAuditStore` (Domain port) with `Append`, `GetByClaimId`, `GetByReportId`. `InMemoryAuditStore` (Infrastructure) is an append-only list plus two `ConcurrentDictionary` indexes. `IntakeService` composes the record from the decision, the match-key components (ADR-001), the window facts (ADR-003), and the advisory candidates (ADR-006). A structured App Insights event is emitted **in addition** (not instead), per NFR-14.

## Review Trigger

Revisit when a durable or out-of-process audit store is introduced (must preserve same-unit-of-work atomicity), or if the auditor requests fields beyond the Q-07 set (escalates to Priya Nadler / compliance backstop).
