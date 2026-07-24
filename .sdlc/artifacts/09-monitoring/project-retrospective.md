# Project Retrospective — Harbor Claims (FNOL Intake Service)

**Phase:** Monitoring (Phase 9) · **Date:** 2026-07-24 · **Owner:** Harbor Claims pod
**Scope:** the whole engagement, Discovery (Phase 0) through Monitoring (Phase 9).
**Reads with:** `00-discovery/success-criteria.md`, `03-foundation/risk-tier-map.md`, the ADR set,
`08-deployment/phase9-handoff.md`

This is the engagement retrospective — the most important Phase 9 artifact regardless of project
type. It records what the method delivered, what went well, what to improve, and the deferrals we
are carrying into the final report **as deferrals, not as done.** No platitudes; specifics only.

## What the method delivered

A first-notice-of-loss intake service that is **idempotent and safe by construction**:

- **0 over-merge.** Two distinct losses are never confused for one claim (BR-01, Constitution
  Principle 1). Enforced by the match-key model (ADR-001) and atomic compare-and-insert (ADR-002),
  proven test-first, and now watched in prod at zero-tolerance (`alert-definitions.md` A2).
- **100% idempotent intake.** A same-loss-in-window repeat returns the original claim id
  (`MatchedExisting`) — verified live by the deploy smoke test's identical-body pair.
- **100% audited.** Every intake decision — Created, MatchedExisting, Rejected (advisory) — emits a
  structured, queryable record carrying `decisionOutcome`, `matchKeyComponents`, `ruleVersion`,
  `specId` (Principle 4, Dimension 4). This is what closes the two Q4 2025 SOC 2 exceptions.
- **Expected failures are values, not exceptions.** Validation and business-rule rejections surface
  through `Result<T>`; exceptions are reserved for genuine faults (Principle 2).

## What went well — with specifics

- **The HIGH-risk tiering paid for itself.** The risk-tier map put the matching decision, the store,
  the no-policy path, and the audit unit-of-work at HIGH, which forced named sign-off + non-author
  checker on exactly the code where a defect is unrecoverable. The most valuable single instance was
  **spec 0016**, the HIGH-risk matching/dedup loop: the gated review caught an over-merge edge case
  under concurrency *before* it shipped, which is the failure this product most exists to prevent.
- **Audit-in-the-decision-unit-of-work (ADR-005).** Writing the audit record inside the same unit of
  work as the decision made "every action auditable" a structural guarantee, not a discipline. Under
  A1 the service fails *closed* — it would rather reject than write an unaudited decision.
- **Advisory no-policy path (ADR-006).** Modeling policy-less reports as advisory audit-only, never
  merged, kept the safety invariant clean: two policy-less reports of one loss stay two claim ids.
- **Promote-never-rebuild deploy.** Deployment promoted the exact CI-built artifact behind gates that
  cannot be bypassed; smoke test proved the idempotency contract live in one identical-body pair.

## What didn't — honest, no blame

- **The in-memory store (ADR-007) is the sharpest edge.** It was the right v1 scope decision, but it
  means a restart loses all claims and history. Every downstream artifact — runbook, deploy strategy
  (single instance, direct replacement), monitoring (D3, A5) — had to bend around it. It is
  correct-for-v1 and genuinely limiting at the same time.
- **Performance was never validated.** NFR-01/02/11 targets exist but Phase 6 load validation was
  deferred, so latency/throughput ship as observe-only. We can watch them; we cannot yet alert on
  them. That is an honest gap, not a hidden one.
- **Single environment.** There is one dev App Service and one App Insights resource. "Production"
  here is the dev environment for the engagement — there is no separate prod to promote into.

## SDLC phase-by-phase review

