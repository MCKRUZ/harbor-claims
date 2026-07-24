# Phase 2 Handoff — Harbor Claims (FNOL Intake)

**From:** Requirements (Phase 1) · **To:** Design (Phase 2)
**Date:** 2026-07-24 · **Sponsor:** Priya Nadler · **Owner / signed off by:** Maya Chen

A Phase 2 designer should be able to start architecture from this file plus `requirements.md`, `non-functional-requirements.md`, and `epics.md` with no ambiguity about what to build. This handoff packages the requirements summary, the architectural implications of the NFRs, the decisions Requirements made (with rationale), the questions Design must resolve, and the risks to carry.

## Requirements Summary

- **16 functional requirements:** 10 P0, 5 P1, 1 P3. Domains: Intake Contract (3), Matching & Deduplication (5), No-Policy Safety (2), Claim Report History (1), Audit Trail (2), Channel Support (1), Late Reconciliation (1, deferred).
- **15 non-functional requirements** across performance, security, scalability, reliability, maintainability — every threshold carries a Measurement Basis; three are `[aspirational]` (NFR-01 exact latency, NFR-02 throughput, NFR-11 availability) with agreed Phase 6 validation.
- **6 business rules (BR-01…BR-06):** three non-waivable (safety-outranks-completeness, no-policy-never-merges, immutability, audit-every-decision).
- **Key themes:** (1) idempotent intake keyed on a precise match key + 168 h inclusive window; (2) the no-policy path is structurally incapable of merging; (3) immutability and a complete audit trail are first-class outputs, not afterthoughts.

## Architectural Implications from NFRs

What the quality attributes open or close for Phase 2:

- **NFR-09 (idempotency under concurrency) closes the "check-then-create" naïve path.** Two simultaneous identical reports must yield one claim. Design needs per-match-key synchronization (e.g. a keyed lock or atomic compare-and-insert on the match index), not a read-then-write race. This is the single hardest design constraint.
- **NFR-01/NFR-02 (latency, throughput) open a simple in-process design.** Real load is tiny (~0.2 req/s peak); the in-memory store and synchronous matching are comfortably fast. No caching tier, queue, or async pipeline is warranted (YAGNI). The performance budget is spent almost entirely on correctness, not scale.
- **NFR-10 (no durable persistence in v1) closes any schema/migration design** and forces a store abstraction so durable storage can replace it later (AQ-08). It also means restart loses state — the fallback (NFR-11) and the "durability deferred" decision must be visible in the design, not buried.
- **NFR-12/NFR-13 (coverage, small immutable files) closes large god-services.** The matching rule must be small, pure, and 100%-covered — favor a pure decision function over a stateful service method so every branch is testable in isolation.
- **NFR-14/NFR-15 (atomic audit, replayable decisions) closes fire-and-forget logging.** The audit write must be in the same unit of work as the decision, and the decision must be reproducible from recorded inputs — this shapes the audit store as a first-class participant in the transaction, not a side-channel.
- **NFR-03/NFR-04/NFR-06 (auth, PII, safe errors) close anonymous access and leaky errors.** Channel front-ends are authenticated service clients; PII (identity, location) is Confidential; error bodies are field-level only.

## Key Decisions Made (and rationale)

| Decision | Rationale | Resolves |
| --- | --- | --- |
| Match key = policy + loss date + normalized loss location + loss type; reporter/insured identity excluded. | An agent and a policyholder can report the same loss; keying on reporter identity would wrongly split a true duplicate. | Q-01 |
| Window anchored on the first accepted report's server UTC timestamp, not the self-reported loss date. | The service owns and can trust its own clock; loss dates are self-reported and sometimes approximate. Deterministic and replayable. | Q-02 |
| Window is inclusive at 168 h (day 7 matches; 168 h + 1 s does not). | Boundary is where both failure modes live; one unambiguous rule kills off-by-one defects. | Q-03 |
| New detail on an in-window repeat is appended as an immutable report to the existing claim; claim id unchanged. | Preserves idempotency and immutability (BR-05) while never losing detail that arrived on a "duplicate." | Q-04 |
| No-policy path records an advisory possible-duplicate signal (audit-only, non-binding); never merges. | Gives adjusters a review hint (D3) without ever touching the safety-critical claim id (BR-02). | Q-05 |
| Late reconciliation of a policy number onto a policy-less claim is deferred to a future version (FR-15, P3). | Retroactive matching reintroduces over-merge risk on the most dangerous path; out of v1 scope, but leave a seam. | Q-06 |
| Audit record fields fixed (see `requirements.md`); Priya Nadler signs off adequacy, compliance function is backstop. | Closes the SOC 2 exceptions with a definite, reviewable field set and a named authority. | Q-07 |
| Intake API is channel-agnostic — all three channels supported at the contract from v1; `channel` is a required, audited field. Physical integration rollout is phased phone → web → agent, tracked by Priya. | The service shouldn't gate channels; but not all three may integrate within the window (R-04), so the program sequences rollout without the service changing. | Q-08 |

