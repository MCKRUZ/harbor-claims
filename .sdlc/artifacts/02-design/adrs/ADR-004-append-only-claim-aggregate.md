# ADR-004: Model a claim as an append-only aggregate of immutable reports with a stable id

**Status:** Accepted
**Date:** 2026-07-24
**Deciders:** Maya Chen (approver), Harbor Claims pod
**Supersedes:** N/A
**Answers:** AQ-06 · Implements FR-11, BR-05, NFR-13; supports NFR-15

---

## Context

When an in-window policy-present repeat arrives carrying new detail (a call-back adding the other driver's name), that detail must attach to the existing claim **without losing anything** and **without changing the claim id** (FR-11) — while claims and reports remain immutable once written (BR-05, Constitution Principle 5, SOC 2 evidence integrity). The design needs a shape where "add detail" is structurally an append of a new immutable record, never an in-place edit, and where the claim's identity is invariant across appends so idempotency (FR-04) holds. An attempt to mutate a prior record must be a programming error, not a silently-tolerated write.

## Decision

We will model `Claim` as an aggregate root holding a stable `ClaimId`, an immutable `AnchorTimestamp`, an optional `MatchKey`, and an **ordered, immutable** `IReadOnlyList<Report>`. `Report` is an immutable `record` written once. Adding detail produces a **new** `Claim` value with the incoming `Report` appended (`Reports = [...existing, incoming]`) via the store's atomic update (ADR-002); the `ClaimId` and `AnchorTimestamp` are copied unchanged. There is no API — on the aggregate or the store — that edits an existing `Report`. Any code path attempting an in-place report mutation is a programming error that **throws** (not a `Result`), per FR-11 AC-2.

## Rationale

Making the report list an immutable append satisfies BR-05 by construction: there is no setter to misuse, so "corrections are new records" is enforced by the type system rather than by discipline. Keeping `ClaimId` and `AnchorTimestamp` outside the mutable-looking append means the claim's identity and window anchor cannot drift when detail is added — idempotency (FR-04) and window determinism (ADR-003) both depend on that stability. Choosing an ordered list (rather than a set) preserves the exact sequence of reports for history reconstruction (FR-13) and replay (NFR-15). Treating an in-place edit as a *throw* rather than a `Result` is correct because it is a programming error, not an expected intake outcome (Constitution Principle 2 draws that line precisely).

## Alternatives Considered

### Alternative 1: Mutable Claim with an editable "latest detail" field
**Description:** Keep one claim object and overwrite/merge fields as new detail arrives.
**Why rejected:** Directly violates BR-05 and destroys the SOC 2 evidence trail — prior detail is lost and a decision can no longer be replayed. It also makes concurrent appends a lost-update hazard. Non-starter against the immutability principle.

### Alternative 2: Event-sourced claim (append an event stream, fold to state on read)
**Description:** Store a stream of domain events per claim and rebuild claim state by folding events.
**Why rejected:** Achieves append-only immutability but at a cost the problem doesn't justify (event schema, fold logic, snapshotting) — YAGNI at this scale. The immutable-report list is the 80% of event sourcing we need (append-only, ordered, replayable) without the folding machinery. The audit store (ADR-005) already provides the decision-level replay log.

## Consequences

**Positive:**
- Immutability holds by construction (BR-05); no setter exists to misuse.
- Claim id and anchor are stable across appends — idempotency (FR-04) and window (ADR-003) are unaffected by adding detail.
- Ordered report list reconstructs full history (FR-13) and supports replay (NFR-15).
- Small, side-effect-free aggregate keeps files/functions within NFR-13 limits.

**Negative / Trade-offs:**
- Each append allocates a new `Claim` value (new list). At ~0.2 req/s this is negligible; it would matter only at a scale v1 does not target.
- Reads return the whole report list; a claim with many reports returns them all (bounded in practice — a handful of reports per claim).

**Risks:**
- A future contributor could add a mutating helper "for convenience." Mitigation: `Report` and `Claim` are `record`/`init`-only with `IReadOnlyList` surfaces; the in-place-edit path is covered by a test asserting it throws (FR-11 AC-2), which fails if mutability is introduced.

## Implementation Notes

`Claim` and `Report` live in `Harbor.Claims.Domain`. Append is performed by `InMemoryClaimStore` via `ConcurrentDictionary.AddOrUpdate` with an update delegate that returns `claim with { Reports = [...claim.Reports, report] }`. History reads (FR-13) come from the audit store (ADR-005), not by mutating claims.

## Review Trigger

Revisit if per-claim report volume ever grows large enough that returning the full list on read is costly, or if a durable store makes event sourcing genuinely cheaper than immutable snapshots.
