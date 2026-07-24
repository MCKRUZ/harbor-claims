# Harbor Claims — Operations Runbook

**Audience:** the on-call engineer. Assume you are reading this at 3am, mid-incident, seeing
this system for the first time. Every procedure below is numbered, copy-pasteable, and tells
you how to verify each step and what to do if it fails. Do not improvise around it.

**The one thing to know first:** the v1 store is **in-memory and non-durable**. A restart
loses all claims and audit history. This is by design (ADR-007) and the channel fallback covers
correctness during an outage — but it changes how you think about restarts and rollbacks. See
[In-memory store — operational consequences](#in-memory-store--operational-consequences).

---

## Service at a glance

| Property | Value |
| --- | --- |
| Runtime | C# / .NET 10 (SDK pinned 10.0.301) |
| Host | Azure App Service (dev environment) |
| Deploy | GitHub Actions `deploy-dev`, on merge to the default branch |
| Store | In-memory, non-durable (RPO = since last start; RTO ≤ 60 s to healthy) |
| Telemetry / audit sink | Azure Application Insights |
| Secrets | Client's **GitHub org vault** (dev); **no secret in source** |
| Config | `IOptionsMonitor<T>` over `appsettings*.json` + environment variables |
| Endpoints | `POST /v1/intake`, `GET /v1/claims/{id}`, `GET /v1/claims/{id}/history` |

---

## Deployment procedure (deploy-dev)

Deployment is **not** manual. It runs from CI on merge. Do not `dotnet publish` to App Service
by hand — you will bypass the gates and the rollback safety net.

### Deploy

1. **Confirm the change is merged to the default branch.**
   ```bash
   gh pr view <PR> --json state,mergedAt
   ```
   Verify: `state = MERGED`. If not merged, stop — there is nothing to deploy.

2. **Watch the `deploy-dev` run.**
   ```bash
   gh run list --workflow deploy-dev --limit 1
   gh run watch <run-id>
   ```
   Verify: the run reaches `deploy` after `build-and-test`, the coverage gate, the analyzer
   gate, `correctness-review`, and `security-review` are all green. If any gate is red, the
   deploy step never runs — fix the gate, do not force past it.

3. **Confirm the deployed instance is healthy.**
   ```bash
   curl -s -o /dev/null -w "%{http_code}\n" https://<dev-app-host>/health
   ```
   Verify: `200`. If it does not return `200` within ~60 s, the pipeline's automatic rollback
   should already be firing (see below); watch the run.

4. **Smoke-test one intake round-trip** (needs a valid dev credential — see
   [Secrets](#secrets-and-the-service-credential)):
   ```bash
   curl -s https://<dev-app-host>/v1/intake \
     -H "Authorization: Bearer $HARBOR_DEV_CREDENTIAL" \
     -H "Content-Type: application/json" \
     -d '{"channel":"Web","policyNumber":"HM-SMOKE-1","lossDate":"2026-07-20",
          "lossLocation":{"postalCode":"04101"},"lossType":"Water",
          "reporterIdentity":{"name":"smoke","role":"Policyholder"}}'
   ```
   Verify: `200` with `"outcome":"Created"`. Re-run the **identical** body — verify the second
   call returns the **same** `claimId` with `"outcome":"MatchedExisting"`. That single pair
   proves the core safety contract is live.

### Rollback (automatic, with a manual fallback)

The `deploy-dev` pipeline **rolls back automatically on a failed post-deploy health check** —
this was proven in Foundation by forcing a red probe. In most cases you do nothing; the previous
healthy release is restored.

If you must roll back **manually** (e.g. a bad release that passes health but is behaviourally
wrong):

1. **Identify the last-good release.**
   ```bash
   gh run list --workflow deploy-dev --limit 10
   ```
   Verify: note the run id and commit of the last run whose smoke-test round-trip you trust.

2. **Re-deploy the last-good commit** by re-running its pipeline:
   ```bash
   gh run rerun <last-good-run-id>
   ```
   Verify: the run goes green and step 3–4 of [Deploy](#deploy) pass against the dev host.

3. **Because the store is in-memory, a rollback restart loses in-flight state.** After rollback,
   confirm the channel fallback absorbed the gap (see the store section) and that no
   duplicate-claim risk was introduced during the window — spot-check with a `history` read on
   a claim created just before the incident.

> There are no database migrations to reverse in v1 — the store is in-memory. A rollback is a
> code/image swap only.

---

## Configuration reference

All configuration is strongly-typed via `IOptionsMonitor<T>`, layered
`appsettings.json` → `appsettings.Development.json` → environment variables. **No secret lives in
any of these files** — secrets are fetched at runtime.

| Setting | Valid values | Default | Description |
| --- | --- | --- | --- |
| Window length | duration (hours) | **168 h** | The dedup window. Fixed by policy (BR-03); externalized only as a test seam. Changing it changes matching semantics — treat as a breaking change (bump `ruleVersion`, see below). |
| `ruleVersion` | semver string | `1.0.0` | Version of the matching rule set. Stamped on every audit record. **Bump it whenever matching behavior changes** (see [Rule changes](#rule-changes-and-ruleversion)). |
| `specId` | string | `harbor-claims-v1` | Spec identity stamped on every audit record for traceability/replay. |
| Match-index retention bounds | count / duration | working set (~750 claims/week) | Keeps the in-window match index bounded. Entries older than the window are evicted from the *match index* only; the claim-by-id map retains the v1 history set for reads. |
| Auth settings | issuer, audience, allowed origins | env-specific | Bearer validation + CORS allowlist (explicit channel origins; never wildcard). |

To read the currently-live values on the dev host, inspect App Service application settings:
```bash
az webapp config appsettings list --name <dev-app-name> --resource-group <rg> -o table
```

### Rule changes and `ruleVersion`

The matching rules are the safety-critical core. When a rule changes (window length, match-key
composition, normalization), you **must**:

1. Bump `ruleVersion` in configuration (e.g. `1.0.0` → `1.1.0`).
2. Deploy through the normal gated pipeline (rule changes are `risk:high` — named sign-off +
   non-author checker required).
3. Verify a fresh intake writes an audit record carrying the **new** `ruleVersion`:
   ```bash
   curl -s https://<dev-app-host>/v1/claims/<claimId>/history \
     -H "Authorization: Bearer $HARBOR_DEV_CREDENTIAL" | grep ruleVersion
   ```

Because every audit record records the `ruleVersion` and `specId` that made its decision, a
past decision remains **replayable** against the exact rules that produced it — the version
bump is what keeps that history honest.

---

## Secrets and the service credential

- The bearer **service credential** and any other secret live in the **client's GitHub org
  vault** (dev) and Azure Key Vault / App Service settings (deployed). **Nothing is committed to
  source and nothing is in `appsettings*.json`.**
- The pipeline injects the credential at deploy time; the running app reads it from its
  environment. Never paste a credential into a config file, a PR, a log line, or this runbook.
- For local smoke tests, export the dev credential into your shell for the session only:
  ```bash
  export HARBOR_DEV_CREDENTIAL="$(<fetch from the org vault>)"
  ```
- **If a credential is exposed:** rotate it in the vault immediately, redeploy so instances pick
  up the new value, and check Application Insights for any use of the old credential.

---

## Common operations

- **Restart the service:** `az webapp restart --name <dev-app-name> --resource-group <rg>`.
  Verify `/health` returns `200`. **Remember:** a restart empties the in-memory store — see the
  next section before you restart during business hours.
- **Scale:** v1 is designed for a single logical writer per match key; the store's atomicity is
  in-process. **Do not scale out to multiple instances** without the durable store (ADR-007) —
  two instances would each hold their own in-memory store and could open duplicate claims for
  one loss, breaking the core promise. Scale **up** (bigger instance) if needed; do not scale
  **out**.
- **Database migration:** none in v1 (no database).
- **Reconstruct a claim's history (SOC 2 request):** see below.

---

## Reconstructing a claim's history (SOC 2 / audit request)

Every decision wrote a fixed-field audit record in the same unit of work as the decision. To
answer "show me the full decision trail for claim X":

```bash
curl -s https://<dev-app-host>/v1/claims/<claimId>/history \
  -H "Authorization: Bearer $HARBOR_DEV_CREDENTIAL"
```

The response is the ordered list of audit records, each with `decisionOutcome`,
`matchKeyComponents`, `windowAnchorTimestamp`, `elapsedHoursFromAnchor`, `inWindow`,
`ruleVersion`, `specId`, and its own `timestamp` (full field set in
[`api-docs.md`](./api-docs.md)). This is the SOC 2 decision trail — hand it over as-is.

> **Caveat (v1):** because the store is in-memory, history only covers claims created **since
> the last restart**. For a request spanning a restart, cross-reference **Application Insights**,
> the telemetry sink, which retains the emitted decision events beyond process lifetime. App
> Insights is a *sink*, not the system of record — but it is your durable backstop for history
> that predates the current process.

---

## Failure scenarios (top 5)

Each maps to an alert to be wired in Phase 9 monitoring.

### 1. `503 /problems/audit-unavailable` on intake
**Meaning:** the audit store could not be written, so the decision was **refused** (no
decision commits without its audit record). This is the system protecting the SOC 2 invariant,
not losing data.
**Diagnose:** check App Insights for audit-write failures; check store/host health.
**Resolve:** callers may **safely retry** — no decision was made. Restore the audit path; the
503s clear on their own. **Phase 9 alert:** rate of `/problems/audit-unavailable`.

### 2. Duplicate claims for one loss (over-merge failure's opposite — under-merge)
**Meaning:** two claim ids for what should be one loss. Almost always caused by **running more
than one instance** (each with its own in-memory store), or a config change to the window/match
key.
**Diagnose:** confirm instance count = 1; diff live `ruleVersion` against expected; pull both
claims' `history` and compare `matchKeyComponents`.
**Resolve:** scale back to a single instance; if a rule regressed, roll back. **Phase 9 alert:**
instance-count > 1; over-merge/under-merge rate from the corpus canary.

### 3. `401` storm on all endpoints
**Meaning:** a bad or rotated credential, or misconfigured auth settings.
**Diagnose:** confirm the deployed credential matches the vault; check auth issuer/audience
config.
**Resolve:** redeploy with the correct credential from the vault. **Phase 9 alert:** spike in
`/problems/unauthorized`.

### 4. Service unhealthy after deploy
**Meaning:** `/health` not returning `200`; the pipeline's auto-rollback should be firing.
**Diagnose:** `gh run watch` the `deploy-dev` run; check App Service logs.
**Resolve:** let auto-rollback complete; if it does not, [manual rollback](#rollback-automatic-with-a-manual-fallback).
**Phase 9 alert:** health-probe failure post-deploy.

### 5. Data gone after a restart
**Meaning:** expected — the store is in-memory. Claims/history created before the restart are no
longer readable from the service.
**Diagnose:** confirm a restart/redeploy happened (App Service event log).
**Resolve:** use App Insights for pre-restart history; confirm the channel fallback covered
correctness during the gap. **Phase 9 alert:** unexpected process restart. **Permanent fix:** the
durable store (ADR-007) — carried to a future version.

---

## In-memory store — operational consequences

- **A restart loses all claims and audit history.** RPO = time since last start; RTO ≤ 60 s to
  healthy.
- **Do not run more than one instance.** Atomicity is in-process; two instances can each open a
  claim for the same loss.
- **History that predates the current process** lives only in App Insights (the sink), not in
  the service.
- **The fix is scoped, not open-ended:** the store ports (`IClaimStore` / `IAuditStore`) are
  shaped so a durable store (Azure SQL / Cosmos) drops in behind them with **no change to
  matching logic** (ADR-007). Until then, treat restarts as data-affecting events.

---

## Escalation

- **Matching/dedup behaving wrongly** (duplicates, bad merges): this is safety-critical. Roll
  back first, diagnose second. Loop in the pod's named HIGH-risk sign-off owner.
- **Suspected secret exposure:** rotate in the vault immediately, redeploy, audit App Insights —
  security takes priority over all other work.
- **Anything you cannot resolve from this runbook:** capture the App Insights operation id and
  the `deploy-dev` run id before escalating — they are the two handles that make the incident
  reconstructable.
