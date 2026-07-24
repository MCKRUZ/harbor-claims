# Incident Response — Harbor Claims (FNOL Intake Service)

**Phase:** Monitoring (Phase 9) · **Date:** 2026-07-24 · **Owner:** Harbor Claims pod
**Reads with:** `alert-definitions.md` (what pages you), `07-documentation/RUNBOOK.md` (the
copy-pasteable procedures), `08-deployment/phase9-handoff.md` (§8 escalation contacts)

This playbook covers the top five alert types. It assumes you are the on-call engineer reading it
mid-incident. Every procedure follows the same spine: **detect → diagnose → resolve → communicate**,
and every incident ends by capturing two handles — the **App Insights operation id** and the
**`deploy-dev` run id** — because they are what make the incident reconstructable and are the SOC 2
evidence of what happened.

> **Two reflexes to internalize before you read further:**
> 1. **Matching/dedup defect → roll back first, diagnose second.** Safety beats uptime.
> 2. **Suspected secret exposure → rotate first, everything else second.** Security beats all other work.

---

## 1. Incident classification

| Class | Definition | Examples | Response clock |
| --- | --- | --- | --- |
| **P1** | Safety- or audit-integrity breach, or full outage. The product's core promise is violated *right now*. | Over-merge (A2); audit-write failure (A1); suspected secret exposure. | Ack ≤ 5 min; mitigate before diagnosis. |
| **P2** | Service degraded or a security-adjacent signal; core promise intact but at risk. | `401` storm (A3); post-deploy health failure (A4). | Ack ≤ 30 min. |
| **P3** | Expected-but-notable event needing correlation, or low-impact anomaly. | Restart data-loss (A5); isolated `/history` 404 with a known recycle. | Best-effort; correlate and log. |

Class is assigned on impact, not on which alert fired. A `401` storm (normally P2) becomes **P1-SEC**
the moment credential *exposure* is suspected — exposure is a P1 regardless of request volume.

---

## 2. Response procedures

### P1-A1 — Audit-write failure (`503 /problems/audit-unavailable`)

- **Detect:** A1 pages; D4 audit-write-failure tile non-zero.
- **Diagnose:** Open the App Insights operation id from the alert. Confirm intake is failing *closed*
  (returning 503, **not** writing unaudited decisions). Check `exceptions` for the audit-sink fault
  (App Insights availability, dependency error).
- **Resolve:** Restore the audit path. **Do not** disable the audit gate to recover intake throughput —
  an unaudited decision is a worse outcome than a rejected one (Constitution Principle 4). Follow
  `RUNBOOK.md` → Failure scenario 1.
- **Communicate:** P1 notice to stakeholders (template §4). Note that no unaudited decisions were
  written — that is the reassuring, and true, headline.

### P1-A2 — Over-merge / duplicate-integrity breach

- **Detect:** A2 pages; D4 over-merge rate `> 0`.
- **Resolve FIRST, diagnose second.** This is the one procedure that inverts the spine on purpose.
  Trigger the `deploy-dev` rollback to the last-known-good build immediately (`RUNBOOK.md` → Rollback).
  Loop in **Maya Chen (HIGH-risk sign-off owner)** on the page, not after.
- **Diagnose (after rollback):** From the operation id, pull the offending `IntakeDecision` events —
  compare `matchKeyComponents` across the claim ids involved. A true over-merge means two distinct
  match keys resolved to one claim; that points at the matching rule or the atomic compare-and-insert
  (ADR-001/002). Reproduce with a failing test before any fix (constitution Principle 3).
- **Resolve (permanent):** Fix behind the gated HIGH-risk pipeline (named sign-off + non-author
  checker). Bump `ruleVersion` if the matching rule changed, so history stays replayable.
- **Communicate:** P1 notice. Identify affected claim ids for manual adjuster reconciliation.

### P2-A3 — `401` storm

- **Detect:** A3 fires; D1 `401` rate spike.
- **Diagnose:** Is the dev credential in the client GitHub org vault valid and current? A recent
  rotation without redeploy is the most common cause. **If exposure is suspected, stop and switch to
  P1-SEC below — rotate first.**
- **Resolve:** Refresh/redeploy the correct credential per `RUNBOOK.md` → Secrets. Confirm `401` rate
  returns to ~0.
- **Communicate:** P2 status to `#harbor-claims-ops`; stakeholder note only if intake was impaired.

### P1-SEC — Suspected secret exposure (rotate-first)

- **Detect:** credential seen in a log/PR/screenshot, or an unexplained `401`/auth-pattern shift.
- **Resolve FIRST:** **Rotate the credential in the client org vault immediately, then redeploy.**
  Security takes priority over all other work (`RUNBOOK.md` → Escalation; handoff §8).
