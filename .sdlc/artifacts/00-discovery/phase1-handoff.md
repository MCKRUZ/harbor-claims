# Phase 1 Handoff — Harbor Claims (FNOL Intake)

**From:** Discovery (Phase 0) · **To:** Requirements (Phase 1)
**Date:** 2026-04-03 · **Sponsor:** Priya Nadler · **Owner / signed off by:** Maya Chen

A Phase 1 team should be able to start from this file alone. It packages what Discovery learned, what was decided, what scope to pursue, the questions requirements must answer, and the risks to carry forward.

## Discovery Summary
- The same loss is reported multiple times — across phone (~55%), web (~30%), and agent portal (~15%) of ~3,200 monthly FNOLs — and every report currently opens a new claim.
- ~12% of FNOLs (~384/month) are duplicates of a loss already on file; carrier norm is 4–6%, so Harbor runs about double.
- Duplicates cost ~141 adjuster hours/month (~$78K/year) to reconcile by hand and issue ~210 conflicting claim numbers to policyholders each month.
- ~28% of FNOLs arrive with **no policy number**, so policy-keyed matching cannot cover them — and that is exactly where a careless match is most dangerous.
- The root cause is the absence of a shared, safe intake step that decides, *before creating a claim*, whether a report is a repeat of a loss already on file.
- Two failure modes must be balanced: over-merging two distinct losses (catastrophic, silent claim destruction) vs. leaving a duplicate (costly but recoverable). They are not symmetric — safety wins.
- Harbor Mutual's Q4 2025 SOC 2 assessment logged 2 exceptions tied to inconsistent duplicate/merge decision trails; a uniform audit record is a compliance requirement, not a nice-to-have.
- The stack, quality bar, and conventions are fixed by the profile (.NET 10, xUnit, in-memory store, Azure App Service + App Insights, GitHub Actions, TDD, 80/100% coverage, `Result<T>`).

## Decisions Made
- **This is a `service`, not an app.** No UI in v1; the deliverable is a shared intake API the existing three channels call. Rationale: Harbor already owns the front-ends; the value is the shared decision.
- **Safety outranks completeness.** The design must make an incorrect merge impossible, accepting that some duplicates may slip rather than risk one wrong merge. Rationale: the two errors are not equally bad.
- **Two reports with no policy number are never merged into each other.** With no safe key, they always produce separate claims. Rationale: the no-policy path is where over-merging risk peaks.
- **Idempotency is keyed on policy + a 7-day same-loss window.** A repeat within window returns the first claim's id. Rationale: matches operational reality of call-backs and cross-channel re-reports without colliding with genuinely new losses.
- **v1 uses an in-memory store.** Durable persistence, back-filling historical duplicates, and cross-region concerns are deferred. Rationale: v1 proves the intake/matching behavior; storage is a later phase.
- **Every intake and match decision is audited.** A structured, queryable record is part of the definition of done. Rationale: closes the SOC 2 findings.

## Recommended Scope for Phase 1 (Requirements)
Phase 1 should turn the following into testable acceptance criteria (the profile requires every criterion be concretely verifiable — e.g. "the second report of the same loss returns the first claim's id"):
- The intake contract: what a channel submits (fields, which are optional — notably policy number), and what comes back (a claim id, whether new or existing, plus the decision outcome).
- The matching rule as explicit, testable behavior across four cases: (a) repeat with policy, in window → return existing id; (b) repeat with policy, outside window → new claim; (c) two reports, no policy number → two claims, never merged; (d) two distinct losses on the same policy in window → not merged.
- The 7-day window semantics: inclusive/exclusive boundary, and what timestamp the window is measured from (loss date vs. report date).
- The audit record's required fields for every intake and match decision.
- Explicit out-of-scope statements to prevent later scope-creep arguments (durable storage, historical de-dup back-fill, UI, cross-channel identity resolution beyond the defined signals).

## Open Questions (carry these IDs into Phase 1)
- **Q-01:** What exact fields define "the same loss" when a policy number is present — is it policy + loss date + loss location, or does reporter/insured identity also factor in? Requirements must pin the match key.
- **Q-02:** Is the 7-day window measured from the loss date or from the first report's timestamp? These diverge when a loss is reported days after it happened.
- **Q-03:** Is the 7-day window boundary inclusive or exclusive (does a report on exactly day 7 still match)? Needed for the boundary tests.
- **Q-04:** When a repeat report within window carries *new* detail (e.g. the other driver's name), does the existing claim get updated, and if so how is that captured immutably and audited?
- **Q-05:** For the no-policy-number case, must the service still record a "possible duplicate" signal for later human review, or does it simply create a separate claim and stop there?
- **Q-06:** When a policy number arrives on a *later* report for a loss first reported without one, should the two be reconciled — and is that in v1 scope or deferred?
- **Q-07:** What are the required fields of the SOC 2 audit record, and who is the authority that signs off it satisfies the auditor (Priya Nadler, or Harbor's compliance function)?
- **Q-08:** Can all three channels realistically be adapted to call the shared intake API within the engagement window, or does v1 need to support a subset first?

## Risks to Monitor

| ID | Risk | Probability | Impact | Notes |
| --- | --- | --- | --- | --- |
| R-01 | The matching rule over-merges two distinct losses (esp. the no-policy path) | Low | Critical | The one outcome the project exists to prevent; drive to zero via the safety test corpus. Ties to Q-01, Q-05. |
| R-02 | Ambiguity in window semantics (Q-02/Q-03) produces off-by-one errors at the boundary | Medium | High | Resolve in Phase 1 before design; boundary is where both failure modes live. |
| R-03 | Available report fields carry too little signal to match safely when policy is absent | Medium | High | If true, the no-policy case may only ever create separate claims — acceptable, but must be a stated decision, not a surprise. |
| R-04 | Channels cannot all integrate the shared API within the window (Q-08) | Medium | Medium | May force a phased channel rollout; flag to Priya Nadler early. |
| R-05 | In-memory store proves inadequate before durable storage is scoped | Low | Medium | Acceptable for v1 volume; becomes real if go-live is delayed or volume grows. |
| R-06 | Audit record misses a field the SOC 2 auditor expects (Q-07) | Medium | High | Confirm required fields with compliance in Phase 1, not at audit time. |
| R-07 | Late reconciliation of a policy number onto a policy-less claim (Q-06) is assumed in-scope by the client but deferred by the pod | Medium | Medium | Scope-boundary disagreement risk; settle with Priya Nadler in Phase 1. |

## Suggested Starting Point
Begin Phase 1 by nailing down the **matching rule as testable behavior** — resolve Q-01, Q-02, and Q-03 with Priya Nadler's operations team first, because every downstream requirement, the design, and the safety test corpus all hang off the exact match key and window semantics. Write the four canonical matching cases as acceptance criteria before anything else, then work outward to the intake contract and the audit record.