## What Design Must Address

Architectural questions Phase 2 must resolve. Each is a real design decision derived from the requirements, business rules, and NFRs above. (These pre-empt the Phase 2 gate — one ADR or design section per AQ.)

AQ-01: How is the match key (policy + loss date + normalized loss location + loss type) represented and indexed in the in-memory store so an in-window repeat is found deterministically in effectively O(1), and how is location normalization applied consistently on both write and lookup?
AQ-02: What synchronization keeps intake idempotent when two identical reports arrive simultaneously (NFR-09) — a per-match-key lock, an atomic compare-and-insert, or a single-writer queue — such that exactly one claim is ever created for a match key in window?
AQ-03: How is the 168 h inclusive window computed deterministically — single server UTC clock source, calendar-date handling for the loss-date key component, day-7 boundary equality, and rejection of client-supplied timestamps?
AQ-04: What is the shape, write path, and retention of the audit store so that (a) the record is written in the same unit of work as the decision (NFR-14, BR-06), (b) no decision can commit without it, and (c) records are queryable by claim id and by report id (FR-13)?
AQ-05: How is the no-policy possible-duplicate advisory (FR-10) computed and stored so it surfaces candidate claim ids for human review while being structurally unable to influence the returned claim id or enter the match path?
AQ-06: How is a claim modeled as an append-only aggregate of immutable reports (FR-11, BR-05) so new detail appends without in-place edits and the claim id stays stable across appends?
AQ-07: What extension seam does the design leave for deferred late-policy-number reconciliation (FR-15, Q-06) so v2 can add it without reworking the v1 match path or violating BR-02?
AQ-08: How is the in-memory store isolated behind an interface (and its match index bounded to the open-window working set, NFR-08) so durable storage can replace it later without touching matching logic (NFR-10)?

## Open Questions Phase 2 Must Resolve

- All Discovery open questions Q-01…Q-08 are resolved above except Q-06, which is **deferred by decision** (out of v1 scope) but requires the AQ-07 seam so the deferral is not a dead end.
- No open requirement-level conflicts remain. The one standing scope-boundary item is R-07 (client may assume late reconciliation is in v1) — confirm the deferral with Priya Nadler is on record before Design closes.

## Risks and Ambiguities to Watch

| ID | Risk | Carried from | Impact | Mitigation in Design |
| --- | --- | --- | --- | --- |
| R-01 | Matching over-merges two distinct losses (esp. no-policy). | Phase 0 | Critical | Pure decision function + adversarial safety corpus at 100% coverage; BR-01/BR-02 as invariants. |
| R-02 | Window off-by-one at the boundary. | Phase 0 | High | AQ-03 fixes one deterministic rule; day-6/7/8 boundary tests (EP-07). |
| R-03 | No-policy reports carry too little signal to ever match safely. | Phase 0 | High | Accepted by decision — no-policy always creates a separate claim (FR-09); advisory only (FR-10). |
| R-04 | Channels can't all integrate in the window. | Phase 0 | Medium | Channel-agnostic API + phased rollout (Q-08); service unaffected by sequence. |
| R-06 | Audit record misses a field the auditor expects. | Phase 0 | High | Field set fixed and signed off by Priya Nadler (Q-07); ruleVersion/specId included for traceability. |
| R-07 | Client assumes late reconciliation is in v1; pod defers it. | Phase 0 | Medium | FR-15 P3 + AQ-07 seam; confirm deferral with Priya on record. |
| R-08 | Concurrency design is under-tested and a race leaks a duplicate. | New (NFR-09) | High | AQ-02 makes synchronization an explicit ADR; concurrency test in the critical-path corpus. |

## Recommended Design Starting Point

Start with **AQ-02 and AQ-01 together** — the match-key index and the concurrency guarantee are the same seam and the highest-risk part of the system. Design the matching decision as a pure function over (incoming report, candidate claim, anchor timestamp) returning `Created | MatchedExisting | Rejected`, then wrap it in the store's atomic compare-and-insert so idempotency holds under concurrency. Everything else — the audit store (AQ-04), immutable claim aggregate (AQ-06), advisory signal (AQ-05), and store abstraction (AQ-08) — hangs off that core. Write the four canonical matching cases and the day-6/7/8 boundary as the first ADR-backed decisions before any broader architecture.
