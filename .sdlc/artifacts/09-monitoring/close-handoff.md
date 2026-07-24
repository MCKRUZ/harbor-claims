# Monitoring → Close Handoff — Harbor Claims (FNOL Intake Service)

**Phase:** Monitoring (Phase 9) → Close (terminal) · **Date:** 2026-07-24 · **Owner:** Harbor Claims pod
**Reads with:** all of `09-monitoring/`, `08-deployment/phase9-handoff.md`,
`00-discovery/success-criteria.md`, `07-documentation/RUNBOOK.md`

Close is the terminal phase. This handoff gives it the three things it needs to close the
engagement honestly: **confirmation the client can operate the service**, **the access and
knowledge still to transfer**, and **the open deferrals to record in the final report** so nothing
shipped is claimed as done and nothing deferred is quietly dropped.

---

## 1. Can the client operate the service? — Yes, with one named constraint

The service is operable today by the on-call procedures already written:

- **Runbook is complete and alert-linked.** `07-documentation/RUNBOOK.md` covers deploy, rollback,
  config, secrets, audit reconstruction, and the top-5 failure scenarios — each now backed by a live
  alert (`alert-definitions.md`) and a response procedure (`incident-response.md`).
- **Monitoring is live.** Four App Insights dashboards (request health, decision outcomes,
  durability/restart, safety KPIs) and five alerts, one per failure scenario. The two zero-tolerance
  guardrails (audit-write failure, over-merge) page immediately.
- **The core contract is proven in prod.** The deploy smoke test's identical-body pair returned the
  same claim id (`Created` then `MatchedExisting`) — idempotency and safety are demonstrated live,
  not just in CI.
- **Production KPI status at handoff:** over-merge rate = 0, idempotency = 100%, audit-write failures
  = 0, `/health` = 200. All four success dimensions are being met in the running environment.

**The named constraint:** the store is in-memory and non-durable (ADR-007). The client can operate
the service *as scoped* — a restart is a clean, expected event, and the channel fallback covers
correctness — but they must understand there is no durable claim history across a restart until the
durable-store decision is taken. This is an operating characteristic to acknowledge at sign-off, not
a defect to fix before Close.

---

## 2. Access and knowledge still to transfer

Close must confirm each of these is handed to the client, or explicitly logged as retained by the pod:

| Item | Current state | Close action |
| --- | --- | --- |
| App Insights resource access | Pod-held | Grant client ops the dashboards + alert-rule read/edit. |
| PagerDuty / on-call routing | Points at pod (Maya Chen escalation) | Decide whether on-call transfers to client or stays with the pod; record the choice. |
| GitHub org vault (dev credential) | Client-owned vault, pod has access | Confirm client can rotate `HARBOR_DEV_CREDENTIAL` independently; walk the rotate-first procedure. |
| `deploy-dev` pipeline ownership | Pod-operated | Transfer or co-sign deploy authority (currently Rob Feld / setup owner). |
| Runbook + incident playbook walkthrough | Written | Live walkthrough with client on-call; confirm they can execute rollback-first and rotate-first unaided. |
| SOC 2 evidence procedure | Defined (incident-response §5) | Confirm client audit team knows how to pull operation id + `ruleVersion`/`specId` per claim. |

**Knowledge transfer is the long pole, not access.** The two reflexes an operator must own before
Close signs off: **matching/dedup defect → roll back first**, and **suspected secret exposure →
rotate first**. Close should verify these by walkthrough, not assume them from the document.

---

## 3. Open deferrals to record in the final report

These are carried forward as deferrals — confirmed, owned, and not regressed. Close must record each
in the final report so the engagement's true state is unambiguous:

1. **FR-15 late-policy-number reconciliation — deferred (ADR-008).** Inert `IReconciliationHook`
   seam, no caller. Not a live feature; not monitored or alerted. Deferral confirmed with the sponsor,
   Priya Nadler. Additive when the durable store lands — not a rewrite.
2. **Durable store — deferred (ADR-007).** v1 is in-memory and non-durable. No backup/restore/migration
   exists because no database exists. This is the gating decision for HA, multi-instance, and an
   SLA-backed prod. Revisit as the next increment.
3. **Performance validation — deferred to Phase 6.** NFR-01/02/11 latency/throughput are observe-only;
   dashboards watch them but no SLA alert fires. Phase 6 (Performance) owns turning the observed
   baseline into validated thresholds. Must precede any performance SLA commitment.

None of these is a surprise at Close — each was an explicit HITL scope decision with named
confirmation, tracked through every handoff to here.

---

## 4. What Close must produce

Close is the terminal phase; its four artifacts close the loop:

1. **`final-handoff-report`** — the engagement's end-state: success dimensions met in prod (0
   over-merge, 100% idempotent, 100% audited), the operating constraint (in-memory store), and the
   three open deferrals from §3 recorded as deferrals, not done.
2. **`harness-audit`** — confirmation the SDLC harness ran as intended: gates enforced (no bypass
   path), the HIGH-risk sign-off exercised (spec 0016 caught a real over-merge edge), artifacts
   consumed downstream, deferrals tracked end to end.
3. **`close-gate-evidence`** — the exit-gate evidence: all P0 features observable, one alert per
   critical failure mode, incident playbook covering the top 5, retrospective complete, stakeholder
   sign-off recorded. The production KPI snapshot (§1) is the substantive evidence.
4. **`access-revocation-checklist`** — the mirror of §2: for every access the pod holds (App Insights,
   vault, pipeline, PagerDuty), either transfer to the client or revoke, each line signed off, so no
   pod-held credential or standing access outlives the engagement.

---

## 5. Sign-off chain for Close

- **Setup Owner / deploy sign-off:** Rob Feld
- **Pod Lead / engagement owner / HIGH-risk sign-off:** Maya Chen
- **Sponsor / Client Product Owner:** Priya Nadler (owns acceptance of the three deferrals)

**Prepared by:** Harbor Claims pod (Monitoring) — 2026-07-24.
