# Deployment Checklist — Harbor Claims (FNOL Intake Service) v1.0.0

**Target:** Azure App Service, dev environment.
**Strategy:** direct replacement of the single running instance (see note below).
**Deploy mechanism:** GitHub Actions `deploy-dev`, triggered by successful CI on merge to
`main`. The deploy step runs **only** after every blocking gate is green — there is no path
that bypasses the gates, and Deployment must not add one.

> **Why direct replacement, not blue/green or canary:** the v1 store is in-memory and
> non-durable (ADR-007) and the service runs a **single instance** (in-process atomicity).
> Blue/green or canary would run two instances concurrently, which can open duplicate claims
> for one loss and breaks the core safety promise. The pipeline replaces the instance in
> place and relies on the health probe + automatic rollback. Every deploy is therefore a
> **data-affecting restart** — in-memory claims and audit history from the prior process are
> lost (durable history is retained in Application Insights).

---

## 1. Pre-deployment gates

All must be satisfied before the deploy step is allowed to run. Items 1.1–1.5 are enforced
by branch protection and CI; verify them, do not wave them through.

| # | Gate | How to verify | Expected |
| --- | --- | --- | --- |
| 1.1 | **CI hard gates green** — `build-and-test` (gitleaks scan, build, xUnit, coverage floor 80%), `spec-gate`, `grader` (ran), `correctness-review`, `security-review` | `gh pr checks <PR>` / `gh run list --workflow ci` | all five required checks green; correctness not `BLOCK`; security not `HIGH` (or a named `accepted-risk` sign-off on record) |
| 1.2 | **Non-author approving review** | `gh pr view <PR> --json reviews` | ≥ 1 approving review, **not** by the PR author |
| 1.3 | **Code-owner review** | branch-protection `require_code_owner_review: true` | a `CODEOWNERS` owner approved the change |
| 1.4 | **Change merged to `main`** | `gh pr view <PR> --json state,mergedAt` | `state = MERGED` — if not merged, stop; there is nothing to deploy |
| 1.5 | **Service credential present in the client GitHub org vault** | confirm the deploy job resolves the credential from the org vault (dev); Key Vault / App Service settings for the deployed app | credential resolves at deploy time; **nothing in source, nothing in `appsettings*.json`** |
| 1.6 | **Health probe defined** | `GET /health` route exists and is wired as the App Service health-check path | probe configured; pipeline gates rollback on it |
| 1.7 | **Single-instance confirmed** | App Service plan / instance count | **exactly one** instance; scale-out disabled (ADR-007) |
| 1.8 | **App Insights wired** | telemetry/audit sink connection configured for the dev app | App Insights receiving traces; it is the durable backstop for audit history across restarts |

## 2. Pre-deployment configuration & notification

- **Configuration verification:** `IOptionsMonitor<T>` over `appsettings*.json` + environment
  variables. Confirm `ruleVersion` and `specId` are set to the intended rule generation
  (v1.0.0). A rule change is `risk:high` and takes the security gate + named sign-off — not a
  quiet config edit.
- **Notify before deploy:** post the deploy window to the pod channel; give Priya Nadler
  (Sponsor) and the on-call engineer a heads-up. Because a deploy is a data-affecting restart,
  avoid deploying during active intake unless the maintenance window is agreed.
- **Confirm the smoke credential** for post-deploy verification is available for the session
  only (`HARBOR_DEV_CREDENTIAL`, fetched from the org vault — never pasted into a file or log).

## 3. Deployment steps

| # | Action | Expected outcome | How to verify |
| --- | --- | --- | --- |
| 3.1 | Merge the approved PR to `main` (triggers `deploy-dev`) | `deploy-dev` run starts after CI is green | `gh run list --workflow deploy-dev --limit 1` |
| 3.2 | Watch the run | Run reaches the `deploy` job only after `build-and-test`, coverage gate, analyzer gate, `correctness-review`, `security-review` are green | `gh run watch <run-id>` — if any gate is red, the deploy step never runs; fix the gate, do not force past it |
| 3.3 | Deploy the CI-built artifact to Azure dev | App Service instance replaced with the promoted artifact | run log shows deploy step succeeded |