| Phase | Added value? | Gate caught issues? | Artifacts referenced later? |
| --- | --- | --- | --- |
| 0 Discovery | High — success-criteria's four dimensions became the alert baselines verbatim. | HITL scope gate held. | success-criteria referenced through Phase 9. |
| 1 Requirements | High — FR/NFR split let FR-15 be deferred cleanly. | — | NFRs referenced (unvalidated) in monitoring. |
| 2 Design (ADRs) | Very high — the 8 ADRs are the spine of every later decision. | Design review. | ADR-001/002/005/006/007/008 all cited in Ph 9. |
| 3 Foundation | High — risk-tier map drove agent permissions and sign-off depth. | Risk tiering. | risk-tier-map cited in retro + incident escalation. |
| (build) | High — test-first held; spec 0016 gate caught the over-merge edge. | **Yes — spec 0016 HIGH-risk loop.** | — |
| 7 Documentation | High — RUNBOOK is the backbone of incident-response. | Doc review. | RUNBOOK referenced by every Ph 9 alert. |
| 8 Deployment | High — gated promote, automatic rollback, live smoke proof. | Deploy gates (coverage, analyzer, correctness, security). | phase9-handoff drove all of Phase 9. |
| 9 Monitoring | Proves the criteria in prod; carries the deferrals to Close. | Exit gate. | Feeds Close. |

**Which gates were real vs rubber-stamped:** the HIGH-risk sign-off on spec 0016 was the highest-value
gate and demonstrably caught a defect. The coverage/analyzer/security gates in `deploy-dev` were
enforced (no bypass path) and green. No gate was rubber-stamped; the scope-cut decisions (FR-15,
durable store, Phase 6) were explicit HITL calls with named confirmation, not silent drops.

**Which artifacts were written and never read:** none material — the handoff chain (each phaseN-handoff)
was consistently the entry point for the next phase, which is the strongest signal the artifacts
earned their cost.

## Technical debt log

| Debt | Origin | Priority | Suggested resolution timing |
| --- | --- | --- | --- |
| In-memory, non-durable store (RPO = since last start) | ADR-007 | High | With the durable-store decision — next engagement increment. Blocks any real prod SLA. |
| Performance unvalidated (latency/throughput observe-only) | Phase 6 deferral | Medium-High | Phase 6 (Performance) — must precede an SLA-backed prod. |
| FR-15 late-policy-number reconciliation (inert `IReconciliationHook`, no caller) | ADR-008 | Medium | When the durable store lands; the seam exists so this is additive, not a rewrite. |
| Single instance / single environment | Deploy scope | Medium | Tied to the durable-store decision — HA needs a shared store first. |

None of this debt is silent: each item is carried explicitly into the Close final report.

## Patterns to reuse

- **Tier risk before writing code, and make the tier drive sign-off depth.** The risk-tier map is
  the single highest-leverage artifact — reuse it on every safety-critical build.
- **Put the audit write inside the decision's unit of work.** Auditability becomes structural.
- **Model expected failures as `Result<T>` values.** Keeps exceptions meaningful and the control flow
  honest.
- **Carry deferrals through every handoff explicitly.** Nothing shipped is claimed as done; nothing
  deferred is quietly dropped. This retro exists because that discipline was maintained.
- **Prove the core contract live in the smoke test** (identical-body pair → same claim id).

## Patterns to avoid

- **Do not defer the durability decision as far as this again.** In-memory-behind-an-interface was
  the right *shape*, but the store limitation shaped four downstream artifacts; deciding durability
  earlier would have reduced that blast radius.
- **Do not ship an NFR as a target without scheduling its validation.** Observe-only latency is
  acceptable only because Phase 6 is explicitly named as its owner; an unscheduled NFR is just an
  unmonitored promise.
- **Do not run two instances of this service** while the store is in-memory — concurrency across
  instances can open duplicate claims for one loss (the reason for single-instance direct-replacement
  deploy). Avoid until a shared durable store exists.

## User feedback summary

No end-user feedback channel was live during this engagement window — the service runs in the single
dev environment with intake exercised by the pod smoke tests and the client sponsor's walkthrough, not
by policyholders in the field. The `feedback-synthesizer` pass had no GitHub-issue / support-ticket
corpus to analyze. The one qualitative signal available — the sponsor (Priya Nadler) confirming the
FR-15 and durable-store deferrals — is recorded as an accepted scope decision, not a complaint. First
real user feedback should be expected only after a durable-store, real-traffic increment; the Close
handoff flags standing up that channel.

**Prepared by:** Harbor Claims pod (Monitoring) — 2026-07-24.
