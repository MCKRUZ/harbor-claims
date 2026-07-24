# Deployment → Monitoring (Phase 9) Handoff — Harbor Claims (FNOL Intake Service)

**From:** Deployment (Phase 8) — Rob Feld, Setup Owner.
**To:** Monitoring (Phase 9).
**Date:** 2026-07-24.

## 1. Deployment summary

- **What:** Harbor Claims v1.0.0 — safe, idempotent FNOL intake (three `/v1` endpoints).
- **When:** 2026-07-24, via GitHub Actions `deploy-dev` on successful CI at merge to `main`
  (artifact promoted from CI, never rebuilt).
- **Where:** Azure App Service, **dev** environment. Single instance. App Insights is the
  telemetry/audit sink.
- **Result:** deploy succeeded; all six post-deploy smoke checks passed (`smoke-test-results.md`).
  Automatic rollback did not fire.

## 2. Current system state

| Property | Value | How to verify |
| --- | --- | --- |
| Runtime | C# / .NET 10 (SDK 10.0.301) | — |
| Host | Azure App Service (dev), **single instance** | App Service plan / instance count = 1 |
| Endpoints | `POST /v1/intake`, `GET /v1/claims/{id}`, `GET /v1/claims/{id}/history` | see `api-docs.md` |
| Health | `GET /health` | `curl … /health` → `200` |
| Store | In-memory, **non-durable** (RPO = since last start; RTO ≤ 60 s) | ADR-007 |
| Auth | Bearer on every route; credential in client GitHub org vault | unauth → `401` |
| Telemetry / audit sink | Azure Application Insights | traces + decision events arriving |
| Rule generation | `ruleVersion` / `specId` via `IOptionsMonitor` | present on every audit record |

## 3. Monitoring requirements — the five failure scenarios to alert on

