# ADR-002: Guarantee idempotency under concurrency with a per-match-key atomic compare-and-insert

**Status:** Accepted
**Date:** 2026-07-24
**Deciders:** Maya Chen (approver), Harbor Claims pod; Priya Nadler notified (affects matching rule)
**Supersedes:** N/A
**Answers:** AQ-02 · Implements NFR-09, FR-04, BR-01; mitigates R-08

---

## Context

This is the single hardest design constraint (Phase 2 handoff). Two identical reports for the same loss can arrive simultaneously (a policyholder and their agent, or a double-clicked web submit). NFR-09 requires that exactly one claim is created for a match key in window, and all concurrent callers receive that one id. The obvious "check the index, and if nothing matches create a claim" is a read-then-write race: two threads both read "no match" and both create a claim — a duplicate. Over-merging is worse than a duplicate (BR-01), but a leaked duplicate under concurrency still violates the project's reason for existing (Constitution Principle 1) and is exactly the failure R-08 warns about. The synchronization must make the find-or-create step atomic per match key without serializing all intake through one lock (which would waste the NFR-01 latency budget).

## Decision

We will make find-or-create a single **atomic compare-and-insert** keyed on the `MatchKey`, implemented with `ConcurrentDictionary<MatchKey, Claim>.GetOrAdd(key, factory)` in `InMemoryClaimStore`. The store exposes `FindOrCreate(matchKey, incomingReport, anchorClock)`: it atomically returns the existing claim if the key is present and in window, otherwise it creates and inserts a new claim in the same atomic operation. The pure `MatchDecision` (ADR-001, ADR-003) runs inside this atomic section against the resolved candidate so that the window check and the create/append choice cannot interleave with a competing insert. No global lock is taken; synchronization is per-key and lock-free on the common path.

## Rationale

`GetOrAdd` gives us exactly the compare-and-insert atomicity the invariant needs, per key, without serializing unrelated intakes. It is lock-free on the fast path and the .NET runtime guarantees the factory result is resolved to a single stored value per key even under contention. Confining all shared-state mutation to this one atomic operation (the decision function itself is pure and stateless) makes the concurrency argument small enough to hold in one's head and to prove with a focused concurrency test. This is the seam the handoff called the highest-risk part of the system, so it gets the simplest primitive that is provably correct rather than a hand-rolled lock protocol.

## Alternatives Considered

### Alternative 1: Per-match-key lock (striped/`lock` on an interned key object)
**Description:** Acquire a lock scoped to the match key (e.g. a lock-striping table), run check-then-create inside it, release.
**Why rejected:** More moving parts than the invariant needs — lock lifetime, striping granularity, and eviction of lock objects all become correctness concerns. `GetOrAdd` achieves the same guarantee with a single documented primitive and no lock bookkeeping. (We keep striped locking in reserve only if a future durable store lacks an atomic upsert.)

### Alternative 2: Single-writer queue (serialize all intake through one channel)
**Description:** Enqueue every intake to a single consumer that processes them one at a time, eliminating races by construction.
**Why rejected:** Trivially correct but serializes all intake, spending the NFR-01/NFR-02 budget for a problem that per-key atomicity already solves. It also adds a queue, a consumer lifecycle, and back-pressure handling — infrastructure YAGNI forbids at ~0.2 req/s peak.

## Consequences

**Positive:**
- Exactly one claim per match key in window, even under simultaneous identical reports (NFR-09) — the invariant that R-08 targets is closed by construction.
- Lock-free fast path; no global serialization, so the latency budget (NFR-01) is preserved.
- Small, single-primitive concurrency surface: one atomic operation, a pure decision function, and nothing else mutating shared state.

**Negative / Trade-offs:**
- The `GetOrAdd` factory must be free of observable side effects until the insert wins, because a losing factory invocation is discarded — the audit write therefore happens **after** the winning claim is resolved, in the same unit of work (ADR-005), not inside the factory.
- Ties the v1 atomicity to an in-memory primitive; a durable store must provide an equivalent atomic upsert (called out in ADR-007's seam).

**Risks:**
- If future logic sneaks state mutation into the decision path outside the atomic operation, the guarantee silently weakens. Mitigation: `MatchDecision` is a pure function (enforced by review + tests) and a dedicated N-way concurrency test firing simultaneous identical requests asserts one id (critical-path corpus, R-08).

## Implementation Notes

`FindOrCreate` lives on `IClaimStore` (Domain port) and is implemented in `InMemoryClaimStore` (Infrastructure) via `ConcurrentDictionary.GetOrAdd`. The append case (in-window repeat carrying new detail, FR-11) uses an atomic replace of the claim's report list via `AddOrUpdate` with an immutability-preserving update delegate (ADR-004). Audit is written by `IntakeService` after the atomic resolve, in the same unit of work (ADR-005).

## Review Trigger

Revisit when introducing a durable store (must expose an equivalent atomic upsert / conditional insert), or if profiling ever shows contention on a hot match key.
