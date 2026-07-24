# Final Handoff Report — Harbor Claims (FNOL Intake Service)

**Phase:** Close & Transfer (terminal) · **Date:** 2026-07-24
**Sponsor / Client Product Owner:** Priya Nadler (Claims Operations Manager, Harbor Mutual)
**Engagement owner / Pod Lead:** Maya Chen · **Pod Setup Owner:** Rob Feld · **Harness deputy:** Wes Carter
**Client Setup Owner:** Devin Okoro (Claims Platform lead, Harbor Mutual) · **Client security:** Renata Vance
**Reads with:** `harness-audit.md`, `close-gate-evidence.md`, `access-revocation-checklist.md`, `../09-monitoring/close-handoff.md`

> This is the engagement's end-state in one place — the record the client keeps. It states what
> shipped, certifies the four success dimensions against the running system, names the one operating
> constraint, and records the three deferrals **as deferrals, not as done**. It does not overclaim.
> Timestamps follow the engagement's recorded clock (`.sdlc/state.yaml`, `.sdlc/metrics/gate-log.jsonl`).

---

## 1. What was delivered

A **first-notice-of-loss (FNOL) intake service** that is idempotent and safe by construction: a repeat
report of the same loss returns the first claim's id instead of opening a second, and two distinct
losses are never confused for one. Three `/v1` endpoints, authenticated, immutable-by-design:

| Method | Path | Purpose | Requirements |
| --- | --- | --- | --- |
| `POST` | `/v1/intake` | Submit one FNOL report; decides `Created` vs `MatchedExisting` (or rejects), writes the audit record in the **same unit of work**, returns one claim id + outcome. | FR-01…FR-11, FR-14 |
| `GET` | `/v1/claims/{claimId}` | Read a claim: id, anchor, and its ordered reports. | FR-11 |
| `GET` | `/v1/claims/{claimId}/history` | Reconstruct the claim's audit/intake history. | FR-12, FR-13 |

There is no update or delete endpoint — claims and reports are immutable (BR-05); corrections arrive
as new intake requests that append. The safety invariant is structural, not procedural: the match-key
model (ADR-001) plus atomic compare-and-insert (ADR-002) make over-merge impossible on the happy path,
the no-policy path is advisory audit-only (ADR-006) so two policy-less reports of one loss stay two
claim ids, and the audit write shares the decision's transaction (ADR-005) so the service fails
**closed** — it rejects rather than record an unaudited decision.

## 2. Success dimensions — certified against the running system

All four Phase 0 dimensions are being met in the production (dev) environment at handoff. The KPI
snapshot below is live behavior, not a CI claim: the deploy smoke test's identical-body pair returned
the same claim id (`Created` then `MatchedExisting`), demonstrating idempotency and safety in prod.

| # | Dimension | Phase 0 target | Certified production result | Verdict |
| --- | --- | --- | --- | --- |
| 1 | **Safety** — never merge two distinct losses (HARD FAIL) | **0** incorrect merges; two policy-less reports → two claims | Over-merge rate **= 0**; zero-tolerance alert (A2) armed and silent | ✅ Met |
| 2 | **Idempotency** — repeat report returns the first claim's id | **100%** of in-window, policy-present repeats return the original id | Idempotency **= 100%**; proven live by the smoke-test replay pair | ✅ Met |
| 3 | **Operational efficiency** — fewer duplicates, fewer reconciliation hours | Dup rate ≤ 6%, reconciliation ≤ 70 hrs/mo within 2 months of go-live | **Instrumented, not yet certifiable** — the audit trail that produces the monthly duplicate-rate and reconciliation-hours reports is live and correct; the 2-month steady-state reading is a **client-owned outcome measure**, first full read due after adoption ramp (see §6, quarter-read date) | ⏳ On track, client-owned |
| 4 | **Auditability** — uniform, queryable decision trail (SOC 2) | **100%** of intake/match decisions emit a structured record; 0 claim-integrity exceptions next cycle | Audit-write coverage **= 100%** (verified in CI on every path and watched at zero-tolerance in prod, A1); next SOC 2 cycle Q4 2026 | ✅ Met (service); SOC 2 outcome pending Q4 2026 cycle |

