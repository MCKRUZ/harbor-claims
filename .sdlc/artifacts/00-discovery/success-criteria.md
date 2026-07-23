# Success Criteria — Harbor Claims (FNOL Intake)

**Phase:** Discovery (Phase 0) · **Date:** 2026-04-03 · **Sponsor:** Priya Nadler · **Owner:** Maya Chen

## Overall success definition
Harbor Claims succeeds when reporting the same loss twice returns the original claim's id and two genuinely different losses are never merged into one — cutting duplicate claims to industry norm, giving adjusters their reconciliation hours back, and producing an audit trail that closes the SOC 2 findings.

## How to read the thresholds
Each criterion is graded ✅ Success / ⚠️ Partial / ❌ Failure. **Dimension 1 (safety) has no ⚠️ band — any incorrect merge is an outright failure of the engagement.** For the others, ⚠️ means shippable-with-follow-up and ❌ means the criterion is not met.

---

## Dimension 1 — Safety: never merge two distinct losses (HARD FAIL)
This is the non-negotiable criterion. A wrong merge silently destroys a real claim and is far worse than any number of missed duplicates. The hard case is two reports that both arrive with **no policy number** — these must never be merged into each other under any circumstances.

- **Baseline:** Not applicable today — every report creates its own claim, so the system cannot over-merge, but it also provides no safe matching at all.
- **Target:** **0** incorrect merges. Every accepted "this is a repeat" decision is provably the same loss; every pair of no-policy-number reports produces two separate claims.
- **Stretch:** Same target (0) sustained under an adversarial test suite of near-miss cases — same name/date/different loss, two policy-less reports minutes apart, same policy but outside the 7-day window.
- **Measurement method:** Automated test corpus of matched and deliberately-not-matched loss pairs run in CI on every change (100% critical-path coverage); plus a monthly production audit sampling merge decisions against the underlying reports.
- **Timeline:** Enforced from the first build increment and every increment after; production audit monthly from go-live.
- **Thresholds:**
  - ✅ **Success:** 0 incorrect merges across the full test corpus and the production audit sample.
  - ❌ **Failure:** **≥ 1** incorrect merge, in tests or in production. There is no partial credit.

---

## Dimension 2 — Idempotency: a repeat report returns the first claim's id
The signature behavior. Reporting the same loss twice within the policy window must return the id of the first claim, not open a second.

- **Baseline:** 0% — today a second report always opens a new claim.
- **Target:** **100%** of true repeat reports, where a policy number is present and the second report falls within the 7-day same-loss window, return the original claim's id.
- **Stretch:** Correct idempotent behavior also holds across all three channels (a phone report followed by a web report of the same loss returns the phone claim's id).
- **Measurement method:** Behavioral test — "post the same loss twice → one claim id returned twice" — plus window-boundary tests at day 6, day 7, and day 8, run in CI; monthly production check that re-reports within window did not create new claims.
- **Timeline:** Verified from the first build increment covering intake; production check monthly from go-live.
- **Thresholds:**
  - ✅ **Success:** 100% of in-window, policy-present repeat reports return the original id.
  - ⚠️ **Partial:** 95–99% (a boundary or cross-channel edge case leaks) — shippable with a tracked follow-up.
  - ❌ **Failure:** < 95%, or any repeat within window opens a new claim in the common (single-channel) case.

---

## Dimension 3 — Operational efficiency: fewer duplicates, fewer reconciliation hours
The business payoff Priya Nadler is accountable for.

- **Baseline:** ~12% duplicate FNOL rate (~384/month); ~141 adjuster hours/month reconciling; ~210 policyholders/month issued a conflicting claim number.
- **Target:** Duplicate rate ≤ **6%** (industry norm); adjuster reconciliation time ≤ **70 hours/month** (≈ 50% reduction); conflicting-number incidents ≤ **90/month**.
- **Stretch:** Duplicate rate ≤ **4%**; reconciliation ≤ **40 hours/month**; conflicting-number incidents ≤ **40/month**.
- **Measurement method:** Monthly duplicate-rate report from the intake audit trail; adjuster time from the reconciliation-activity log; conflicting-number count from complaint/correspondence records.
- **Timeline:** Measured monthly; target met within **2 full calendar months** of go-live (steady-state after adoption ramp).
- **Thresholds:**
  - ✅ **Success:** Duplicate rate ≤ 6% AND reconciliation ≤ 70 hrs/month within 2 months of go-live.
  - ⚠️ **Partial:** Duplicate rate 6–8% OR reconciliation 70–100 hrs/month — improvement real but short of norm.
  - ❌ **Failure:** Duplicate rate > 8% or reconciliation > 100 hrs/month at the 2-month mark.

---

## Dimension 4 — Auditability: a uniform, queryable decision trail (SOC 2)
Closes the two Q4 2025 audit exceptions.

- **Baseline:** Duplicate closures are handled by adjusters with an inconsistent, non-uniform decision record; 2 SOC 2 exceptions logged.
- **Target:** **100%** of intake events and match decisions emit a structured, queryable record stating what was decided (new claim / returned existing id / rejected) and the evidence used; the next SOC 2 cycle logs **0** claim-integrity exceptions.
- **Stretch:** The audit trail alone lets an auditor reconstruct any claim's full intake history — every report that touched it — without adjuster narrative.
- **Measurement method:** Automated check that every intake path writes an audit record (verified in CI); auditor walkthrough of a sampled set of claims in the next assessment.
- **Timeline:** Trail present from the first intake build increment; SOC 2 outcome at the next assessment cycle (Q4 2026).
- **Thresholds:**
  - ✅ **Success:** 100% of intake/match decisions produce an audit record AND next cycle logs 0 claim-integrity exceptions.
  - ⚠️ **Partial:** 100% audit coverage in the service, but the SOC 2 cycle logs a low-severity observation (not an exception).
  - ❌ **Failure:** Any intake or match path can occur without an audit record, or a claim-integrity exception recurs.
