# ADR-003: Compute the 168-hour window deterministically from a single server-UTC clock, inclusive at the boundary

**Status:** Accepted
**Date:** 2026-07-24
**Deciders:** Maya Chen (approver), Harbor Claims pod; Priya Nadler notified (affects matching rule)
**Supersedes:** N/A
**Answers:** AQ-03 · Implements FR-07, BR-03, NFR-15; mitigates R-02

---

## Context

The same-loss window is where both failure modes live (R-02): compute it loosely and a genuinely new loss folds into a stale claim (over-merge, highest severity) or a true duplicate escapes. The window must be one unambiguous rule. Two sub-questions must be pinned: (1) what time source anchors and measures it — self-reported loss dates are approximate and clients could supply skewed timestamps; (2) exactly where the boundary sits at day 7. The requirement (BR-03, FR-07) fixes the answers: 168 hours, anchored on the **first accepted report's server-assigned UTC timestamp**, inclusive at 168 h (elapsed = 168 h matches; 168 h + 1 s does not). The loss-date key component is a **calendar date**, distinct from the window instant.

## Decision

We will measure the window as `elapsed = incomingReport.ServerTimestamp − claim.AnchorTimestamp`, where both timestamps come from **one** server-side UTC clock abstracted as `IClock` (over .NET `TimeProvider`). `inWindow` is `elapsed <= TimeSpan.FromHours(168)` — inclusive. The anchor is the first accepted report's server UTC timestamp, stored once on the claim and never recomputed. Client-supplied timestamps are ignored entirely for the window. The `lossDate` match-key component is a `DateOnly` (calendar date) and plays no part in window measurement — it only participates in match-key equality (ADR-001). `elapsedHoursFromAnchor`, `windowAnchorTimestamp`, and `inWindow` are recorded on the audit record for replay (NFR-15).

## Rationale

Using a single server clock for both endpoints removes clock skew as a variable — the service owns and can trust its own clock, whereas loss dates and client timestamps cannot be trusted for a boundary this consequential. A single `<=` comparison against a `TimeSpan` constant is the smallest possible expression of "inclusive at 168 h," which kills the off-by-one class (R-02): the day-6/7/8 boundary has exactly one answer and one place it is decided. Abstracting the clock as `IClock`/`TimeProvider` makes the boundary deterministically testable — day-6, day-7-exact, and day-7-plus-one-second are unit tests with a fake clock, not flaky wall-clock tests. Keeping `lossDate` as a calendar date separate from the window instant prevents conflating "which day the loss happened" (a key component) with "how long since the first report" (the window).

## Alternatives Considered

### Alternative 1: Anchor the window on the self-reported loss date
**Description:** Measure the 7 days from the `lossDate` the reporter supplied rather than the first report's server time.
**Why rejected:** Loss dates are self-reported and often approximate or wrong; two reports of the same loss can carry different loss dates, and a client could shift the boundary by editing the date. The service cannot trust input it does not control for a safety-critical boundary. (Loss date still participates in *match-key equality* — just not in *window measurement*.)

### Alternative 2: Exclusive boundary (`elapsed < 168h`) or calendar-day bucketing (same 7 calendar days)
**Description:** Treat day 7 as outside the window, or bucket by calendar day so "same week" means same set of dates.
**Why rejected:** BR-03 fixes the boundary as inclusive at 168 h; an exclusive comparison contradicts the signed requirement and the EP-07 boundary tests. Calendar-day bucketing reintroduces timezone ambiguity (whose midnight?) — the exact off-by-one ambiguity this decision exists to remove.

## Consequences

**Positive:**
- One deterministic rule; day-6/7/8 has a single answer (R-02 closed), provable with fake-clock unit tests.
- Clock skew eliminated as a variable — no client timestamp can move the boundary (EP-07 AC-2).
- Window computation is replayable from the recorded anchor + elapsed (NFR-15).

**Negative / Trade-offs:**
- The window is measured from **first report time**, not loss time; a loss reported for the first time long after it happened starts its window at report time, not at the incident. This is intentional (the service's job is to dedup *reports*, not to model incident chronology) but must be documented so it is not mistaken for a bug.
- All time access must route through `IClock`; a stray `DateTime.UtcNow` would break determinism (guarded by review + an analyzer ban on direct clock access in Domain/Application).

**Risks:**
- Misuse of the clock port (a hidden direct `DateTime.UtcNow`) would reintroduce non-determinism. Mitigation: `IClock` is the only sanctioned time source; the boundary corpus (day 6/7/8, +1 s) runs on a fake clock so any drift fails a test.

## Implementation Notes

`IClock` in Domain; `SystemClock` over `TimeProvider.System` in Infrastructure; tests inject a `FakeTimeProvider`. The 168 h length is externalized via `IOptionsMonitor` only as a test seam — its production value is fixed by BR-03. `MatchDecision` receives the anchor and the incoming timestamp as parameters (pure), never reading a clock itself.

## Review Trigger

Revisit only if the business changes the window length or boundary semantics (a BR-03 amendment — requires Priya Nadler), or if a durable store needs the anchor persisted with sub-second precision guarantees.
