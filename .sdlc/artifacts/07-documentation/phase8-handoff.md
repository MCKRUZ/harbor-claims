# Documentation → Deployment (Phase 8) Handoff — Harbor Claims (FNOL Intake Service)

**Phase:** Documentation (Phase 7) · **Date:** 2026-07-24 · **Pod:** Harbor Claims
**Traces to:** `build/phase7-handoff.md`, `02-design/design-doc.md`, `02-design/api-contracts.md`,
`01-requirements/requirements.md`, `constitution.md`, ADR-001…ADR-008

This is the contract from Documentation into Deployment. It states what documentation now
exists, what Deployment must produce, the deploy/rollback picture already proven, the smoke-test
that defines "it works," and the open items Deployment and Close must carry **without
regressing**.

---

## 1. Documentation inventory — created vs. updated

All Phase 7 required artifacts are **created** and live in `.sdlc/artifacts/07-documentation/`:

| Artifact | Status | Covers |
| --- | --- | --- |
| `README.md` | **Created** | What the service is (FNOL intake, dedup, audit); the plain-language safety contract; the Clean Architecture layer map; prerequisites, local setup, build/run/test, and running the adversarial corpus; configuration overview; contributing + CI gates. |
| `api-docs.md` | **Created** | The three `/v1` endpoints with request/response schemas and examples; the closed outcome set (`Created` / `MatchedExisting`, with `Rejected` audit-only); two-level idempotency (business FR-04 vs transport replay); RFC 9457 error catalog (400/401/404/503/500); auth model; the fixed audit-record field set (verbatim, SOC 2); URI versioning; a verified changelog/diff against the Phase 2 contract (no drift). |
| `RUNBOOK.md` | **Created** | Deploy-dev + auto/manual rollback; `IOptionsMonitor` config reference incl. the `ruleVersion` bump for rule changes; the App Insights telemetry/audit sink; secrets in the client GitHub org vault (none in source); history reconstruction for SOC 2; top-5 failure scenarios mapped to Phase 9 alerts; on-call basics. |
| `phase8-handoff.md` | **Created** | This document. |

**Consistency:** `api-docs.md` was diffed endpoint-by-endpoint against `api-contracts.md` §3–7 —
URL, method, request schema, response schema, auth. **No drift found.** The docs and the design
contract are in lockstep.

---

## 2. Gaps — what could not be documented, and why

| Gap | Why | Owner |
| --- | --- | --- |
| Live latency/throughput numbers (NFR-01/02/11) | **Not validated in Build by design** — exercised in Phase 6 with the agreed methods; the S10 load-harness stub is in place for it. Documented as *targets*, not measured facts. | Performance (Phase 6) evidence feeds a later docs refresh. |
| Concrete Phase 9 alert thresholds | Monitoring is defined in Phase 9. The RUNBOOK names the five failure scenarios each alert must cover; the numeric thresholds are Phase 9's to set. | Monitoring (Phase 9). |
| Durable-store operations (backup/restore/migration) | **N/A in v1** — the store is in-memory (ADR-007). Documented as an explicit non-feature with its operational consequences, not omitted. | Deferred with the durable-store decision. |

No behavioral gap exists: every shipped behavior in `build/phase7-handoff.md` §2 is documented.

---

## 3. Release scope (what Deployment is shipping)

- **Endpoints, live in dev, contracts exactly as `api-contracts.md` §3–4:** `POST /v1/intake`,
  `GET /v1/claims/{claimId}`, `GET /v1/claims/{claimId}/history`.
- **Behavior:** same loss → one claim id within the 168-h window (idempotency 100%); distinct
  losses never collapse (over-merge 0); no-policy reports always new (never merged); every
  decision audited in its own unit of work; RFC 9457 problem-details errors; bearer auth on
  every route.
- **Evidence carried from Build:** 10/10 sections shipped; 10/10 P0 FRs green (P1 FR-10/11/13/14
  also shipped); 92% overall line coverage (floor 80%); 100% on the S3/S4/S5 critical path;
  140-case adversarial corpus green in dev (over-merge 0/140, idempotency 100%); 64-way
  concurrency burst → exactly one claim per key; 0 escaped bugs in dev.
- **Stack/host:** C#/.NET 10 (SDK 10.0.301) on Azure App Service; App Insights telemetry sink;
  GitHub Actions CI/CD.

---

## 4. Deploy pipeline already proven (do not rebuild it)

- **`deploy-dev` ships to Azure dev on merge to the default branch and rolls back on a failed
  health check.** This was proven in Foundation by forcing a red probe PR against each blocking
  rail (`build-and-test`, `spec-gate`, `grader`, `correctness-review`, `security-review`).
