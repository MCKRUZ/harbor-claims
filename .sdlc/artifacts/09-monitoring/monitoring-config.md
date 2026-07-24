# Monitoring Configuration — Harbor Claims (FNOL Intake Service)

**Phase:** Monitoring (Phase 9) · **Date:** 2026-07-24 · **Owner:** Harbor Claims pod
**Reads with:** `08-deployment/phase9-handoff.md` (signals + baselines), `07-documentation/RUNBOOK.md`
(operational procedures), `00-discovery/success-criteria.md` (the four success dimensions)
**Telemetry sink:** Azure Application Insights (single dev environment, single instance)

This document defines what we observe in production and what "normal" looks like. It is the
source the alert thresholds in `alert-definitions.md` are set against. It observes the four
success dimensions in prod: **Safety** (never over-merge), **Idempotency** (a repeat returns
the first id), **Operational efficiency** (fewer duplicates), and **Auditability** (100% of
decisions leave a record).

> **Scope note — `project_type = service`.** Full infrastructure monitoring applies: dashboards,
> alerting, incident response. There is exactly one App Service instance and one App Insights
> resource; there is no second environment and no on-call rotation larger than the pod. Keep the
> configuration proportional to that reality — no Grafana/Prometheus stack, App Insights only.

---

## 1. Dashboard inventory

Four Azure Workbooks, all reading the one App Insights resource. Each maps to a monitoring
requirement in the handoff §4 and a success dimension.

| # | Dashboard | Answers | Success dimension | Refresh |
| --- | --- | --- | --- | --- |
| D1 | **Request Health** (per `/v1` endpoint) | Is each endpoint up, and what is its status-code mix? | Efficiency / availability | 5 min |
| D2 | **Decision Outcomes** | What is intake actually deciding — Created vs MatchedExisting vs Rejected (advisory)? | Idempotency + Safety | 5 min |
| D3 | **Durability & Restart** | Did the instance recycle, and did claim history disappear with it? | Auditability (durability caveat) | 5 min |
| D4 | **Safety KPIs** | Over-merge rate, idempotency %, audit-write failures — the guardrails. | Safety + Auditability | 1 min |

D4 is the one an on-call engineer pins. D1–D3 are diagnostic surfaces they open *after* D4 or an
alert tells them something is wrong.

### D1 — Request Health

Tiles: request count, failure rate, and P50/P95 duration, **split by endpoint**
(`POST /v1/intake`, `GET /v1/claims/{id}`, `GET /v1/claims/{id}/history`, `GET /health`), plus a
status-code distribution stacked over time.

```kql
requests
| where timestamp > ago(24h)
| extend endpoint = strcat(tostring(customDimensions.httpMethod), " ", url)
| summarize count(), failures = countif(success == false),
            p50 = percentile(duration, 50), p95 = percentile(duration, 95)
    by endpoint, bin(timestamp, 5m)
```

> **Latency/throughput are observe-only.** P50/P95 tiles are present so we can *watch* NFR-01/02/11,
> but we do **not** alert on them and do **not** treat the current numbers as an SLA. They are an
> observed baseline until Phase 6 (Performance) produces validated targets. See §4.

### D2 — Decision Outcomes

The intake service emits one decision event per intake. This dashboard is the distribution of
`decisionOutcome` over time and the raw material for the safety KPIs in D4.

```kql
customEvents
| where name == "IntakeDecision" and timestamp > ago(24h)
| extend outcome = tostring(customDimensions.decisionOutcome)   // Created | MatchedExisting | Rejected
| summarize count() by outcome, bin(timestamp, 15m)
| render columnchart
```

A healthy mix has a steady `Created` stream, a smaller `MatchedExisting` stream (duplicates
correctly folded onto the first claim), and a low `Rejected` stream (no-policy advisory path,
ADR-006). A sudden collapse of `MatchedExisting` to zero is a matching-logic smell — it means
repeats may be minting new claims (an idempotency miss), which D4 catches.

### D3 — Durability & Restart