**Honest reading of Dimension 3.** The engagement delivers the *mechanism* for the efficiency win — a
uniform, queryable intake trail from which the duplicate rate (baseline ~12% / ~384/mo), reconciliation
hours (baseline ~141/mo), and conflicting-number incidents (baseline ~210/mo) are measured. It does not
and cannot certify the *outcome* at handoff, because that is a two-calendar-month steady-state reading
against live policyholder traffic, and this engagement ran in a single dev environment. Priya Nadler
owns that reading; the outcomes dashboard is handed over with the quarter-read date on her calendar.

## 3. The one operating constraint — in-memory, non-durable store (ADR-007)

The v1 store is in-memory and non-durable. The client can operate the service **as scoped**: a restart
is a clean, expected event, and the channel fallback covers correctness. But there is **no durable claim
history across a restart** until the durable-store decision is taken. RPO is "since last start." This is
an operating characteristic acknowledged at sign-off, not a defect fixed before Close. It is the gating
decision for HA, multi-instance, and any SLA-backed production — see the durable-store deferral (§4.2)
and the debt log (§8).

## 4. Deferrals — carried forward as deferrals, not done

Each was an explicit HITL scope decision with named confirmation, tracked through every handoff to here.
None is a surprise at Close.

1. **FR-15 late-policy-number reconciliation — deferred (ADR-008).** An inert `IReconciliationHook`
   seam exists with no caller. It is not a live feature: not wired, not monitored, not alerted. Deferral
   confirmed with the sponsor, Priya Nadler. Additive when the durable store lands — not a rewrite.
2. **Durable store — deferred (ADR-007).** v1 is in-memory. No backup/restore/migration exists because
   no database exists. This is the gating decision for HA, multi-instance, and an SLA-backed prod.
   Revisit as the next increment.
3. **Performance validation — deferred to Phase 6 (Performance).** NFR-01/02/11 latency/throughput are
   observe-only; the dashboards watch them but no SLA alert fires. Phase 6 owns turning the observed
   baseline into validated thresholds, and must precede any performance SLA commitment.

## 5. Engagement record — every phase gate and its named sign-off

Recorded in `.sdlc/state.yaml`; gate outcomes in `.sdlc/metrics/gate-log.jsonl`. Every transition
required the automated gate to pass **plus** a named human sign-off — gates report, humans decide.

| Phase | Gate result (pass / fail / manual) | Blocked on first run? | Signed off by |
| --- | --- | --- | --- |
| 0 · Discovery | 10 / 1 / 0 | **Yes** — run 1 blocked on 2 MUST failures (missing `constitution.md`); cleared on re-run | Maya Chen |
| 1 · Requirements | 8 / 2 / 1 | No (2 SHOULD advisories only) | Maya Chen |
| 2 · Design | 10 / 4 / 1 | No (4 SHOULD advisories only) | Maya Chen |
| 3 · Foundation | 8 / 3 / 4 | No (3 SHOULD advisories only) | Rob Feld |
| Build | 2 / 0 / 6 | No | Maya Chen |
| 7 · Documentation | 8 / 6 / 2 | No (6 SHOULD advisories only) | Maya Chen |
| 8 · Deployment | 8 / 2 / 3 | No (2 SHOULD advisories only) | Rob Feld |
| 9 · Monitoring | 10 / 0 / 2 | No | Maya Chen |
| Close | this report + 3 artifacts | — | Priya Nadler (client acceptance) |

The HIGH-risk signature behavior (matching/dedup, spec 0016) rode the full Build loop under a named
sign-off from Wes Carter — the gated review caught an over-merge edge under concurrency *before* it
shipped. Detail in `harness-audit.md` §2.

## 6. Phase reports — the full record, delivered

All phase reports are self-contained HTML in `.sdlc/reports/`, delivered into the client's tooling:

- [Discovery](../../reports/00-discovery-report.html) · [Requirements](../../reports/01-requirements-report.html) · [Design](../../reports/02-design-report.html) · [Foundation](../../reports/03-foundation-report.html)
- [Build](../../reports/build-report.html) · [Documentation](../../reports/07-documentation-report.html) · [Deployment](../../reports/08-deployment-report.html) · [Monitoring](../../reports/09-monitoring-report.html)
- Close: `close-report.html` (generated at the close steering) + this report and its three companions