- **The deploy step runs only after all blocking gates are green.** Deployment must not add a
  path that bypasses the gates.
- **Dev environment is built from code** (`infra/main.bicep`); **secrets live in the client's
  GitHub org vault — none in source.** The pipeline injects the credential at deploy time.

**Deployment's job is to promote this proven dev flow toward the client's higher environments,
not to re-invent the dev pipeline.**

---

## 5. Rollback plan

- **Automatic:** `deploy-dev` restores the previous healthy release on a failed post-deploy
  health check. Verified in Foundation.
- **Manual fallback:** re-run the last-good pipeline run to redeploy the last-good commit
  (procedure in `RUNBOOK.md` → Rollback).
- **No migrations to reverse** — the v1 store is in-memory; a rollback is a code/image swap only.
- **Restart caveat:** because the store is in-memory, any rollback restart loses in-flight
  state; the documented channel fallback covers correctness during the gap. Deployment must
  account for this when planning promotion windows.

---

## 6. Smoke-test expectations (definition of "it works" post-deploy)

Deployment's `smoke-test-results` must, at minimum, demonstrate all of:

1. **Health:** `GET /health` → `200` within ~60 s of deploy.
2. **Auth is enforced:** an unauthenticated `POST /v1/intake` → `401` `/problems/unauthorized`,
   **no** decision, **no** audit side effect.
3. **Create:** an authenticated `POST /v1/intake` with a valid body → `200`,
   `"outcome":"Created"`, `"isNewClaim":true`.
4. **The core safety contract:** the **identical** body resubmitted in-window → `200`, the
   **same** `claimId`, `"outcome":"MatchedExisting"`, `"isNewClaim":false`.
5. **No-policy safety:** two no-policy reports of the same loss → **two distinct** claim ids
   (never merged).
6. **Audit trail:** `GET /v1/claims/{claimId}/history` returns the ordered audit records with
   the full fixed field set for the claim created in step 3.

Steps 3–4 together are the minimum bar: they prove the product's central promise is live in the
deployed environment. The exact `curl` invocations are in `RUNBOOK.md` → Deployment procedure.

---

## 7. ADR status

All eight ADRs (ADR-001…ADR-008) are **Accepted**. One carries a standing dependency:

- **ADR-008 (deferred late-policy reconciliation seam)** is Accepted; its deferral rests on
  **Priya Nadler's sign-off of the v1 FR-15 deferral (R-07)**, which is confirmed on record. No
  ADR is left open pending a decision.

---

## 8. Open items carried into Phase 8 → Close (do NOT regress)

| ID | Item | Instruction for Deployment / Close |
| --- | --- | --- |
| **FR-15 / R-07** | Late-policy-number reconciliation is **out of v1** (ADR-008). The inert `IReconciliationHook` seam exists (S9, no caller); already-emitted audit candidates + `ruleVersion` let a future version add it with **no v1 match-path change**. | **Do not deploy, enable, or document it as a live feature.** It is a dormant seam only. Deferral confirmed with Priya Nadler. |
| **ADR-007** | The v1 store is **in-memory / non-durable** — state is lost across restarts (RPO = since last start; RTO ≤ 60 s). The store ports are shaped so a durable store (Azure SQL / Cosmos) drops in with no matching change. | Plan promotion windows and rollbacks around data-affecting restarts. **Do not scale out to multiple instances** — atomicity is in-process. Durable-store selection is a future decision, not a Phase 8 task. |
| NFR-01/02/11 | Latency/throughput thresholds are **not** validated at Build. | Phase 6 validates them via the agreed methods (S10 load-harness stub is in place). Do not claim them as met in release notes until Phase 6 evidence exists. |
| Phase 9 alerts | Failure scenarios are enumerated in `RUNBOOK.md`; thresholds are unset. | Phase 9 wires alerts to the five named scenarios. |

---

## 9. What Deployment (Phase 8) must produce

Per the phase spec, Deployment must deliver, at minimum:

1. **`release-notes.md`** — the v1 release scope (§3 above), stated honestly: what shipped, what
   is deferred (FR-15), and the in-memory/non-durable constraint. No claim of validated
   latency/throughput.
2. **`deployment-checklist.md`** — the ordered pre-deploy steps (gates green, credential present
   in the vault, health probe wired, single-instance confirmed) drawn from `RUNBOOK.md`, plus
   the rollback trigger and manual fallback.
3. **`smoke-test-results.md`** — evidence for all six expectations in §6, run against the
   deployed environment, with the actual responses captured.

Keeping these three grounded in the artifacts above — and carrying the FR-15 and in-memory
constraints forward unchanged — is what keeps Phases 8 → Close consistent with everything that
shipped.
