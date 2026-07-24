# ADR-008: Leave an extension seam for deferred late-policy reconciliation without a v1 match-path change

**Status:** Accepted
**Date:** 2026-07-24
**Deciders:** Maya Chen (approver), Harbor Claims pod; **Priya Nadler (deferral sign-off pending — R-07)**
**Supersedes:** N/A
**Answers:** AQ-07 · Implements FR-15 (out of v1 scope); preserves BR-01, BR-02

---

## Context

Reconciling a later-arriving policy number onto a claim first reported without one (FR-15, Q-06) is **out of v1 scope**: retroactive matching reintroduces over-merge risk on the most dangerous path (no-policy, R-01/R-03), and the safe design of it is a project of its own. But the handoff is explicit — the deferral must not be a dead end (Q-06). v1 must leave a seam so v2 can add reconciliation **without reworking the v1 match path** (ADR-001/002) and **without ever violating BR-02** (no-policy reports never merge into each other) or BR-01 (safety outranks completeness). There is also a live risk (R-07) that the client assumed reconciliation ships in v1; the deferral must be confirmed on record with Priya Nadler before Design closes.

## Decision

We will **not implement reconciliation in v1**, and will leave a narrow, inert seam: (1) the no-policy advisory (ADR-006) already records `possibleDuplicateCandidates` on the audit trail, which is the data a future reconciliation would consult — v1 produces it, v2 consumes it; (2) a Domain port `IReconciliationHook` is defined but has **no v1 registration** (the composition root binds a no-op), so no v1 code path can invoke reconciliation; (3) `ruleVersion`/`specId` on every audit record (ADR-005) let a v2 reconciliation identify exactly which decisions were made under the v1 rule. v2 reconciliation, when built, will operate as a **separate, human-gated** decision that creates *links/annotations* between claims rather than mutating any v1 claim id — the v1 append-only aggregate (ADR-004) and match index (ADR-001) are untouched. The FR-15 deferral is carried to `phase3-handoff.md` as an accepted deferral **pending Priya Nadler's on-record confirmation (R-07)**.

## Rationale

The cheapest correct seam is *data plus a no-op port*: v1 already emits the candidate signal and the rule-version stamp reconciliation needs, so v2 can be built as a consumer of existing audit data without retrofitting v1 to produce anything new. Defining the port now (bound to a no-op) fixes the shape of the extension point so v2 slots in at the composition root rather than editing the intake path — and because it is unregistered/no-op, it cannot weaken any v1 invariant. Insisting that reconciliation, when built, *links* rather than *merges* keeps BR-01/BR-02 intact: even a wrong reconciliation produces a reviewable link, never a destroyed claim. Deferring the actual logic honors YAGNI (v1 doesn't need it) while the seam honors the handoff's "not a dead end" constraint.

## Alternatives Considered

### Alternative 1: Implement reconciliation now (retroactively attach a late policy number and re-match)
**Description:** When a policy number later arrives for a policy-less claim, re-run matching and merge into any matching policy-present claim.
**Why rejected:** Out of scope (FR-15, P3) and it reintroduces the highest over-merge risk (R-01/R-03) on the most dangerous path — a retroactive merge is exactly the BR-02 violation the no-policy design exists to prevent. Not worth the safety risk for a P3 feature in v1.

### Alternative 2: Leave no seam (add it fully in v2 when needed)
**Description:** Ship v1 with no reconciliation affordance and design the whole thing in v2, changing v1 code then.
**Why rejected:** Makes the deferral a dead end (contradicts Q-06) — v2 would have to retrofit v1 to emit candidate data and rule versions, touching the safety-critical match path under future pressure. Emitting the data now (near-zero cost, already done by ADR-006/005) removes that future rework.

## Consequences

**Positive:**
- v2 reconciliation can be built as a consumer of already-recorded audit data — no v1 match-path change (satisfies Q-06 / AQ-07).
- The seam is inert in v1 (no-op port, no registration), so it cannot weaken BR-01/BR-02 or add v1 surface area.
- Reconciliation is pre-constrained to *link, not merge*, preserving the safety invariants even in v2.

**Negative / Trade-offs:**
- v1 carries a defined-but-unused port and continuously emits candidate data that nothing consumes yet — a small amount of "for the future" structure. Justified because it is the exact data a future consumer needs and costs effectively nothing (ADR-006 already produces it).
- The real reconciliation design is deferred, so its hardest safety questions are unanswered until v2 — acceptable because v1 does not need them and answering them now would be speculative.

**Risks:**
- **R-07:** the client may assume reconciliation is in v1. Mitigation: the deferral is documented here and in `phase3-handoff.md` as an accepted deferral, and must be **confirmed on record with Priya Nadler before Design closes** — this ADR stays `Accepted` with the deferral, but the sign-off is a hard gate item, not an assumption.
- A future reconciliation could be tempted to merge rather than link. Mitigation: this ADR fixes "link, not merge" as the constraint the v2 design must inherit; BR-01/BR-02 remain non-waivable.

## Implementation Notes

`IReconciliationHook` in `Harbor.Claims.Domain.Interfaces` with a `NoOpReconciliationHook` bound at the composition root in v1. No intake path calls it. The audit fields (`possibleDuplicateCandidates`, `ruleVersion`, `specId`) that a future reconciliation consumes are already emitted per ADR-005/ADR-006. No other v1 code references the hook.

## Review Trigger

Revisit when late-policy reconciliation (FR-15) is prioritized for a version — at which point a dedicated ADR designs the human-gated linking workflow — or immediately if Priya Nadler does **not** confirm the v1 deferral (R-07), which would reopen scope.