**Outcomes dashboard.** Re-pointed to client ownership with its caveats intact (single dev
environment; efficiency outcome not yet certifiable). **Quarter-read date on Priya Nadler's calendar:
2026-10-24** — the first full-period reading of the Dimension 3 efficiency metric after the adoption
ramp. Handover recorded in `outcomes-dashboard-handover.md`.

## 7. Metrics history — directional, with the baseline honestly stated

The engagement ran in one dev environment on pod-driven throughput, so these are **directional flow
signals, not a production DORA baseline**. They are reported so the client's incoming team knows what
"normal" looked like under the rails.

| Signal | Across the engagement | Caveat |
| --- | --- | --- |
| Deployment frequency | Every merge to `main` auto-deploys to Azure dev via `deploy-dev` (promote-never-rebuild) | Single environment; no staging/prod tier ships in v1 |
| Lead time (spec → deploy) | Within the merge window — spec, plan, build, gates, merge, deploy in one loop | Compressed pod cadence; not a steady-state team number |
| Change-failure rate | **0** unplanned deploy failures; the one rollback event was the deliberate forced-failure drill | Rollback-to-last-good proven once, by design |
| MTTR | Automatic — `deploy-dev` restores the last good version on a failed health check | Demonstrated in the drill, not in a real incident |
| Accepted-as-is rate | High — most PRs merged without rework after grader + correctness; the notable rework was spec 0016 (over-merge edge caught pre-merge) | Thin sample; pod authorship |
| Review wait | Within cadence throughout; the review-wait tripwire never tripped | WIP cap held |
| Escaped bugs | **0 escaped to production** — the one high-consequence defect (over-merge under concurrency) was caught pre-merge by the HIGH gate | — |

## 8. Debt log — in the client's hands, with owners and dates

| Debt | Origin | Priority | Owner | Resolution timing |
| --- | --- | --- | --- | --- |
| In-memory, non-durable store (RPO = since last start) | ADR-007 | High | Devin Okoro (Client Setup Owner) | With the durable-store decision — next increment. Blocks any real prod SLA. |
| Performance unvalidated (latency/throughput observe-only) | Phase 6 deferral | Medium-High | Devin Okoro | Phase 6 (Performance) — must precede an SLA-backed prod. |
| FR-15 late-policy-number reconciliation (inert `IReconciliationHook`) | ADR-008 | Medium | Devin Okoro | When the durable store lands; the seam exists, so this is additive. |
| Single instance / single environment | Deploy scope | Medium | Devin Okoro | Tied to the durable-store decision — HA needs a shared store first. |
| Dimension 3 efficiency outcome unread | Phase 0 (client-owned) | Tracking | Priya Nadler | First full-period read 2026-10-24 (quarter-read date). |

None of this debt is silent — each item is carried explicitly here and owned by name.

## 9. Who the client calls now

The pod has rolled off; access is revoked and confirmed (`access-revocation-checklist.md`). Ongoing
ownership sits with the client's own team:

- **Service operation, on-call, deploy** — Devin Okoro (Client Setup Owner) and the Harbor Mutual
  Claims Platform on-call rotation. The runbook (`../07-documentation/RUNBOOK.md`) and incident playbook
  (`../09-monitoring/incident-response.md`) are theirs; the two operator reflexes were walked live and
  confirmed: **matching/dedup defect → roll back first**, **suspected secret exposure → rotate first**.
- **Business scope, acceptance, the efficiency outcome** — Priya Nadler.
- **Security, audit-trail, secret rotation** — Renata Vance (Harbor Mutual Information Security).

**A future engagement is a new Phase 0, made in daylight — not a quiet extension of this one.** The
durable-store increment (the gating decision for HA and an SLA-backed prod) is the obvious next body of
work; it would open its own Discovery with its own success criteria, risk-tier map, and rails. The pod
answering questions off the record after this close would be a quiet retainer, and the close means the
close.

## 10. Client acceptance

The engagement is delivered as scoped: three `/v1` endpoints, idempotent and safe by construction, four
success dimensions certified as stated in §2 (Dimensions 1, 2, 4 met in prod; Dimension 3 mechanism
delivered and client-owned for the steady-state reading), the in-memory constraint acknowledged, and
the three deferrals accepted as deferrals.

**Accepted for Harbor Mutual:** Priya Nadler, Claims Operations Manager — 2026-07-24
**Delivered by:** Maya Chen, Pod Lead / engagement owner — 2026-07-24
