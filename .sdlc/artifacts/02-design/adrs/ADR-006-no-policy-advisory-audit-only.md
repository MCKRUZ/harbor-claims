# ADR-006: Keep the no-policy "possible duplicate" advisory audit-only and structurally outside the match path

**Status:** Accepted
**Date:** 2026-07-24
**Deciders:** Maya Chen (approver), Harbor Claims pod; Priya Nadler notified (safety-critical path)
**Supersedes:** N/A
**Answers:** AQ-05 · Implements FR-09, FR-10, BR-01, BR-02; mitigates R-01, R-03

---

## Context

About 28% of FNOLs arrive with no policy number — the most dangerous path, where no safe match key exists (R-03). BR-02 is non-waivable: two policy-less reports are never merged into each other. Yet adjusters still want a hint when a policy-less report *looks* like an existing claim (FR-10, D3 efficiency). The design must give that hint **without any possibility** that it influences the returned claim id — an advisory that could feed back into matching would reintroduce the exact over-merge risk (R-01) BR-02 exists to eliminate. The requirement (FR-10) is explicit: the advisory is audit-only, non-binding, and a failure to compute it must degrade to an empty list, never block intake.

## Decision

We will make the no-policy path **create a claim first, unconditionally**, and only then compute a `possibleDuplicateCandidates` list (claim ids sharing soft signals: loss date + normalized location) that is written **only** to the audit record. The match index is **never consulted** on the no-policy path — a report with no `policyNumber` produces no `MatchKey` (ADR-001) and never reaches `FindOrCreate`'s matching branch; it goes straight to create. The advisory computation runs after the `claimId` is already fixed, takes the claim id as an input it cannot change, and its result flows to exactly one field (`possibleDuplicateCandidates`) on the audit record. If the advisory computation throws or times out, it is caught, logged, and degraded to an empty list; intake proceeds (FR-10 error spec).

## Rationale

Sequencing — claim id fixed *before* the advisory runs — makes it structurally impossible for the advisory to alter the id: there is no code path where the candidate list is an input to the claim-id decision, because the decision already happened. Not producing a match key for no-policy reports means the index lookup that could merge them simply does not exist on that path (BR-02 enforced by absence, not by a guard that could be edited). Isolating the advisory's only output to an audit field means the worst a bug in it can do is produce wrong *hints* for a human reviewer — never a wrong claim id. Degrading to empty-on-failure keeps the safety-critical intake independent of a best-effort convenience feature (R-03 is accepted: no-policy always creates a separate claim).

## Alternatives Considered

### Alternative 1: Soft-match the no-policy path (merge on loss date + location similarity)
**Description:** Use the soft signals to actually merge policy-less reports when similarity is high enough.
**Why rejected:** Directly violates BR-02 and is the single highest over-merge risk (R-01, R-03) — the no-policy path has too little signal to ever merge safely. The soft signals are exactly strong enough to *suggest* to a human and nowhere near strong enough to *decide*.

### Alternative 2: Return candidates in the API response for the caller to act on
**Description:** Surface `possibleDuplicateCandidates` on the `IntakeResult` so the channel front-end can prompt.
**Why rejected:** Puts the advisory on the request/response hot path, tempting a future caller (or a well-meaning UI) to auto-merge on it — the same over-merge vector one step removed. Keeping it audit-only means only an adjuster reviewing the record ever sees it, with no automated action possible. (If the business later wants it surfaced for human review, that is a deliberate, separately-reviewed change — not a v1 default.)

## Consequences

**Positive:**
- BR-02 holds structurally: no-policy reports never enter the match path, so they cannot merge (R-01/R-03 mitigated by construction).
- Adjusters get a review hint (FR-10, D3) with zero risk to the claim id.
- The advisory is best-effort and cannot block intake — a failure degrades to empty, never a rejected claim.

**Negative / Trade-offs:**
- The hint lives only in the audit record, so realizing its value requires an adjuster (or a downstream review tool) to read audit history — there is no push notification in v1. Accepted: FR-10 is P1 advisory, not an automated workflow.
- Computing candidates scans the soft-signal set (loss date + location). Bounded by the working set (NFR-08) and off the latency-critical decision (it runs after the id is fixed).

**Risks:**
- A future change could wire the candidate list back into a decision. Mitigation: the advisory function takes the (already-fixed) `claimId` as input and returns only an audit field; a test asserts two policy-less reports with identical soft signals still return distinct claim ids (EP-09 AC-2, FR-09 fail-able test).

## Implementation Notes

`PossibleDuplicateAdvisory` in Domain: `(fixedClaimId, lossDate, normalizedLocation, openWorkingSet) → IReadOnlyList<ClaimId>`. Called by `IntakeService` after `FindOrCreate` returns a created claim on the no-policy branch, wrapped in a try/catch that degrades to empty. Result written only to `AuditRecord.possibleDuplicateCandidates` (ADR-005).

## Review Trigger

Revisit if the business decides to surface candidates for an explicit human-review workflow (a new, separately-reviewed feature), or if late-policy reconciliation (ADR-008) reuses the soft-signal set.
