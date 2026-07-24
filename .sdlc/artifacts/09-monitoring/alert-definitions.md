# Alert Definitions — Harbor Claims (FNOL Intake Service)

**Phase:** Monitoring (Phase 9) · **Date:** 2026-07-24 · **Owner:** Harbor Claims pod
**Reads with:** `monitoring-config.md` (signal definitions), `08-deployment/phase9-handoff.md`
(§3 failure scenarios, §5 baselines), `07-documentation/RUNBOOK.md` (linked response steps)

One alert per failure scenario from the handoff §3. Thresholds are set against the §5 baselines,
which trace directly to the success criteria: **over-merge 0, idempotency 100%, 100% audited.**
Every alert below names its signal, threshold, severity, routing, and the exact runbook step the
on-call engineer jumps to. Alerts are configured as Azure Monitor scheduled-query rules over the
App Insights resource.

## Severity model

| Severity | Meaning | Routing | Response clock |
| --- | --- | --- | --- |
| **Page** | Safety- or audit-critical. A person is woken. | PagerDuty → on-call → **Maya Chen (Pod Lead, HIGH-risk sign-off)** | Acknowledge ≤ 5 min |
| **High** | Service degraded or auth broken; not silently unsafe. | PagerDuty (business hours) + pod Slack `#harbor-claims-ops` | Acknowledge ≤ 30 min |
| **Correlation** | Expected event; alert so on-call *correlates* instead of panicking. | Slack `#harbor-claims-ops` only, no page | Informational |

The two zero-tolerance guardrails — **audit-write failure** and **over-merge / duplicate-integrity
breach** — page immediately. Everything else is High or Correlation. This ordering is not
negotiable: it is the constitution's Principle 1 (never confuse two losses) and Principle 4 (every
action auditable) expressed as a pager policy.

---

## A1 — Audit-write failure  ·  PAGE IMMEDIATELY

Handoff §3 scenario 1. A decision without an audit record violates the non-waivable audit
principle (Constitution Principle 4; Success Dimension 4 → SOC 2).

- **Signal:** count of `503 /problems/audit-unavailable` responses, plus any audit-write exception.
- **Query:** §3 metrics catalog, "Audit-write failures" (`monitoring-config.md`).
- **Threshold:** `> 0` over any 5-minute window. Baseline is 0; there is no acceptable non-zero rate.
- **Severity:** **Page immediately.**
- **Routing:** PagerDuty → on-call → escalate to Maya Chen if unacknowledged in 5 min.
- **Runbook:** `RUNBOOK.md` → Failure scenarios → **1. `503 /problems/audit-unavailable` on intake.**
- **First move:** intake is failing *closed* (rejecting rather than writing an unaudited decision) —
  that is correct behavior. Restore the audit sink; do not disable the audit gate to "get intake back."

## A2 — Over-merge / duplicate-integrity breach  ·  PAGE IMMEDIATELY

Handoff §3 scenario 2. Safety-critical, the highest-severity defect the product exists to prevent
(BR-01, Constitution Principle 1). Covers **both** directions of the integrity failure: an
over-merge (two distinct losses collapsed into one claim) and its opposite, a duplicate/under-merge
that the safety invariant should have caught.

- **Signal:** over-merge rate (one claim id reached by more than one distinct match key); any
  merged no-policy pair; duplicate-claim signals for one loss.
- **Query:** §3 metrics catalog, "Over-merge rate" (`monitoring-config.md`).
- **Threshold:** over-merge rate `> 0`, evaluated every 1 min. **Zero-tolerance** — the first
  non-zero reading pages. Also fires if a no-policy pair (two policy-less reports of one loss)
  resolves to a single claim id — that invariant must hold.
- **Severity:** **Page immediately.**
- **Routing:** PagerDuty → on-call → **Maya Chen (HIGH-risk sign-off owner)**, looped in on the page,
  not after.
- **Runbook:** `RUNBOOK.md` → Escalation → **Matching/dedup behaving wrongly: roll back first,
  diagnose second.** See also Failure scenario 2.
- **First move:** **roll back first, diagnose second.** A matching/dedup defect is not debugged in
  production while it keeps corrupting claim integrity. Trigger the deploy-dev rollback, then
  investigate from the captured operation id.

