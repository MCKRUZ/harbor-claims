# ADR-007: Isolate the in-memory store behind an interface with a bounded, window-scoped match index

**Status:** Accepted
**Date:** 2026-07-24
**Deciders:** Maya Chen (approver), Harbor Claims pod
**Supersedes:** N/A
**Answers:** AQ-08 · Implements NFR-08, NFR-10; enables NFR-01

---

## Context

v1 has no durable persistence requirement (NFR-10, profile `database: in-memory`) — durability is deferred by an explicit Discovery decision, and on restart state is lost (RPO = since last start; RTO ≤ 60 s; the channel fallback in NFR-11 covers correctness). But the store is where the two hardest invariants live — the atomic compare-and-insert (ADR-002) and the match index (ADR-001) — so a durable store *will* eventually replace it. That replacement must not touch matching logic. Separately, the match index must stay bounded (NFR-08): matching only ever needs claims whose 168 h window is still open (~750/week), not the entire history. The design must isolate storage behind an interface and bound the working set without letting either concern leak into the Domain's decision logic.

## Decision

We will define `IClaimStore` and `IAuditStore` as Domain-owned ports and implement them in Infrastructure as `InMemoryClaimStore` / `InMemoryAuditStore`. The Domain and Application layers depend only on the interfaces; the concrete stores are wired at the composition root. `InMemoryClaimStore` holds two structures: a **match index** `ConcurrentDictionary<MatchKey, Claim>` scoped to the open window, and a **claim-by-id** `ConcurrentDictionary<ClaimId, Claim>` for reads. Entries whose anchor is older than 168 h are **evicted from the match index** (they can no longer match, ADR-003) while remaining in the by-id map for the v1 retention set. `IClaimStore` exposes the atomic `FindOrCreate` (ADR-002), `Append`, and `GetById`; it never exposes an in-memory-specific type. A durable implementation later satisfies the same interface (with an equivalent atomic upsert) without any change to `MatchDecision`, `IntakeService`, or the ADR-001 key.

## Rationale

Ports-and-adapters isolation is the cheapest way to make NFR-10's "durability deferred" honest rather than a trap: the matching logic never names a storage technology, so swapping the adapter is a localized change. Splitting the match index from the by-id map lets each be tuned to its job — the index stays bounded to the open window (NFR-08) so lookups are O(1) over a small set (NFR-01), while history reads keep the retention set. Evicting on the same 168 h boundary the window uses (ADR-003) means "can this still match?" and "is this still in the index?" are the same question with the same answer, so eviction can never drop a claim that could still match. Keeping `FindOrCreate` (not `Find` + `Create`) on the interface is what lets the atomicity guarantee (ADR-002) live behind the port instead of leaking into the caller.

## Alternatives Considered

### Alternative 1: Concrete in-memory store used directly (no interface)
**Description:** Have `IntakeService` depend on `InMemoryClaimStore` directly; extract an interface only when durability is needed.
**Why rejected:** Makes NFR-10's deferral a future rewrite touching the matching path — exactly what the requirement says to avoid. The interface costs almost nothing now and removes a whole class of future rework; extracting it later under pressure is riskier on the safety-critical seam.

### Alternative 2: Single unbounded dictionary keyed by claim id, scanned for matches
**Description:** One `Dictionary<ClaimId, Claim>` holding everything; find matches by scanning it.
**Why rejected:** Violates NFR-08 (unbounded working set) and spends the NFR-01 latency budget on an O(n) scan (see ADR-001 Alt 2). Two purpose-scoped structures are both simpler to reason about and cheaper at runtime.

## Consequences

**Positive:**
- Durable storage drops in behind the same ports with no change to matching logic (NFR-10 deferral is honest, not a trap).
- Match index bounded to the open window (~750 claims, NFR-08); lookups stay O(1) within the NFR-01 budget.
- Eviction boundary == window boundary (ADR-003), so eviction can never drop a still-matchable claim.
- Testable in isolation with in-memory fakes; no I/O in unit tests (NFR-12).

**Negative / Trade-offs:**
- Two structures must be kept consistent on create/append (index + by-id). Confined to the store and covered by store tests; the atomic operations (ADR-002/ADR-004) keep them in step.
- The interface must anticipate what a durable store needs (atomic upsert, transactional audit — ADR-005). Getting the port shape right now is the main design effort; getting it wrong means a future adapter fights the interface.

**Risks:**
- A durable store lacking a native atomic upsert would force a redesign of ADR-002's guarantee. Mitigation: `FindOrCreate` is specified in terms of an atomic conditional insert, which Azure SQL (`MERGE`/unique-constraint-insert) and Cosmos (conditional create) both provide; the seam is validated against that capability before a store is chosen.

## Implementation Notes

Ports in `Harbor.Claims.Domain.Interfaces`; adapters in `Harbor.Claims.Infrastructure`. DI via an `AddInfrastructureDependencies()` extension (coding-style) registering the in-memory stores as singletons. Index eviction runs lazily on lookup/insert (evict-on-touch) plus a lightweight sweep; no background timer needed at v1 scale. The composition root is the only place that names `InMemory*`.

## Review Trigger

Revisit when durability is prioritized (select Azure SQL vs Cosmos; validate the atomic-upsert seam), or if the working set outgrows the NFR-08 bound and the index needs a different eviction strategy.