## 4. Post-deployment verification

| # | Check | Command / action | Expected |
| --- | --- | --- | --- |
| 4.1 | **Health** | `curl -s -o /dev/null -w "%{http_code}\n" https://<dev-app-host>/health` | `200` within ~60 s of deploy |
| 4.2 | **Auth enforced** | unauthenticated `POST /v1/intake` | `401` `/problems/unauthorized`, no decision, no audit side effect |
| 4.3 | **Create** | authenticated `POST /v1/intake` with a valid body | `200`, `"outcome":"Created"`, `"isNewClaim":true` |
| 4.4 | **Core safety contract** | re-submit the **identical** body in-window | `200`, **same** `claimId`, `"outcome":"MatchedExisting"`, `"isNewClaim":false` |
| 4.5 | **No-policy safety** | two no-policy reports of the same loss | **two distinct** claim ids (never merged) |
| 4.6 | **Audit trail** | `GET /v1/claims/{claimId}/history` for the 4.3 claim | ordered audit records with the full fixed field set |
| 4.7 | **Monitoring confirmation** | App Insights for the dev app | traces + decision events arriving; no error spike |

Full evidence for 4.1–4.6 is captured in `smoke-test-results.md`. Steps 4.3–4.4 together are
the minimum bar: they prove the product's central promise is live in the deployed environment.

## 5. Rollback procedure

**Roll back if any of:**

- `/health` does not return `200` within ~60 s of deploy (probe failure).
- Any post-deploy smoke check 4.2–4.6 fails.
- Matching/dedup behaves wrongly (duplicate claims for one loss, or a bad merge) — this is
  safety-critical: **roll back first, diagnose second**.

**Automatic (primary):** `deploy-dev` gates on the health probe and **rolls back to the last
good revision** on a failed check. Watch the run — the automatic rollback should already be
firing when the probe fails.

**Manual fallback (if automatic rollback does not complete):**

1. Redeploy the previous known-good revision:
   `az webapp deployment slot swap` / redeploy the prior artifact, or re-run the last good
   `deploy-dev` run for the previous commit.
2. Confirm `/health` returns `200`.
3. Re-run smoke checks 4.3–4.4 (Create → MatchedExisting) to confirm the core contract is live.

> **Restart-aware rollback:** because the store is in-memory, a rollback is a restart — it
> **empties the in-memory store**. Claims and audit history created since the last start are
> lost from the service (durable history remains in App Insights). This is expected under
> ADR-007; plan rollbacks as data-affecting events, not zero-impact reverts.

## 6. Rollback verification (tested)

The `deploy-dev` automatic-rollback path was **proven in Foundation**, not merely documented:
each blocking rail was exercised by a forced red probe/PR, and `deploy-dev` was shown to roll
back to the last good revision on a failed health check (`foundation-report.md` §3, reviewed
by client DevOps). The manual fallback (redeploy previous revision → verify `/health` →
re-run the Create/MatchedExisting pair) mirrors the Deploy procedure in
`07-documentation/RUNBOOK.md` and uses the same verified commands.

> **Scope honesty:** this engagement operates a **single dev environment**. There is no
> separate staging tier; the automatic rollback was validated against the same `deploy-dev`
> pipeline that serves dev. Promotion of this proven flow to the client's higher environments
> is a forward activity (client-side), not a step performed or claimed here.

## 7. Sign-off

| Role | Name | Decision | Date |
| --- | --- | --- | --- |
| Setup Owner (deploy sign-off) | **Rob Feld** | **GO** — gates green, credential present, health probe wired, single-instance confirmed, rollback proven | 2026-07-24 |
| Sponsor / Client Product Owner (scope acceptance) | Priya Nadler | Scope & deferrals on record (FR-15 deferred; in-memory store accepted) | 2026-07-24 |

**Deployment sign-off:** Rob Feld, Setup Owner — 2026-07-24.
