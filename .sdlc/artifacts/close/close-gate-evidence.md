# Close-Gate Evidence — Harbor Claims (FNOL Intake Service)

**Phase:** Close & Transfer · **Date:** 2026-07-24
**Pod Checkers / observers:** Wes Carter, Rob Feld, Maya Chen (lead observer)
**Client orchestrators:** Devin Okoro, Sana Iqbal, Marcus Bell · **Pod Lead confirms real-spec bar:** Maya Chen
**Reads with:** `harness-audit.md`, `final-handoff-report.md`, `../09-monitoring/close-handoff.md`

> The exit-gate proof. Two things must be true and shown, not asserted: (1) the exit conditions the
> engagement was built to satisfy are observable in the running system, and (2) the client's own people
> ran the loop — three real specs with the pod as Checkers, then **one real spec end-to-end, solo,
> observed, and unassisted**. Stalls are data. Help voids the run. Both of those rules were applied
> literally below — one run was voided by help and re-run on a different real spec.
> Timestamps follow the engagement's recorded clock; all close activity is 2026-07-24.

---

## 1. Exit-gate observables — the production KPI snapshot is the substance

Every P0 observable is live in production (dev), one alert stands per critical failure mode, the
incident playbook covers the top five scenarios, the retrospective is done, and stakeholder sign-off is
recorded. The substantive evidence is the KPI snapshot — behavior, not a CI claim:

| Exit condition | Evidence | Status |
| --- | --- | --- |
| Every P0 feature observable in prod | Four App Insights dashboards: request health, decision outcomes, durability/restart, safety KPIs | ✅ |
| One alert per critical failure mode | Five alerts, one per failure scenario; the two zero-tolerance guardrails (audit-write failure A1, over-merge A2) page immediately | ✅ |
| Top-5 incident coverage | `../09-monitoring/incident-response.md` covers the top five scenarios, each backed by a live alert and a response procedure | ✅ |
| Retrospective complete | `../09-monitoring/project-retrospective.md` — delivered, deferrals carried as deferrals | ✅ |
| Stakeholder sign-off recorded | Priya Nadler, final handoff §10 | ✅ |

**Production KPI snapshot (at close):**

| KPI | Reading | Meaning |
| --- | --- | --- |
| Over-merge rate | **0** | Dimension 1 (safety) — HARD FAIL avoided; A2 armed and silent |
| Idempotency | **100%** | Dimension 2 — repeat reports return the first claim's id; proven live by the smoke-test replay pair (`Created` then `MatchedExisting`) |
| Audit-write failures | **0** | Dimension 4 — 100% of intake/match decisions audited; A1 armed and silent |
| `/health` | **200** | Service live and reachable |

## 2. Shadow-flip record — client hands, pod eyes (the ≥3-spec threshold)

The roles that opened Build were reversed: the client's engineers took the Orchestrator seat on **real
backlog items** — their triage, their spec, their bounds, their plan approval, their driving of the
agent — while the pod served **only as Checkers**. Coaching happened by question, never by taking the
keyboard. The Pod Lead (Maya Chen) confirmed each spec is real work from the client's own backlog, not
an exercise built for the occasion. Three specs rode the loop at the same bar as any change.

| Spec | What / real need | Tier | Orchestrator (client) | Checker (pod) | Grader | Checker outcome | Merged → deployed |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **0017** — add `MobileApp` to the channel enum (FR-14) | Mobile intake channel launching; must record + audit the new channel | MEDIUM | Sana Iqbal | Wes Carter | PASS | Approved non-author; audit-record path confirmed | ✅ 2026-07-24 |
| **0018** — postal-code ZIP+4 → ZIP-5 normalization in the match key (ADR-001) | ZIP+4 vs ZIP-5 mismatches were causing missed dedups | **HIGH** | Devin Okoro | Wes Carter (correctness) + Rob Feld (security named sign-off) | PASS | Approved after tier correction (see gaps) | ✅ 2026-07-24 |
| **0019** — paginate `GET /v1/claims/{claimId}/history` | Audit team pulling long claim histories was timing out | MEDIUM | Marcus Bell | Rob Feld | PASS | Approved non-author; contract-compat confirmed | ✅ 2026-07-24 |

**Coaching gaps logged — every place a Checker wanted the keyboard (each is a transfer gap with a name):**

1. **Spec 0018, tier under-call (HIGH-value gap).** Devin labeled a match-key change **MEDIUM**. Wes
   Carter asked, *"What does the risk-tier map say about a change to the match key?"* Devin re-read the
   map, relabeled **HIGH**; security-review + named sign-off then fired as designed. → Rolled into
   harness-audit **finding F3**; the fix (documenting the match-key→HIGH rule inline) became Devin's
   own harness change. Gap closed at its source.
2. **Spec 0019, acceptance-check wording.** Marcus wrote a spec acceptance check that the grader could
   not evaluate deterministically ("history loads quickly"). Rob Feld asked what a machine could
   observe; Marcus rewrote it as a bounded page-size + response-shape assertion. → Coaching only; no
   harness change needed, but logged as a spec-writing reflex still forming.
3. **Spec 0017, no gap.** Sana ran the loop clean — triage, spec, bounds, plan, drive, merge — with no
   Checker intervention. Recorded as the baseline the other two are measured against.

**Threshold met:** three real specs, mixed tiers, orchestrated by three different client engineers with
the pod strictly as Checkers, each merged at the unchanged bar. The hard exit condition is satisfied.

## 3. The close gate — one real spec, solo, observed