## A3 — `401` storm  ·  HIGH

Handoff §3 scenario 3. A spike in auth failures across endpoints means a bad or rotated service
credential, or an auth misconfiguration.

- **Signal:** rate of `401 /problems/unauthorized` across all endpoints.
- **Query:** `requests | where url endswith "/problems/unauthorized" | summarize count() by bin(timestamp, 5m)`.
- **Threshold:** `> 20` in 5 min **or** `401` share of total requests `> 25%` sustained over
  10 min. (Steady state is ~0 — only occasional expired/typo credentials.)
- **Severity:** **High.**
- **Routing:** PagerDuty (business hours) + `#harbor-claims-ops`.
- **Runbook:** `RUNBOOK.md` → Failure scenarios → **3. `401` storm on all endpoints.**
- **First move:** confirm the dev credential in the client GitHub org vault is valid and current.
  If exposure is suspected, this becomes a **rotate-first** security incident — see
  `incident-response.md` P1-SEC.

## A4 — Post-deploy health-probe failure  ·  HIGH

Handoff §3 scenario 4. `/health` not returning 200 after a deploy; the deploy SLO is 200 within
~60 s (RTO ≤ 60 s).

- **Signal:** `/health` result code, and the deploy-time readiness probe in the `deploy-dev` run.
- **Query:** `requests | where url endswith "/health" | summarize failures = countif(resultCode != "200") by bin(timestamp, 1m)`.
- **Threshold:** any non-200 from `/health` for `> 60 s` after a deploy, or a failed deploy-time probe.
- **Severity:** **High.**
- **Routing:** PagerDuty + `#harbor-claims-ops`; alert carries the `deploy-dev` run id.
- **Runbook:** `RUNBOOK.md` → Failure scenarios → **4. Service unhealthy after deploy.**
- **First move:** the pipeline's automatic rollback should already be firing — watch the run and let
  it complete. Because the store is in-memory, a rollback is a clean instance swap with no data
  migration to reverse (data is already gone on the restart either way — see A5).

## A5 — Restart data-loss  ·  CORRELATION

Handoff §3 scenario 5. The in-memory store empties on restart (ADR-007). This is **expected** under
the durable-store deferral; the alert exists so on-call *correlates* a spike of history-not-found
with a known recycle instead of paging it as an outage.

- **Signal:** App Service restart/instance-recycle events, correlated with `GET /history` 404s for
  claims that should exist.
- **Query:** §D3 durability queries (`monitoring-config.md`).
- **Threshold:** any instance recycle **followed by** a rise in `/history` 404s.
- **Severity:** **Correlation** (no page). Escalates to High **only** if 404s appear with **no**
  preceding recycle event — that would mean loss without a cause, which is a real bug.
- **Routing:** `#harbor-claims-ops` only.
- **Runbook:** `RUNBOOK.md` → **In-memory store — operational consequences** and Failure scenario 5.
- **First move:** confirm a recycle preceded the 404s. If yes, this is by-design (ADR-007) — post the
  correlation in the channel and stand down. If no, escalate.

---

## Alert-to-scenario-to-baseline traceability

| Alert | Handoff §3 | Baseline (§5 / success-criteria) | Severity |
| --- | --- | --- | --- |
| A1 Audit-write failure | Scenario 1 | Audit-write failures = 0; 100% audited (Dim 4) | Page |
| A2 Over-merge / duplicate | Scenario 2 | Over-merge = 0 (Dim 1, HARD FAIL); no-policy pair never merges | Page |
| A3 `401` storm | Scenario 3 | `401` ~0 steady-state | High |
| A4 Post-deploy health | Scenario 4 | `/health` = 200 within ~60 s | High |
| A5 Restart data-loss | Scenario 5 | Recycle expected (ADR-007); loss-without-cause = bug | Correlation |

**Not alerted, by decision:** latency/throughput (observe-only until Phase 6); FR-15 late
reconciliation (inert seam, ADR-008 — alerting it would imply a live feature). Idempotency % is
covered operationally by A2's family: an idempotency miss surfaces as a repeat that minted a second
claim, which the over-merge/duplicate query catches; the D4 idempotency tile pages on any miss under
the same zero-tolerance rule.

**Prepared by:** Harbor Claims pod (Monitoring) — 2026-07-24.