- **Diagnose (after rotation):** Audit App Insights for use of the *old* credential — search requests
  by the prior auth fingerprint over the exposure window. Determine whether it was exercised.
- **Communicate:** P1 security notice to Maya Chen and the sponsor (Priya Nadler). Record the rotation
  time and the audit result as SOC 2 evidence.

### P2-A4 — Post-deploy health failure

- **Detect:** A4 fires; `/health` non-200 after a deploy.
- **Diagnose/Resolve:** The pipeline's automatic rollback should already be firing — watch the
  `deploy-dev` run to completion (`RUNBOOK.md` → Rollback). Manual fallback only if automation stalls.
  Because the store is in-memory, the swap is clean; there is no migration to reverse.
- **Communicate:** P2 status with the `deploy-dev` run id; confirm `/health` = 200 restored.

### P3-A5 — Restart data-loss

- **Detect:** A5 correlation alert; `/history` 404s rise.
- **Diagnose:** Confirm an instance recycle **preceded** the 404s (D3). If yes → expected under
  ADR-007. If **no** recycle preceded them → escalate to P1: loss without a cause is a real bug.
- **Resolve/Communicate:** For the expected case, post the correlation in `#harbor-claims-ops` and
  stand down. No page. Reference the in-memory-store consequences section of the runbook.

---

## 3. Escalation matrix

| Trigger | First responder | Escalate to | When |
| --- | --- | --- | --- |
| Any P1 (A1, A2, P1-SEC) | On-call engineer | **Maya Chen** — Pod Lead / HIGH-risk sign-off | On the page (immediately) |
| Matching/dedup wrong (A2) | On-call engineer | Maya Chen | Looped in at rollback, not after |
| Secret exposure (P1-SEC) | On-call engineer | Maya Chen + **Priya Nadler** (Sponsor) | After rotation, before all-clear |
| Deploy/health (A4) | On-call engineer | **Rob Feld** — Setup Owner / deploy sign-off | If rollback does not restore health |
| Unresolvable from runbook | On-call engineer | Maya Chen | After capturing both reconstruction handles |

**Contacts (handoff §8):** Rob Feld — Setup Owner / deploy sign-off. Maya Chen — Pod Lead /
engagement owner / HIGH-risk sign-off. Priya Nadler — Sponsor / Client Product Owner.

---

## 4. Communication templates

**P1 — stakeholder notification (initial):**
> **[P1] Harbor Claims intake — <one-line impact>.** Detected <time UTC>. Current status:
> <mitigating / rolled back / investigating>. Claim integrity: <no over-merge confirmed / affected
> ids under review>. Audit trail: <intact / being verified>. Next update in 30 min.
> Op id `<appinsights-operation-id>`, deploy run `<deploy-dev-run-id>`.

**P2 — ops-channel status:**
> **[P2] <alert> on Harbor Claims.** <Symptom>. Suspected cause: <cause>. Action: <step>.
> No claim-integrity or audit impact observed. Deploy run `<id>`.

**Resolution / all-clear:**
> **[RESOLVED] <incident>.** Root cause: <cause>. Fix: <what shipped / rolled back>. Duration
> <start>–<end> UTC. Affected claims: <none / ids + reconciliation status>. Post-mortem: <link/owner>.
> Evidence: op id `<id>`, deploy run `<id>`, rotation time `<if applicable>`.

---

## 5. Post-incident process

1. **Capture the two handles.** Every incident record MUST carry the **App Insights operation id**
   and the **`deploy-dev` run id**. They are the reconstruction handles (runbook Escalation) and,
   for A1/A2/P1-SEC, they are the SOC 2 evidence that the decision trail and the response are
   auditable end to end.
2. **Write the post-mortem** within 3 business days for any P1, 5 for a P2. Blameless. Structure:
   timeline (UTC) → impact (which claims, whether integrity/audit were touched) → root cause →
   what caught it (which alert, how fast) → what to change (alert tuning, runbook gap, code fix).
3. **SOC 2 evidence capture.** For any incident touching audit integrity, claim integrity, or a
   secret: file the operation id, the affected claim ids and their `ruleVersion`/`specId`, the
   rotation time if applicable, and the resolution. This is what the next SOC 2 cycle (Q4 2026)
   samples against Dimension 4 — 0 claim-integrity exceptions is the target.
4. **Feed the retrospective.** Every P1/P2 and its "what to change" line goes into
   `project-retrospective.md` (or the next project's) so the loop learns.
5. **Verify the fix can fail.** Any code fix lands test-first with a test that reproduces the
   incident (Constitution Principle 3) before it is called resolved.

**Prepared by:** Harbor Claims pod (Monitoring) — 2026-07-24.