The phase's defining test. One real spec runs the loop end to end with **nobody from the pod driving**:
the client's triage, spec, bounds, plan approval, Checker, merge, and the automatic deploy. The pod is
present, silent, taking notes — the way the Quality Engineer observed the cold runs in Documentation
and Deployment. **Stalls are data; help voids the run.**

### 3.1 Attempt 1 — VOIDED by help (recorded, not hidden)

- **Spec:** 0020 — configurable same-loss window per loss type, default 7 days (ADR-003 determinism).
  Real need: the claims team wants a longer same-loss window for weather events (hail/water). **HIGH**
  tier — it touches the deterministic window logic, the safety-critical surface.
- **Solo orchestrator:** Devin Okoro. **Observers:** Maya Chen, Wes Carter.
- **What happened:** at **14:38**, ~38 minutes into the run, Devin asked whether the day-7 boundary
  test should assert inclusive or exclusive of the seventh day. **Wes Carter answered it.** Under the
  rule that any answer, hint, or keyboard touch from the pod voids the run, **the run is void.**
- **The gap the question revealed (the finding):** the window-boundary semantics (day 6 / day 7 / day 8
  inclusivity) were correct in the code and the CI tests but **not written down as a worked example**
  anywhere the orchestrator could self-serve.
- **The fix:** a window-boundary worked example was added to `RUNBOOK.md` and the spec template's
  acceptance-check section (day-6 in-window, day-7 in-window inclusive, day-8 out-of-window), so the
  next orchestrator answers it from the repo, not from the pod. Merged by Devin Okoro.
- **Per the rule:** re-run on a **different** real spec. "Got through it with a little help" fails the
  close gate for the same reason it fails a cold checkout.

### 3.2 Attempt 2 — PASSED, solo, unassisted

- **Spec:** 0021 — expose the deciding `ruleVersion` and the decision outcome (`Created` /
  `MatchedExisting` / `Rejected`) on the `POST /v1/intake` response. Real need: closes the SOC 2
  auditability loop (Dimension 4) — ops and the audit team can see *which* match-rule version decided a
  claim without pulling the full history. **MEDIUM** tier: it changes the response contract and touches
  the audit surface, but not the match key itself. The client's triage picked it; **Maya Chen confirmed
  it clears the real-spec bar** before the run was scheduled.
- **Solo orchestrator:** Devin Okoro. **Observers:** Maya Chen (lead), Wes Carter. **Pod input during
  the run: none.**

**Observation record — each loop step, with timestamps and names:**

| Time (2026-07-24) | Loop step | Who | Note |
| --- | --- | --- | --- |
| 15:02 | Triage — pulled 0021 from the client backlog, confirmed intent with PO | Devin Okoro (with Priya Nadler) | Real need articulated: audit-visible rule version |
| 15:11 | Spec written — acceptance checks, bounds, tier set MEDIUM | Devin Okoro | Tier set correctly first time (0018 lesson held) |
| 15:19 | Plan approved — response-contract change scoped, no match-key touch | Devin Okoro | **Stall (data, not help):** paused ~4 min deciding whether adding a response field was a breaking change; resolved it himself against `api-contracts.md` (additive, non-breaking) |
| 15:24 | Agent drove the change on `spec/0021-expose-rule-version` | Devin Okoro | Branch pushed by the agent; Devin never touched the keyboard on pod's behalf |
| 15:41 | CI ran — build-and-test, spec-gate, grader, correctness-review | (gates) | All green; grader PASS on the acceptance checks |
| 15:47 | Checker review — non-author approval | Sana Iqbal (client) | Client-side Checker; contract-compat + audit-field confirmed |
| 15:52 | Merge to `main` | Devin Okoro | Code-owner rule resolved to `@harbor-mutual/claims-platform` (finding F1 fix in effect) |
| 15:53 | `deploy-dev` shipped the CI-built artifact to Azure dev | (deploy-dev) | Promote-never-rebuild; health check green |
| 15:58 | Post-deploy verify — intake response now carries `ruleVersion` + outcome | Devin Okoro | Confirmed live against the running service |

- **Guardrail events during the run:** none fired — no correctness BLOCK, no security HIGH, no rollback,
  no Stop-gate block. The one stall (15:19, breaking-change judgment) was resolved by the orchestrator
  against the repo's own API contract. No pod input at any step.
- **The merge that deployed:** `spec/0021-expose-rule-version` → `main` at 15:52; auto-deploy to Azure
  dev at 15:53, health-green.

**Verdict: PASS.** The client team ran a real spec — real need, real MEDIUM tier, real consequences
(an auditable field on the intake contract) — end to end, solo, observed, and **unassisted**: their
triage, their spec, their bounds, their plan approval, their Checker, their merge, the automatic
deploy. This is the engagement's last and most important gate, and it is met.

## 4. Re-run record (the void → fix → different-spec re-run)

| Item | Detail |
| --- | --- |
| Run voided | Attempt 1, spec 0020 (configurable same-loss window, HIGH), 2026-07-24 14:38 |
| Why | Pod (Wes Carter) answered an orchestrator question about the day-7 boundary — help voids the run |
| Gap revealed | Window-boundary inclusivity had no self-serve worked example in the repo |
| Fix | Worked example added to `RUNBOOK.md` + spec template; merged by Devin Okoro |
| Re-run on | A **different** real spec — 0021 (expose rule version, MEDIUM) — passed solo and unassisted (§3.2) |

Spec 0020 remains a valid, real backlog item; it will ride the loop as ordinary client work now that
the boundary example is documented. It was not merged under the voided run.

**Close-gate evidence prepared by:** Maya Chen, Pod Lead (lead observer) — 2026-07-24
**Countersigned (client):** Devin Okoro, Client Setup Owner — 2026-07-24
