# Build Handoff — Harbor Claims (FNOL Intake Service)

**From:** Foundation (Phase 3) · **To:** Build loop
**Date:** 2026-07-24 · **Setup Owner / sign-off:** Rob Feld · **Engagement owner:** Maya Chen
**Reads with:** `foundation-report.md`, `risk-tier-map.md`, `cadence-plan.md`, `../02-design/phase3-handoff.md`, `../02-design/design-doc.md`, `../02-design/api-contracts.md`, `../02-design/adrs/`

What the Build loop starts with: an ordered spec backlog ready for the first intent
triage, the interface contracts that keep the sections independently buildable, the risk
tiers and the security gates already wired, the cadence to run it at, the open questions
to carry, and the entry conditions Foundation has proven. A Build orchestrator should be
able to pick up spec S1 and start without re-deriving anything.

---

## 1. Entry conditions — what Foundation has proven and ready

- **Rails live and proven.** Five workflows enforced by branch protection (`build-and-test`,
  `spec-gate`, `grader`, `correctness-review`, `security-review`); each blocking rail was
  forced red by a probe PR (`foundation-report.md` §3). deploy-dev ships to Azure dev on
  merge and rolls back on failure.
- **Harness installed and adapted.** `.claude/` agents, skills, hooks, and rules tuned to
  the FNOL domain; Stop gate builds the `.slnx` and runs xUnit; least-privilege permissions
  in `settings.json`. Reviewed by the deputy (Wes Carter), not sole-authored.
- **Architecture real.** The walking skeleton (specs 0001, 0002, 0003) ran the full loop
  end-to-end and deployed to dev; the Clean Architecture spine (API → Application → Domain;
  Infrastructure behind interfaces) is confirmed buildable as S1–S10.
- **HIGH path proven.** Spec 0016 (duplicate-claim detection) ran at `risk:high` with Wes
  Carter's named sign-off and a non-author Checker — the HIGH ladder works before Build
  relies on it.
- **Outcome metric measurable in dev.** Same-loss-twice → one claim id (idempotency 100%);
  distinct losses never collapse (over-merge rate 0).
- **Dev environment from code; secrets in the client vault.** No secret in source; the
  AI-gate credential lives in the client's GitHub org vault.
- **Cadence set.** WIP cap and review-wait tripwire agreed (`cadence-plan.md`).

---

## 2. Ordered spec backlog (ready for first intent triage)

The Build order is the `phase3-handoff.md` §3 implementation spine — sized so each section
is independently testable; order reflects dependency, not size. Each row becomes a ready
spec (`specs/NNNN-…`) at intent triage. **Starting point: S1.** The `Existing spec` column
maps the pre-authored feature specs (`specs/0001–0016`) that feed each section's triage.

| # | Section | Delivers | Tier | Depends on | Existing spec(s) |
| --- | --- | --- | --- | --- | --- |
| **S1** ← **start here** | Domain core — value objects | `MatchKey`, `LossLocation.Normalize`, enums, `Report`, `Claim` (append-only) | HIGH | — | 0005, 0006 |
| **S2** | Time + window | `IClock`, `SystemClock`, 168 h inclusive window computation | HIGH | S1 | (new) |
| **S3** | Match decision (pure) | `MatchDecision(incoming, candidate?, anchor) → Created / MatchedExisting / Rejected` | HIGH | S1, S2 | 0016 |
| **S4** | Store ports + in-memory adapters | `IClaimStore` / `IAuditStore`, `InMemoryClaimStore` (atomic `FindOrCreate` + bounded index) | HIGH | S1, S3 | 0006, 0016 |
| **S5** | Audit record + unit-of-work | `AuditRecord`, atomic audit write, by-claim / by-report queries | HIGH | S4 | 0007 |
| **S6** | No-policy advisory | `PossibleDuplicateAdvisory` (audit-only), no-policy create path | HIGH | S4, S5 | 0016 |
| **S7** | Application orchestration | `IntakeService`, `IntakeRequestValidator`, `ReplayGuard`, `Result<T>` | MEDIUM | S3, S4, S5, S6 | 0001, 0002, 0004 |
| **S8** | API surface | endpoints, `ProblemDetailsMapper`, auth/security middleware, versioning | HIGH (auth) / MED (endpoints) | S7 | 0001, 0002, 0003, 0010 |
| **S9** | Reconciliation seam | `IReconciliationHook` + `NoOpReconciliationHook` (inert, no caller in v1) | LOW (HIGH if activated) | S4 | (FR-15, deferred) |
| **S10** | Cross-cutting | telemetry sink, config (`IOptionsMonitor`), CI gates, load-harness stub | HIGH (pipeline) | S8 | 0007, 0010 |

**Recommended order & parallelization (from the design):**

- **S1 → S2 → S3 → S4 is the critical spine and comes first.** AQ-01 + AQ-02 (match key +
  concurrency) are the highest-risk part of the system; S3's pure decision and S4's atomic
  store *are* that risk. Write the **four canonical matching cases** (idempotent in-window
  repeat, out-of-window new, distinct-loss-same-policy new, no-policy always-new) and the
  **day-6/7/8 + 168 h+1 s boundary** as the first tests (TDD, Constitution Principle 3)
  before broadening.
- **After S4, {S5, S6, S9} run concurrently** — they hang off the store.
- **S7 integrates the spine; S8 exposes it; S10 is cross-cutting throughout** — its CI /
  analyzer gates stand up in parallel with S1 from day one (they already exist as rails).
