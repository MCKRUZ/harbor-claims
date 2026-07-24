# Release Notes — Harbor Claims (FNOL Intake Service)

## Version

- **Version:** v1.0.0
- **Release date:** 2026-07-24
- **Environment:** Azure App Service — dev (the deployed environment for this engagement)
- **Artifact:** promoted from CI (`build-and-test`, `--no-build`); promote-never-rebuild
- **Deploy path:** GitHub Actions `deploy-dev`, on successful CI at merge to `main`

## Summary

Harbor Claims v1.0.0 ships safe, idempotent First-Notice-of-Loss (FNOL) intake. The
service records a loss **once** — a duplicate report of the same loss inside the
168-hour window returns the original claim id rather than opening a second claim — while
guaranteeing that two genuinely distinct losses are **never** collapsed into one. Every
intake decision is written to an immutable audit trail in the same unit of work as the
decision, so a claim's full decision history is reconstructable on demand for SOC 2.

This is the core-safety release. It delivers the product's central promise (a loss is
recorded once, but two losses are never confused for one) as a live, gated,
audited service in dev. It intentionally does **not** include late-policy reconciliation,
a durable data store, or validated performance thresholds — see **Known limitations**.

## New features

Three `/v1` endpoints, live in dev, with contracts exactly as `02-design/api-contracts.md`
§3–4 (documented in `07-documentation/api-docs.md`):

- **`POST /v1/intake`** — records a FNOL. Returns an `IntakeResult`:
  - `outcome: Created` + `isNewClaim: true` for a first report of a loss.
  - `outcome: MatchedExisting` + `isNewClaim: false` for a repeat of the same loss inside
    the 168-hour window, returning the **first** claim's `claimId` (FR-04). Both outcomes
    return `200 OK`; the decision, not resource-creation semantics, is the contract.
  - The match is cross-channel: the same loss reported via Web and Phone in-window resolves
    to one claim id (FR-14).
- **`GET /v1/claims/{claimId}`** — retrieves a claim by id.
- **`GET /v1/claims/{claimId}/history`** — returns the ordered, fixed-field audit records
  for a claim (the SOC 2 decision trail): `decisionOutcome`, `matchKeyComponents`,
  `windowAnchorTimestamp`, `elapsedHoursFromAnchor`, `inWindow`, `ruleVersion`, `specId`,
  and per-record `timestamp`.

Safety and correctness behaviors shipped:

- **Over-merge is impossible by construction.** Distinct losses never collapse
  (over-merge rate 0). The claim id is fixed before any advisory runs.
- **No-policy reports always create a new claim.** Two policy-less reports of the same loss
  produce **two distinct** claim ids — they are never merged (BR-02, enforced by absence of
  a match key on that path, not by a guard). The "possible duplicate" hint for adjusters is
  audit-only and non-binding (FR-10, ADR-006); a failure to compute it degrades to an empty
  list and never blocks intake.
- **Every decision is audited** in its own unit of work; a failed audit write fails the
  intake closed (no silent decisions).
- **Bearer auth on every route.** Unauthenticated requests are rejected `401` with no
  decision and no audit side effect.
- **RFC 9457 problem-details** error responses across the catalog (400/401/404/503/500).

## Bug fixes

First production-track release — there is no prior released version to fix against. Build
closed **0 escaped bugs in dev**. Defects found during Build were fixed within the Build
loop and are not carried here. Two harness/kit issues found during Foundation setup are
tracked outside the service scope and do not affect v1.0.0 runtime behavior.

## Breaking changes

None. This is the initial release; there is no prior consumer contract to break. The API is
URI-versioned (`/v1`), so future changes land under a new version prefix without disturbing
`/v1` consumers.

## Known limitations

These are deliberate v1 scope boundaries, carried forward unchanged from
`07-documentation/phase8-handoff.md` §8. Do not read any of them as a defect.

- **FR-15 late-policy-number reconciliation is NOT in v1 (deferred, ADR-008).** When a
  policy number arrives after a no-policy claim was opened, v1 does **not** reconcile the
  two. The extension seam (`IReconciliationHook`) exists but is **inert — it has no caller**.
  Already-emitted audit candidates plus `ruleVersion` let a future version add reconciliation
  with **no change to the v1 match path**. Deferral is confirmed with Priya Nadler. Do not
  deploy, enable, or document it as a live feature — it is a dormant seam only.
- **The store is in-memory and non-durable (ADR-007).** A restart loses **all** claims and
  audit history. RPO = time since last start; RTO ≤ 60 s to healthy.
  - **Single instance only.** Atomicity is in-process; do **not** scale out. Two instances
    would each hold their own store and could open duplicate claims for one loss, breaking
    the core promise. Scale **up** if needed, never **out**.
  - History that predates the current process lives only in Application Insights (the
    telemetry sink, a durable backstop — not the system of record).
  - The store ports (`IClaimStore` / `IAuditStore`) are shaped so a durable store
    (Azure SQL / Cosmos) drops in behind them with **no change to matching logic**. Durable-
    store selection is a future decision, not part of this release.
- **Performance thresholds (NFR-01/02/11) are NOT load-validated.** Latency and throughput
  targets are **targets, not measured facts**. They are exercised in Phase 6 (Performance)
  with the agreed methods; the S10 load-harness stub is in place for it. This release makes
  **no claim** of validated latency or throughput.

## Upgrade path

Not applicable — initial release, no prior version to upgrade from. Deployment is a direct
replacement of the running dev instance via `deploy-dev` (the artifact is promoted from CI,
never rebuilt at deploy time). Because the store is in-memory, treat every deploy and
rollback as a **data-affecting restart**: in-flight and prior in-memory state is lost when
the instance is replaced. Plan deploy windows accordingly (see
`deployment-checklist.md`).

---

**Prepared by:** Harbor Claims pod — Deployment (Phase 8).
**Release scope authority:** Priya Nadler (Sponsor / Client Product Owner) — scope and
deferrals on record. **Deploy sign-off:** Rob Feld, Setup Owner.
