# Cadence Plan — Harbor Claims (FNOL Intake Service)

**Phase:** Foundation (Phase 3) · **Date:** 2026-07-24 · **Setup Owner:** Rob Feld
**Reads with:** `build-handoff.md`, `risk-tier-map.md`, `../02-design/phase3-handoff.md`

How the Build loop runs: the rhythm each spec rides, the ceremonies that keep flow
honest, the caps and tripwires that stop work-in-progress from outrunning review, the
numbers we steer by, and the bar a feature clears to be called complete. The loop's
discipline is fixed by the standard; this plan sets the Harbor-specific parameters.

---

## 1. The loop rhythm — Intent → Delegate → Discern

Every spec rides the same three-beat loop. Nothing is skipped by size or tier.

- **Intent.** A unit of work is triaged into a *ready spec* (`specs/NNNN-description.md`):
  goal, in/out scope, acceptance checks with concrete signals, risk tier, delegation plan,
  checking plan. A spec is ready only when its acceptance checks are **mechanically
  verifiable** (see §5). Sizing: one spec = one independently testable section-slice
  (typically one S-section, or one canonical matching case). If a spec cannot be reviewed
  in a single sitting, it is too big — split it.
- **Delegate.** An agent works the spec in plan mode, bounded to the spec's scope, on a
  `spec/NNNN-description` branch. The Stop gate refuses to end a turn on a red build or red
  tests. The agent pushes only to branches it creates; it can never approve or merge.
- **Discern.** The PR faces the rails: CI hard gates, the grader's check-by-check verdict,
  the correctness gate, and — on HIGH / gated paths — the security-review pass. A **human
  Checker** who is *not* the author reads the grader verdict (the running is required; what
  it *says* is the human's call), confirms the acceptance checks, and merges. deploy-dev
  ships to dev automatically on merge and rolls back on failure.

### Orchestrator / Checker swap (both-eyes, always)

The **Orchestrator** drives a spec through Intent and Delegate. The **Checker** discerns
it on the PR. **These are never the same person for the same spec** — non-author approval
is enforced by branch protection (`required_approving_review_count: 1`, non-author) and,
on guarded paths, code-owner review. The two roles swap spec to spec so no one becomes a
rubber stamp. On HIGH-risk specs the Checker pairs with the named sign-off (e.g. Wes
Carter on the matching data path). Harness/rails changes are reviewed by the Setup Owner's
deputy, **Wes Carter**, never sole-approved by their author.

---

## 2. Cadence calendar

| Ceremony | Frequency | Owner | Purpose |
| --- | --- | --- | --- |
| **Flow check** | Daily (15 min) | Maya Chen (Pod Lead) | Walk the board right-to-left: what is waiting on review, what is blocked, what is close. Unstick before starting new work. |
| **Intent triage** | Daily / as specs arrive | Rotating Orchestrator | Turn the next backlog item into a ready spec; confirm tier and verifiable acceptance checks. |
| **Retro+** | Weekly | Maya Chen | Look at the steering numbers (§4) as trends, not snapshots; adjust the WIP cap or tripwire if flow degraded; capture lessons. |
| **Setup review** | Weekly | Rob Feld (Setup Owner) | Review any harness/rails change, the shakedown health, and gate-outcome logs (`.sdlc/metrics/gate-log.jsonl`). Confirm the rails still catch things. |

---

## 3. WIP cap

**Concurrent-stream limit: 2 active specs in flight (Delegate + Discern combined).**

Rationale for departing from a higher default: Harbor Claims is a safety-critical product
whose HIGH tier requires a named human sign-off and a non-author + code-owner Checker on
the dangerous path. Review capacity — not agent capacity — is the bottleneck. A low WIP cap
keeps the Checker able to give each HIGH-risk PR real attention rather than skimming. The
rails are healthy when changes *flow and fail rarely*, not when agents are busy. Raise the
cap only if the review-wait number (§4) stays comfortably under the tripwire for a full
week.

**When the cap is hit:** no new spec enters Delegate. The pod swarms on whatever is waiting
in Discern until a stream frees up. Pulling review forward beats piling on new work.

---

## 4. Review-wait tripwire and the numbers that steer the loop

**Review-wait tripwire — standard PRs: 1 business day (24 h) in the Discern column.**
**HIGH-risk / security-review PRs: 4 h.** When a PR sits past its threshold:

1. Stop starting new streams (freeze at the WIP cap or below).
2. The whole pod swarms the waiting PR — the Checker gets help, not a queue.
3. If still stuck after the swarm, escalate to Rob Feld (rails/process) and Maya Chen
   (priority); a HIGH-risk stall additionally pages the named sign-off.

### The numbers we steer by (trends, never snapshots)

| Signal | What it tells us |
| --- | --- |
| **Accepted-as-is rate** | Share of PRs merged without rework — agent output quality trend |
| **Review wait** | Time a PR sits in Discern — the flow bottleneck |
| **Rework / revert rate** | Share needing changes after review or reverting after merge |
| **Escaped bugs** | Defects found after merge — the true quality signal |
| **DORA — deploy frequency** | How often we ship to dev |
| **DORA — lead time for changes** | Intent-ready to deployed |
| **DORA — change-fail rate** | Share of deploys needing a fix/rollback |
| **DORA — time-to-recover** | How fast a failed deploy is restored (deploy-dev auto-rollback) |
| **Security-review wait** *(own line)* | Time a gated/HIGH PR waits on the security pass — the HIGH-path bottleneck, tracked separately so it can't hide inside the average |

**Banned activity metrics — never tracked, never reported:** velocity, story points, PR
count, lines of code. Agents inflate every one of these; they measure motion, not outcomes.
Every agent recommendation, applied artifact, and gate outcome is logged centrally with
commit co-authorship, so any change is traceable to the identity that produced it.

---

## 5. Section-plan verifiability (profile Phase 3 eval — warn)

A spec is not *ready* until each acceptance check is something an evaluator (or a test) can
confirm mechanically. "Works correctly" fails triage. Examples of the bar:

- **Pass:** "posting the same loss (same policy + loss date + normalized location + loss
  type) twice within 168 h returns one claim id."
