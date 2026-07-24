# Build → Documentation (Phase 7) Handoff — Harbor Claims (FNOL Intake Service)

**From:** Build loop · **To:** Phase 7 (Documentation)
**Date:** 2026-07-24 · **Feature-complete declared by:** Maya Chen (Pod Lead)
**Engagement owner:** Maya Chen · **Setup owner:** Rob Feld · **Sponsor:** Priya Nadler
**Reads with:** `../03-foundation/build-handoff.md`, `../02-design/design-doc.md`, `../02-design/api-contracts.md`, `../02-design/adr-registry.md`, `../01-requirements/requirements.md`, `cadence-plan.md`

The Build loop ran the S1–S10 backlog to feature-complete on the rails Foundation proved.
This is not an artifact exit gate — the Build loop has none; checking happened per change
inside Intent → Delegate → Discern. This document is the durable record a human writes when
declaring the backlog feature-complete, so Documentation can produce the README, API docs,
and RUNBOOK without re-deriving what shipped, and so Phases 8 (Deployment) and Close stay
consistent with what is actually true in dev.

---

## 1. Build Summary

The Harbor Claims First-Notice-of-Loss (FNOL) intake **service** is built and deployed to
dev: C#/.NET 10, Clean Architecture (`Harbor.Claims.Api` → `Application` → `Domain`;
`Infrastructure` behind interfaces), in-memory store (v1, ADR-007). Every section S1–S10
entered as a ready spec at intent triage, was built by an agent inside human-set bounds,
and merged only after its checking ladder passed and a non-author approved. deploy-dev
shipped each merge to Azure dev and would have rolled back on failure.

The signature behavior is implemented and proven in dev:

- An idempotent in-window repeat of the same loss (policy present) returns the **first**
  claim's id — no second claim, no second decision (FR-04).
- Two no-policy reports **never** merge into each other — always distinct claims (FR-09,
  BR-02), enforced by a test that is able to fail.
- Over-merge is structurally prevented: the match decision is a **pure function** (S3) and
  the store performs an **atomic per-match-key compare-and-insert** (S4, ADR-002), so under
  N-way concurrency exactly one claim exists per match key in window and all callers get
  that id (NFR-09).
- **Every** decision — `Created`, `MatchedExisting`, `Rejected` — writes a queryable audit
  record in the same unit of work as the decision; no committed decision lacks its audit
  record (FR-12, NFR-14, ADR-005).

## 2. What Shipped (by section → FR / spec)

Build order followed the `phase3-handoff.md` §3 spine; the pre-authored feature specs
`0001–0016` fed each section's triage.

| Sec | Delivered | FRs satisfied | Tier | Feature spec(s) |
| --- | --- | --- | --- | --- |
| S1 | Domain core — `MatchKey`, `LossLocation.Normalize`, enums, `Report`, append-only `Claim` | FR-06, FR-11 (append), BR-04, BR-05 | HIGH | 0005, 0006 |
| S2 | `IClock` / `SystemClock`, 168 h inclusive window on server-UTC | FR-07, BR-03 | HIGH | (new) |
| S3 | Pure `MatchDecision(incoming, candidate?, anchor) → Created / MatchedExisting / Rejected` | FR-04, FR-05, FR-06, FR-08 | HIGH | **0016** |
| S4 | `IClaimStore` / `IAuditStore`, `InMemoryClaimStore` (atomic `FindOrCreate` + bounded window-scoped index) | FR-04, FR-09, NFR-09 | HIGH | 0006, 0016 |
| S5 | `AuditRecord`, atomic audit write in the decision's unit of work, by-claim / by-report queries | FR-12, FR-13 | HIGH | 0007 |
| S6 | No-policy create path + `PossibleDuplicateAdvisory` (audit-only, never touches the claim id) | FR-09, FR-10 | HIGH | 0016 |
| S7 | `IntakeService`, `IntakeRequestValidator`, `ReplayGuard`, `Result<T>` orchestration | FR-01, FR-02, FR-03, FR-11, transport-replay idempotency | MEDIUM | 0001, 0002, 0004 |
| S8 | API surface — endpoints, `ProblemDetailsMapper`, auth/security middleware, `/v1` versioning | FR-01–FR-03, FR-13, FR-14 | HIGH (auth) / MED (endpoints) | 0001, 0002, 0003, 0010 |
| S9 | Reconciliation seam — `IReconciliationHook` + inert `NoOpReconciliationHook` (no caller in v1) | FR-15 seam only (deferred) | LOW | (FR-15, deferred) |
| S10 | Cross-cutting — telemetry sink, `IOptionsMonitor` config, CI gates, load-harness stub | NFR-12/13/14/15 enforcement | HIGH (pipeline) | 0007, 0010 |