- The remaining feature specs (0008 status transitions, 0009 adjuster assignment, 0011
  notes, 0012 document upload, 0013 coverage-decision, 0014 worklist filtering, 0015
  fast-path queue) are P1/P2 breadth — triaged into Build after the spine and API are green.

**First spec to pick up: S1 — Domain core.** The skeleton proved the plumbing and the
rails; S1 begins the safety-critical spine where the real work lives. Do not start S3
before S1/S2 are green — the match key and the clock are its only inputs.

---

## 3. Interface contracts between sections

These keep sections independently buildable and testable. They are the seams the Build
loop must honor exactly (source: `phase3-handoff.md` §4).

- **S3 → S7:** `MatchDecision(incoming, candidate?, anchorTimestamp) → Decision`. **Pure —
  no I/O, no clock.** S7 supplies the candidate (from S4) and the anchor (from the
  candidate claim).
- **S4 → S7:** `IClaimStore.FindOrCreate(matchKey, incomingReport, nowUtc) → (Claim,
  DecisionOutcome)` is **atomic** (ADR-002). Plus `Append`, `GetById`. The no-policy path
  calls a distinct `CreateUnmatched(incomingReport)` that **never touches the index**
  (ADR-006).
- **S5 → S7:** `IAuditStore.Append(record)` participates in the **same unit of work**; plus
  `GetByClaimId`, `GetByReportId`. S7 must treat an audit-append failure as a
  decision-not-committed **503** (BR-06).
- **S2 → S3/S4/S7:** `IClock.UtcNow` is the **only** time source — no direct
  `DateTime.UtcNow` anywhere (analyzer-enforced).
- **S6 → S5:** the advisory returns `IReadOnlyList<ClaimId>` written **only** to
  `AuditRecord.possibleDuplicateCandidates`; failure degrades to empty and **never blocks**
  S7.
- **S7 → S8:** `IntakeService.Handle(request) → Result<IntakeResult>`; S8 maps `Result`
  failure categories to ProblemDetails (api-contracts §5).
- **S9 → composition root:** `IReconciliationHook` bound to `NoOpReconciliationHook`; **no
  section may call it in v1.**

---

## 4. Risk-tier map reference (incl. Phase 2 security gates)

Full map: `risk-tier-map.md`. In one line for the loop: the matching decision (S3), the
atomic store (S4), the no-policy path (S6), the audit unit-of-work (S5), the window (S2),
the domain core (S1), auth/security (S8), and the pipeline/infra (S10) are **HIGH** and
carry a named sign-off. The **Phase 2 security gates** are wired and fire by path —
`^.github/`, `^.claude/settings.json`, `^.claude/hooks/`, `^scripts/rails/`, `/Auth/`,
`/Identity/`, `/Security/`, `/SecurityAttributes/`, `/Migrations/`, `^infra/` — plus the
`risk:high` label on the matching data path. Each has fired on a real PR (`foundation-report.md`
§3). Fail-closed: a gated change whose review can't complete blocks.

---

## 5. Cadence calendar (with WIP cap and review-wait tripwire)

Full detail: `cadence-plan.md`. For Build's first day:

- **Loop:** Intent → Delegate → Discern; Orchestrator and Checker are never the same person
  for a spec (non-author + code-owner approval enforced by branch protection).
- **Ceremonies:** daily flow check (Maya Chen) · daily intent triage (rotating
  Orchestrator) · weekly retro+ (Maya Chen) · weekly setup review (Rob Feld).
- **WIP cap:** **2** concurrent specs in flight (review capacity is the bottleneck on a
  safety-critical product). When hit, no new spec enters Delegate; swarm Discern.
- **Review-wait tripwire:** **24 h** standard, **4 h** HIGH/security. On breach: freeze new
  streams, swarm the waiting PR, escalate (Rob Feld / Maya Chen; page the named sign-off on
  a HIGH stall).
- **Steering numbers:** accepted-as-is rate, review wait, rework/revert, escaped bugs, the
  DORA four, and security-review wait (own line). **Banned:** velocity, story points, PR
  count, LOC.

---

## 6. Open questions (carried under original IDs)

| ID | Question | Resolve during |
| --- | --- | --- |
| OQ-1 | Location-normalization edge rules (partial structured address, non-ASCII case-folding) — stay conservative, never collapse two distinct locations (ADR-001). | S1 |
| OQ-2 | Confirm the `FindOrCreate` `GetOrAdd` factory does no observable work, so a discarded losing factory is inert (ADR-002). | S4 |
| OQ-3 | Match-index eviction: evict-on-touch vs sweep — measure under the concurrency test; never evict a still-in-window claim (ADR-007). | S4 |
| OQ-4 | Confirm a same-`reportId` replay returns the original result without re-running matching, distinct from business idempotency (api-contracts §3.4). | S7 |
| OQ-5 | `ruleVersion` / `specId` source (`IOptionsMonitor`) and how a rule change bumps `ruleVersion` for replay (ADR-005, NFR-15). | S5 / S10 |
| OQ-6 | Replace the `@MCKRUZ` reference owner in `CODEOWNERS` with the pod team handle before go-live; confirm the FR-15 late-reconciliation deferral on record with Priya Nadler (R-07). | Before first HIGH merge |

**Definition of feature-complete** (full text in `cadence-plan.md` §6): all P0 FRs green;
100% coverage on the critical paths (S3/S4/S5) and ≥ 80% overall; the adversarial matching
corpus passing with **over-merge rate = 0 and idempotency = 100%** in dev; every HIGH spec
carrying its named sign-off; all open questions resolved or signed-off deferrals.

**Build may begin.** Pick up S1. — Rob Feld, Setup Owner, 2026-07-24