The v1 store is in-memory and non-durable (ADR-007). A restart empties it. This dashboard
correlates instance recycles with `history-not-found` reads so on-call can tell "expected data
loss after a restart" from "a real bug."

```kql
// Instance start / recycle events
traces
| where message has "Application started" or message has "Host shutdown"
| project timestamp, message, cloud_RoleInstance
| order by timestamp desc
```

```kql
// History reads that found nothing (candidate post-restart loss)
requests
| where url endswith "/history" and resultCode == "404"
| summarize count() by bin(timestamp, 15m), cloud_RoleInstance
```

### D4 — Safety KPIs

The guardrail dashboard. Three tiles, each with a hard baseline (§4) and a matching alert
(`alert-definitions.md`): **over-merge rate**, **idempotency %**, **audit-write failures**. Full
queries live in §3 (metrics catalog) because these tiles and the alerts share the exact same
signal definitions — they must never drift apart.

---

## 2. Coverage assessment — is every P0 feature observable?

P0 features come from the success criteria (the four dimensions) and the constitution's governing
principles. Each must have at least one observable signal (Phase 9 exit criterion).

| P0 feature | Constitution / criterion | Observable? | Signal |
| --- | --- | --- | --- |
| Never over-merge two distinct losses | Principle 1 / Dimension 1 (HARD FAIL) | ✅ | D4 over-merge rate; distinct-match-key collision query (§3) |
| Idempotent repeat returns the first claim id | Dimension 2 | ✅ | D4 idempotency %; `MatchedExisting` share on repeat keys |
| No-policy reports never merge (stay distinct) | ADR-006 / Dimension 1 | ✅ | D2 `Rejected` stream; advisory audit events |
| Every decision writes an audit record | Principle 4 / Dimension 4 (SOC 2) | ✅ | D4 audit-write failures; `IntakeDecision` event count vs request count |
| Service healthy after deploy | Deploy SLO | ✅ | D1 `/health` 200; deploy-time probe |
| Auth enforced on all endpoints | NFR (security) | ✅ | D1 `401` rate on `/problems/unauthorized` |
| Claim history reconstructable | Dimension 4 stretch | ✅ (with caveat) | D3; audit events carry `ruleVersion` + `specId` |

**Gaps — stated honestly, not hidden:**

1. **Durability gap (accepted, ADR-007).** Between an in-memory write and its App Insights
   decision event, a restart loses the *store* but not the *event*. So the audit trail survives a
   restart via emitted decision events, but a `GET /history` will 404 for pre-restart claims. D3
   makes this visible; it is not a monitoring defect, it is the known store limitation. Do not
   alert it as an outage — correlate it (handoff §3, scenario 5).
2. **Performance not validated (deferred to Phase 6).** Latency/throughput are on the dashboards
   but unbaselined against an SLA. We can see them; we cannot yet say whether a given P95 is "bad."
3. **FR-15 late reconciliation is inert (ADR-008).** The `IReconciliationHook` seam has no caller.
   There is nothing to monitor and we deliberately do **not** dashboard or alert it — doing so
   would imply a live feature that does not exist.

---

## 3. Metrics catalog

Every metric collected, its source, and what it means. The safety KPIs (rows 1–3) carry the
query verbatim because the D4 tiles and the page-immediately alerts share them.

| Metric | Source | Meaning / why it matters |
| --- | --- | --- |
| **Over-merge rate** | `customEvents` (IntakeDecision) | Distinct losses collapsed into one claim. Constitution Principle 1, hardest failure (BR-01). **Baseline 0. Any non-zero pages.** |
| **Idempotency %** | `customEvents` (IntakeDecision) | Of same-loss-in-window repeats, the share correctly returned as `MatchedExisting` with the original id. **Baseline 100%. Any miss pages.** |
| **Audit-write failures** | `requests` + `exceptions` | Count of `503 /problems/audit-unavailable` and audit-write exceptions. A decision without an audit record violates the non-waivable audit principle. **Baseline 0. Pages immediately.** |
| Decision-outcome distribution | `customEvents` (IntakeDecision) | Created / MatchedExisting / Rejected mix. Detects logic drift. |
| Per-endpoint request rate | `requests` | Traffic shape per `/v1` endpoint + `/health`. |
| Per-endpoint failure rate | `requests` | `4xx`/`5xx` share per endpoint. |
| `401` rate | `requests` (`/problems/unauthorized`) | Auth failures; a spike means a bad/rotated credential or auth misconfig. |
| `/health` status | `requests` / availability | Post-deploy readiness; deploy SLO is 200 within ~60 s. |
| Instance restart/recycle | `traces` (start/shutdown) | Store-emptying events (ADR-007). Correlation signal. |
| `history` 404 rate | `requests` | Candidate post-restart data loss. |
| P50 / P95 duration | `requests` | **Observe-only** until Phase 6. |

