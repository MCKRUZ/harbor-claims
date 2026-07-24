# ADR Registry

**Project:** Harbor Claims (FNOL Intake Service)
**Last updated:** 2026-07-24

This registry is the index of all Architecture Decision Records for the Harbor Claims Design phase. Each ADR resolves one architectural question (AQ) from `phase2-handoff.md` and implements the requirements / business rules noted. Every ADR in `adrs/` has an entry here; each states its context, at least two options, the decision + rationale, and consequences (profile eval: **ADR completeness**, severity=fail).

**What warrants an ADR:** any decision that, if changed later, would require significant rework — technology selection, structural patterns, storage, security/audit model, API semantics. When in doubt, write one.

## Active ADRs

| ADR | Title | Status | Date | Decides | Answers | Implements |
|-----|-------|--------|------|---------|---------|------------|
| [ADR-001](adrs/ADR-001-match-key-model-and-index.md) | Match key as immutable value object, indexed for O(1) lookup | Accepted | 2026-07-24 | How "same loss" is represented, hashed, and found; where location normalization lives | AQ-01 | FR-06, BR-04, NFR-08, NFR-15 |
| [ADR-002](adrs/ADR-002-atomic-compare-and-insert-concurrency.md) | Per-match-key atomic compare-and-insert for concurrent idempotency | Accepted | 2026-07-24 | How exactly one claim is created per match key under simultaneous identical reports | AQ-02 | NFR-09, FR-04, BR-01 |
| [ADR-003](adrs/ADR-003-deterministic-window-computation.md) | Deterministic 168 h inclusive window on a single server-UTC clock | Accepted | 2026-07-24 | Time source, boundary equality, rejection of client timestamps, loss-date-as-calendar-date | AQ-03 | FR-07, BR-03, NFR-15 |
| [ADR-004](adrs/ADR-004-append-only-claim-aggregate.md) | Claim as an append-only aggregate of immutable reports with a stable id | Accepted | 2026-07-24 | How new detail attaches without editing prior records or changing the claim id | AQ-06 | FR-11, BR-05, NFR-13 |
| [ADR-005](adrs/ADR-005-audit-in-decision-unit-of-work.md) | Audit record written in the decision's unit of work | Accepted | 2026-07-24 | Audit store shape, atomic write path, queryability by claim/report id | AQ-04 | FR-12, FR-13, BR-06, NFR-14 |
| [ADR-006](adrs/ADR-006-no-policy-advisory-audit-only.md) | No-policy "possible duplicate" advisory is audit-only, outside the match path | Accepted | 2026-07-24 | How the advisory surfaces to humans while never influencing the claim id | AQ-05 | FR-09, FR-10, BR-01, BR-02 |
| [ADR-007](adrs/ADR-007-in-memory-store-behind-interface.md) | In-memory store behind an interface with a bounded, window-scoped match index | Accepted | 2026-07-24 | How storage is isolated for later durable replacement; index bounding | AQ-08 | NFR-08, NFR-10 |
| [ADR-008](adrs/ADR-008-late-reconciliation-extension-seam.md) | Extension seam for deferred late-policy reconciliation | Accepted (deferral — Priya Nadler sign-off pending, R-07) | 2026-07-24 | What seam v1 leaves so v2 reconciliation adds no v1 match-path change | AQ-07 | FR-15 (out of v1 scope) |

## Superseded ADRs

| ADR | Title | Superseded By | Date |
|-----|-------|--------------|------|
| _(none)_ | | | |

## Proposed (Under Review)

| ADR | Title | Proposed By | Date |
|-----|-------|------------|------|
| _(none)_ | | | |

## AQ → ADR coverage check

Every architectural question from `phase2-handoff.md` maps to exactly one ADR: AQ-01→ADR-001, AQ-02→ADR-002, AQ-03→ADR-003, AQ-04→ADR-005, AQ-05→ADR-006, AQ-06→ADR-004, AQ-07→ADR-008, AQ-08→ADR-007. All eight resolved.