- **Pass:** "a report at elapsed = 168 h matches; at 168 h + 1 s a new claim is created."
- **Pass:** "N = 50 concurrent identical submissions yield exactly one claim; all 50
  responses carry the same claim id."
- **Pass:** "two reports with no policy number produce two distinct claim ids."
- **Pass:** "an audit-append failure yields HTTP 503 and no committed decision."
- **Fail:** "the matcher is fast" / "duplicates are handled" / "the audit works."

The Orchestrator confirms this at Intent; the grader checks the diff against exactly these
signals at Discern.

---

## 6. Definition of feature-complete

Build is feature-complete for v1 when **all** of the following hold:

1. Every **P0** functional requirement (FR-01…FR-09, FR-12) is implemented, each acceptance
   check green.
2. **100% coverage on the critical paths** (the matching decision S3, the atomic store S4,
   the audit unit-of-work S5) and **≥ 80% overall** on new code — enforced by the CI
   coverage floor, not asserted.
3. The **adversarial matching corpus passes with over-merge rate = 0** and **idempotency =
   100%** (including the N-way concurrency case and the day-6/7/8 + 168 h+1 s boundary) —
   the outcome metric, measurable in dev.
4. Every **HIGH-risk** spec merged with its named human sign-off and a non-author +
   code-owner Checker on the record.
5. Every guarded-path change cleared the security-review gate (or a named `accepted-risk`
   override is on record).
6. All open questions (OQ-1…OQ-6) resolved or explicitly deferred with sign-off — the
   late-reconciliation deferral (FR-15 / R-07) confirmed on record with **Priya Nadler**.
7. The walking-skeleton behavior still passes end-to-end against the dev deployment.

Feature-complete hands off to Close (hardening, docs, deployment). "Done" is a green
adversarial corpus in dev with the audit trail intact — not a burned-down board.