**Over-merge rate (row 1) — the signal that must read 0.** A merge is correct only when the two
reports share a computed match key. An over-merge is two *distinct* match keys resolving to one
claim id — impossible under ADR-001/002 if the logic holds, which is exactly why we watch for it.

```kql
customEvents
| where name == "IntakeDecision" and timestamp > ago(1h)
| extend outcome = tostring(customDimensions.decisionOutcome),
         matchKey = tostring(customDimensions.matchKeyComponents),
         claimId  = tostring(customDimensions.claimId)
| where outcome == "MatchedExisting"
| summarize distinctKeys = dcount(matchKey) by claimId
| where distinctKeys > 1     // one claim reached by >1 distinct match key == over-merge
```

**Idempotency % (row 2).**

```kql
customEvents
| where name == "IntakeDecision" and timestamp > ago(1h)
| extend matchKey = tostring(customDimensions.matchKeyComponents),
         outcome  = tostring(customDimensions.decisionOutcome)
| summarize decisions = count(), created = countif(outcome == "Created") by matchKey
| where decisions > 1                       // a repeat occurred for this key in-window
| extend repeatMintedNewClaim = created > 1 // a repeat that created a 2nd claim == miss
| summarize misses = countif(repeatMintedNewClaim), repeatedKeys = count()
| extend idempotencyPct = 100.0 * (repeatedKeys - misses) / repeatedKeys
```

**Audit-write failures (row 3).**

```kql
requests
| where timestamp > ago(1h) and url endswith "/problems/audit-unavailable"
| summarize auditUnavailable = count()
| union (exceptions
    | where timestamp > ago(1h) and type has "Audit"
    | summarize auditExceptions = count())
```

---

## 4. Baseline measurements

Set within the first 48 h of production, carried unchanged from the handoff §5. These are the
"normal" values the alert thresholds are set against. **They are guardrails, not trends** — the
safety baselines have no acceptable non-zero band.

| Metric | Baseline ("normal") | Tolerance | Becomes alert |
| --- | --- | --- | --- |
| Over-merge rate | **0** | none — zero-tolerance | Page on first non-zero |
| Idempotency % | **100%** | none | Page on any miss |
| Audit-write failures | **0** | none | Page immediately on first |
| No-policy pair merged | **0** (distinct-claim invariant holds) | none | Page on any merged pair |
| `401` rate | ~0 steady-state (only expired/typo creds) | short, low-volume | High on a sustained spike |
| `/health` post-deploy | **200 within ~60 s** (RTO ≤ 60 s) | 60 s | High on probe failure |
| Restart/recycle | occurs on deploy; expected | n/a | Correlation alert only |
| P50 / P95 latency | **observed only** — captured, not validated | **do not alert** | Deferred to Phase 6 |

> **On performance (NFR-01/02/11):** the dashboards display latency and throughput so we build an
> observed history, but no SLA alert fires against them. Treating an unvalidated target as a
> paging threshold would generate noise we cannot act on. Phase 6 owns turning these into real
> thresholds; until then they are informational.

---

## 5. What feeds Close

This config, its four dashboards, and the baselines above are the observability half of the
Close handoff. The safety KPIs (over-merge 0, idempotency 100%, 100% audited) are the production
proof of the success criteria — they are what lets Close state the service is operable and the
contract is being met in prod, not just in CI.

**Prepared by:** Harbor Claims pod (Monitoring) — 2026-07-24.