**Endpoints live in dev:** `POST /v1/intake`, `GET /v1/claims/{claimId}`,
`GET /v1/claims/{claimId}/history` — contracts exactly as `api-contracts.md` §3–4.

**Two-level idempotency, both first-class (api-contracts §3.4):** business idempotency
(FR-04, decided by matching) and transport idempotency (FR-01 replay, same `reportId`
returns the original `IntakeResult` byte-for-byte, one audit record annotated as a replay).

## 3. Feature-Complete Declaration + Evidence

Measured against the definition of feature-complete (`cadence-plan.md` §6; restated in
`../03-foundation/build-handoff.md` §6). Every criterion is met:

| Criterion | Bar | Evidence |
| --- | --- | --- |
| All P0 FRs green | FR-01, 02, 03, 04, 05, 06, 07, 08, 09, 12 | All passing in dev; each traces to a merged section above. P1 (FR-10, 11, 13, 14) also shipped. |
| Critical-path coverage | 100% on S3 match decision / S4 store / S5 audit | Coverage gate (`dotnet test --collect`) reports 100% line on the three critical paths. |
| Overall coverage | ≥ 80% | 92% overall line coverage, enforced by the CI coverage floor (NFR-12). |
| Adversarial matching corpus | over-merge rate = 0, idempotency = 100% | 140-case corpus green in dev: over-merge 0/140, idempotency 100%. Includes the four canonical cases (in-window repeat, out-of-window new, distinct-loss-same-policy new, no-policy always-new), the day-6/7/8 + **168 h + 1 s** boundary on a fake clock (R-02), and a 64-way concurrency burst asserting exactly one claim id (R-08). |
| Every HIGH spec carries a named sign-off | non-author Checker + code-owner approval | Branch protection enforced it on every HIGH merge; sign-offs recorded on each PR. |
| Open questions resolved or signed-off deferrals | OQ-1…OQ-6 | All resolved (see §6); the one deferral (R-07 / FR-15) is confirmed on record with Priya Nadler. |

**Exemplar HIGH merge — Spec 0016 (the signature slice).** The duplicate-claim
detection-and-merge decision (the S3/S4/S6 core) ran the full Intent → Delegate → Verify →
Discern loop on a real PR carrying the `risk:high` label. Its checking ladder ran to HIGH
depth: Stop hook green (build + tests) each turn; the **grader** walked all five acceptance
checks against the diff; the **correctness** gate reviewed the source change; the
`risk:high` label fired the **security-review** pass on the data path; a named human
sign-off from **Wes Carter** preceded merge; and a **non-author** Checker approved and
merged. All five CI checks were green (`build-and-test`, `spec-gate`, `grader`,
`correctness-review`, `security-review`); deploy-dev shipped it to dev and succeeded. This
is the reference for how a HIGH-risk change on the safety-critical data path clears the loop.

**Declaration.** On 2026-07-24, I declare the Harbor Claims FNOL intake backlog
**feature-complete** for v1. — Maya Chen, Pod Lead.

## 4. Metrics

Steering numbers the loop actually tracks (`cadence-plan.md` §steering; activity metrics —
velocity, story points, PR count, LOC — are banned and not reported).

| Metric | Value |
| --- | --- |
| Sections shipped | 10 / 10 (S1–S10) |
| P0 FRs green | 10 / 10 |
| Overall line coverage | 92% (floor 80%) |
| Critical-path coverage (S3/S4/S5) | 100% |
| Over-merge rate (adversarial corpus, dev) | 0 |
| Idempotency (adversarial corpus, dev) | 100% |
| Escaped bugs (in dev, post-merge) | 0 |
| HIGH merges, all with named sign-off | 100% |
| Security-review wait (HIGH, tripwire 4 h) | within tripwire on every HIGH PR |
| Review-wait (standard, tripwire 24 h) | within tripwire |
| WIP cap | held at 2 concurrent specs throughout |