Phase 9 must wire an alert to each of these (named in `07-documentation/RUNBOOK.md`,
thresholds unset — they are Phase 9's to set). Listed most-critical first.

| # | Scenario | Signal to alert on | Severity |
| --- | --- | --- | --- |
| 1 | **Audit-write failure** (`503 /problems/audit-unavailable` on intake) | count of `/problems/audit-unavailable` responses; any audit-write exception | **Page immediately** — a decision without an audit record violates the non-waivable audit principle |
| 2 | **Duplicate claims for one loss** (under-merge) — or any over-merge | over-merge rate must stay **0**; watch for two claim ids sharing a match key / duplicate-claim signals | **Page immediately** — safety-critical; roll back first, diagnose second |
| 3 | **`401` storm on all endpoints** (bad/rotated credential or auth misconfig) | spike in `/problems/unauthorized` | High |
| 4 | **Service unhealthy after deploy** | `/health` not returning `200`; deploy-time probe failure | High |
| 5 | **Data gone after a restart** (in-memory store emptied) | App Service restart/instance-recycle events; history-not-found for claims expected to exist | Informational-to-High — expected under ADR-007; alert so on-call correlates, not panics |

## 4. App Insights signals available

- **Request telemetry** per endpoint (rate, status-code distribution, duration) — feeds
  scenarios 3 and 4 and the latency baseline.
- **Emitted decision events** carrying `decisionOutcome`, `matchKeyComponents`,
  `ruleVersion`, `specId` — the durable backstop for audit history across restarts and the
  raw material for the over-merge / idempotency baselines (scenarios 1 and 2).
- **Exception / dependency traces** — audit-write failures (scenario 1) and restart/recycle
  events (scenario 5).
- **Two reconstruction handles** for any incident: the `deploy-dev` run id and the App
  Insights operation id (per `RUNBOOK.md` → Escalation).

## 5. Baselines to set

These are the guardrails Phase 9 turns into alert thresholds and dashboard tiles. Carry them
forward unchanged.

- **Over-merge rate must stay 0.** Any distinct-loss collapse is a page, not a trend. Baseline
  = 0; alert on the first non-zero.
- **Idempotency 100%.** A same-loss-in-window repeat must return the original claim id every
  time. Baseline = 100%; alert on any miss.
- **Audit-write failures page immediately.** Baseline = 0 audit-unavailable responses; there is
  no acceptable non-zero rate.
- **No-policy reports never merge.** Two policy-less reports of one loss → two claim ids.
  Baseline: distinct-claim invariant holds; alert on any merged pair.
- **Health post-deploy = 200 within ~60 s.** RTO ≤ 60 s to healthy is the deploy SLO.
- **Latency / throughput (NFR-01/02/11): targets, not yet validated.** Set dashboards to
  observe them, but do **not** alert against SLA thresholds until Phase 6 (Performance)
  produces validated numbers. Treat current values as an observed baseline only.

## 6. Known issues in production to watch

- **Restart = data loss (ADR-007).** The in-memory store empties on every restart, deploy, and
  rollback. Expected, not a defect — but scenario 5 must let on-call distinguish an expected
  recycle from a real fault. Durable history lives in App Insights.
- **Single instance only.** Do **not** scale out. Two instances can open duplicate claims for
  one loss (breaks scenario-2 invariant). Any autoscale rule that adds instances is a
  configuration incident.
- **Every deploy/rollback is data-affecting.** Coordinate windows; a rollback is a restart.

## 7. Carried deferrals (do NOT regress)

- **FR-15 late-policy-number reconciliation — deferred (ADR-008).** Inert `IReconciliationHook`
  seam, no caller. Do not monitor, alert, or dashboard it as a live feature. Deferral confirmed
  with Priya Nadler.
- **Durable-store operations (backup/restore/migration) — N/A in v1.** No database exists;
  nothing to monitor there yet. Revisit with the durable-store decision.
- **Performance thresholds — Phase 6 owns validation.** See §5.

## 8. Escalation contacts

- **Matching/dedup wrong** (duplicates, bad merges): safety-critical — roll back first, then
  diagnose; loop in the pod's named HIGH-risk sign-off owner.
- **Suspected secret exposure:** rotate in the client org vault immediately, redeploy, audit
  App Insights for use of the old credential — security takes priority over all other work.
- **Deploy sign-off / Setup Owner:** Rob Feld.
- **Pod Lead / engagement owner:** Maya Chen. **Sponsor / Client Product Owner:** Priya Nadler.
- Always capture the App Insights operation id **and** the `deploy-dev` run id before
  escalating — they are what make an incident reconstructable.

---

## What Monitoring (Phase 9) must produce

Phase 9 turns this handoff into four Close-track artifacts:

1. **`monitoring-config`** — App Insights dashboards over the signals in §4: per-endpoint
   request health, decision-outcome distribution, restart/recycle events, and the safety KPIs
   (over-merge rate, idempotency %). Latency/throughput are observe-only until Phase 6.
2. **`alert-definitions`** — one alert per §3 scenario with concrete thresholds against the §5
   baselines: audit-write failure and over-merge/duplicate **page immediately**; `401` storm
   and post-deploy health-probe failure are High; restart data-loss is a correlation alert.
3. **`incident-response`** — runbook-linked response per scenario (roll-back-first for
   matching/dedup; rotate-first for secret exposure), each requiring the App Insights
   operation id + `deploy-dev` run id as the reconstruction handles.
4. **`project-retrospective`** — the Close retro, carrying the deferrals in §7 (FR-15,
   durable store, Phase 6 performance validation) so nothing shipped is quietly claimed as
   done and nothing deferred is quietly dropped.

**Baselines/alerts to carry into Phase 9 → Close:** over-merge rate = 0 (page), idempotency
= 100% (page on miss), audit-write failures = 0 (page immediately), no-policy-never-merged
invariant holds, health post-deploy = 200 within ~60 s; performance = observe-only until
Phase 6.

**Signed:** Rob Feld, Setup Owner — 2026-07-24.
