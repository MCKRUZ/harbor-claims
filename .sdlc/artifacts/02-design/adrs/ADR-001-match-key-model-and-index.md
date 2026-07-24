# ADR-001: Model the match key as an immutable value object and index it for O(1) lookup

**Status:** Accepted
**Date:** 2026-07-24
**Deciders:** Maya Chen (Pod Lead, approver), Harbor Claims pod; Priya Nadler notified (affects matching rule)
**Supersedes:** N/A
**Answers:** AQ-01 · Implements FR-06, BR-04, NFR-08, NFR-15

---

## Context

"Same loss" for a policy-present report is defined (BR-04, FR-06) as exactly: policy number + loss date (calendar) + normalized loss location + loss type. Reporter and insured identity do **not** participate. The store must find an in-window prior claim for an incoming report deterministically and in effectively O(1) (NFR-08 keeps the working set small, but matching sits inside a live call flow, NFR-01). Two things must be true at once: (a) the key's structural equality is stable and hashable so it can index a dictionary, and (b) location normalization is applied **identically** on write and on lookup — a normalization that diverged between the two paths would silently split true duplicates or, worse, is a route to over-merge. The normalized form must also be recorded so a decision is replayable (NFR-15).

## Decision

We will model the match key as an immutable C# `record` value object, `MatchKey`, whose components are `PolicyNumber` (string), `LossDate` (`DateOnly`), `NormalizedLocation` (string), and `LossType` (enum). Its record-generated structural equality and hash code are the dictionary key. Location normalization is a single pure function, `LossLocation.Normalize`, called in exactly one place on both the write path and the lookup path (never duplicated), and the normalized string it produces is stored on the report and recorded on the audit record. No-policy reports do not produce a `MatchKey` (see ADR-006).

## Rationale

A value object with structural equality gives us a correct, allocation-cheap dictionary key for free — the compiler generates equality/hash over all four components, so a difference in any component is a different key and cannot match (this is exactly BR-01's "any key-component difference blocks the merge"). Centralizing normalization in one pure function is the only way to guarantee write/lookup symmetry; the alternative (normalizing at call sites) is where an asymmetry bug would hide. Recording the normalized form makes the decision replayable from the audit record (NFR-15) and reviewable by an auditor.

## Alternatives Considered

### Alternative 1: Composite string key ("policy|date|location|type")
**Description:** Concatenate the four components into a single delimited string and use that as the dictionary key.
**Why rejected:** Fragile — delimiter collisions (a location containing the delimiter) can conflate distinct keys, an over-merge vector on the safety-critical path. It also loses the typed components needed on the audit record, and equality semantics become string-formatting-dependent rather than value-semantic.

### Alternative 2: Linear scan over open-window claims with an equality predicate
**Description:** Keep no index; on each intake, scan the open-window claim set comparing the four components.
**Why rejected:** O(n) per intake. Even at the small NFR-08 working set (~750 claims) it needlessly spends the NFR-01 latency budget, and it invites subtle predicate/normalization drift because comparison logic lives outside a single typed key. An index is simpler to reason about and to prove correct.

## Consequences

**Positive:**
- Structural equality makes "any component differs ⇒ no match" true by construction (BR-01, FR-08).
- Single normalization function guarantees write/lookup symmetry; the normalized form is recorded for replay (NFR-15) and audit review.
- O(1) dictionary lookup keeps intake inside the live-call latency budget (NFR-01).
- Typed components flow straight onto the audit record's `matchKeyComponents`.

**Negative / Trade-offs:**
- Location normalization rules become a correctness surface of their own — every normalization rule needs its own test (offset by making it a small pure function, NFR-12).
- Changing the key definition later is a breaking, auditable change (mitigated by `ruleVersion` on the audit record).

**Risks:**
- An under-specified normalization rule could either split a true duplicate (recoverable) or, if too aggressive, collapse two locations (over-merge — high severity). Mitigation: normalization is conservative (trim/case-fold/whitespace-collapse; structured compare on postal+street) and covered by the adversarial safety corpus (R-01) at 100%.

## Implementation Notes

`MatchKey` lives in `Harbor.Claims.Domain`. `LossLocation.Normalize` is the sole normalizer, called by both the store's lookup and the report's construction. The dictionary is `IReadOnlyDictionary<MatchKey, Claim>` on the read surface; the concrete `ConcurrentDictionary<MatchKey, Claim>` lives in `InMemoryClaimStore` (ADR-007) and is the atomic compare-and-insert target (ADR-002).

## Review Trigger

Revisit if the business redefines "same loss" (new key component or a change to normalization), or if a durable store (ADR-007) needs the key projected to a persisted index column.