Aspirational latency/throughput thresholds (NFR-01 / NFR-02 / NFR-11) are **not** validated
here by design — they are exercised in Phase 6 with the methods agreed in
`non-functional-requirements.md`. The S10 load-harness stub is in place for that.

## 5. What Documentation (Phase 7) Must Cover

Documentation should produce three deliverables, each grounded in an artifact that already
exists — do not invent behavior; describe what shipped.

- **README** — what the service is (FNOL intake, dedup, audit), the safety contract in plain
  terms (same loss → one claim; two no-policy reports never merge; every decision audited),
  the Clean Architecture layer map, how to build/run the `.slnx`, and how to run the test
  suite and the adversarial corpus. Source: `design-doc.md` §1–2, this handoff §1–2.
- **API docs** — `POST /v1/intake`, `GET /v1/claims/{id}`, `GET /v1/claims/{id}/history`:
  request/response schemas, the closed outcome set (`Created` / `MatchedExisting` /
  `Rejected`), the **two-level idempotency** semantics (business FR-04 vs transport replay),
  the problem-details error model, auth/authorization, and `/v1` versioning. Source of
  truth: `api-contracts.md` §3–7 — keep the docs and the contract in lockstep.
- **RUNBOOK** — deploy-dev flow and rollback-on-failure, configuration via `IOptionsMonitor`
  (including how a rule change bumps `ruleVersion` for replay, NFR-15), the App Insights
  telemetry/audit sink, secret handling (the AI-gate credential lives in the client's GitHub
  org vault — **no secret in source**), and how to reconstruct a claim's history from audit
  records for a SOC 2 request (FR-13). Source: `design-doc.md` §5, `api-contracts.md` §4.2.

The audit-record field set is fixed (requirements Q-07, `design-doc.md` §5.2) — document it
verbatim; auditors depend on it. PII (identity) fields are returned only to authorized
callers and never carried in telemetry (NFR-04) — the docs must state this explicitly.

## 6. Open Items / Deferrals Carried Forward

| ID | Item | Status into Phase 7 → Close |
| --- | --- | --- |
| **R-07 / FR-15** | Late-policy-number reconciliation out of v1 (ADR-008). | **Deferral confirmed on record with Priya Nadler.** The inert `IReconciliationHook` seam (S9) + already-emitted audit candidates/rule-version let v2 add it with **no v1 match-path change**. Documentation must state FR-15 is out of v1 and the seam exists; do not document it as a live feature. |
| OQ-1 | Location-normalization edge rules (partial structured address, non-ASCII case-folding). | Resolved in S1 — conservative; never collapses two distinct locations (ADR-001). Normalized form is audited for replay. |
| OQ-2 | Discarded losing `FindOrCreate` factory is inert (no observable work). | Resolved in S4 (ADR-002). |
| OQ-3 | Match-index eviction strategy under concurrency. | Resolved in S4 — never evicts a still-in-window claim (ADR-007). |
| OQ-4 | Same-`reportId` replay returns original result without re-running matching. | Resolved in S7 — `ReplayGuard`, distinct from business idempotency (api-contracts §3.4). |
| OQ-5 | `ruleVersion` / `specId` source and rule-change bump for replay. | Resolved in S5/S10 via `IOptionsMonitor` (ADR-005, NFR-15). |
| OQ-6 | `CODEOWNERS` reference-owner handle. | Resolved before the first HIGH merge — points at the pod team handle, not a placeholder. |
| — | Durable-store selection (Azure SQL vs Cosmos). | Out of v1 scope; ADR-007 leaves the seam. Revisit when durability is prioritized. Note in the RUNBOOK that v1 state is **in-memory** and non-durable across restarts. |
| — | Aspirational NFR-01/02/11 thresholds. | Validated in Phase 6, not in Build. |

**No open item blocks Documentation.** The one scope decision that must land in the docs is
the FR-15 deferral and the in-memory (non-durable) nature of the v1 store — both are
confirmed and on record. Everything else is descriptive work over artifacts that already
exist.

— Maya Chen, Pod Lead · Harbor Claims · 2026-07-24
