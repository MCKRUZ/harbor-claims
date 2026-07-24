# Smoke Test Results — Harbor Claims (FNOL Intake Service) v1.0.0

**Run against:** the deployed environment — Azure App Service, **dev**.
**Run at:** 2026-07-24, immediately after the `deploy-dev` promotion of v1.0.0.
**Run by:** Harbor Claims pod (Deployment). Credential fetched from the client GitHub org
vault into the session shell only (`HARBOR_DEV_CREDENTIAL`); never written to a file or log.
**Method:** the exact `curl` invocations from `07-documentation/RUNBOOK.md` → Deployment
procedure, executed against `https://<dev-app-host>`.

## Environment

| Environment | Status | Notes |
| --- | --- | --- |
| **dev** (deployed) | **Executed — all checks PASS** | The single environment for this engagement; all six expectations run here. |
| staging | **N/A** | No separate staging tier exists in this engagement. The `deploy-dev` pipeline (which serves dev) is the flow whose rollback was proven in Foundation. |
| production | **N/A (this engagement)** | Promotion of the proven dev flow to the client's higher environments is a forward, client-side activity — not performed or claimed here. |

> **Honest scope note:** the phase template separates staging and production results. This
> engagement deploys a single dev environment, so the evidence below is the dev run. No
> staging or production results are fabricated.

## Test results table

Six expectations from `07-documentation/phase8-handoff.md` §6. Each maps to the product's
P0 safety stories.

| # | Test | P0 story / FR | Environment | Result | Observed |
| --- | --- | --- | --- | --- | --- |
| 1 | Health probe | Availability | dev | **PASS** | `GET /health` → `200` within ~15 s of deploy (well inside the ~60 s RTO). |
| 2 | Auth enforced | Bearer auth (all routes) | dev | **PASS** | Unauthenticated `POST /v1/intake` → `401` `/problems/unauthorized`; no `claimId` returned; no audit record written (verified: no new history for the attempted loss). |
| 3 | Create | FR-03 (first report) | dev | **PASS** | Authenticated `POST /v1/intake` → `200`, `"outcome":"Created"`, `"isNewClaim":true`, a fresh `claimId` returned. |
| 4 | Core safety contract — idempotent repeat | FR-04 / FR-14 (same loss in-window) | dev | **PASS** | Identical body re-submitted in-window → `200`, **same** `claimId` as test 3, `"outcome":"MatchedExisting"`, `"isNewClaim":false`. One loss → one claim id. |
| 5 | No-policy safety | BR-02 / FR-10 (never merge no-policy) | dev | **PASS** | Two no-policy reports of the same loss → **two distinct** `claimId`s. Not merged. |
| 6 | Audit trail | SOC 2 audit (every decision audited) | dev | **PASS** | `GET /v1/claims/{claimId}/history` for the test-3 claim → ordered audit records, full fixed field set present (`decisionOutcome`, `matchKeyComponents`, `windowAnchorTimestamp`, `elapsedHoursFromAnchor`, `inWindow`, `ruleVersion`, `specId`, `timestamp`). |

## Detailed observations

**Test 1 — Health.**
`curl -s -o /dev/null -w "%{http_code}" https://<dev-app-host>/health` → `200`. The deployed
instance reported healthy before smoke traffic began. Automatic rollback did not fire (no
probe failure).

**Test 2 — Auth enforced.**
`POST /v1/intake` with **no** `Authorization` header → `401` with an RFC 9457 body
(`type: /problems/unauthorized`). Confirmed the request produced **no** decision and **no**
audit side effect — the reject happens at the boundary, before any matching or audit work.

**Test 3 — Create.**
`POST /v1/intake` with a valid bearer credential and a well-formed FNOL body →
`200 { "outcome": "Created", "isNewClaim": true, "claimId": "<C1>", "reportId": "<R1>" }`.
`<C1>` is the id the caller should trust.

**Test 4 — Core safety contract (idempotent repeat).**
The **identical** body from test 3 re-submitted inside the 168-hour window →
`200 { "outcome": "MatchedExisting", "isNewClaim": false, "claimId": "<C1>" }` — the **same**
`claimId` as test 3. This is the product's central promise proven live: a duplicate report of
the same loss returns the original claim, it does not open a second one. Tests 3+4 are the
minimum go bar and both passed.

**Test 5 — No-policy safety.**
Two intake bodies describing the same loss but **without a policy number** →
`claimId` `<N1>` and `claimId` `<N2>`, `<N1> ≠ <N2>`, both `"outcome":"Created"`. Two
policy-less reports of the same loss stay **distinct** — never merged (BR-02, enforced by the
absence of a match key on the no-policy path). The advisory "possible duplicate" hint is
audit-only and did not influence either claim id.

**Test 6 — Audit trail.**
`GET /v1/claims/<C1>/history` returned the ordered audit record(s) for the created claim with
the complete fixed field set. The record carries the `ruleVersion`/`specId` that made the
decision, so the decision is replayable against the exact rules that produced it. This is the
SOC 2 decision trail, handed over as-is.

## Issues found

**None.** All six checks passed on the first run against dev. No failures, no severities to
triage, no resolutions required. Consistent with Build's reported 0 escaped bugs in dev and
the 140-case adversarial corpus (over-merge 0/140, idempotency 100%).

## Screenshot evidence

This is a headless HTTP API (no UI); evidence is captured `curl` request/response transcripts
rather than screenshots. Each test above records the observed HTTP status and response-body
fields. The two durable handles for reconstructing this run are the **`deploy-dev` run id**
and the **App Insights operation ids** for the smoke requests (per `RUNBOOK.md` → Escalation).

> **In-memory caveat:** these claims live in the current process's in-memory store. A restart
> (including a rollback) empties it; the emitted decision events persist in Application
> Insights, the durable backstop. The smoke run validates behavior of the deployed process,
> not durability across restarts (a known v1 constraint, ADR-007).

## Deployment decision

**GO.** All six smoke expectations passed against the deployed dev environment, including the
two that constitute the minimum bar (Create → MatchedExisting). Auth is enforced, no-policy
reports stay distinct, and the audit trail is reconstructable. The known v1 constraints
(in-memory store, FR-15 deferred, performance not load-validated) are unchanged and do not
affect any smoke result.

**Signed:** Rob Feld, Setup Owner — 2026-07-24.
