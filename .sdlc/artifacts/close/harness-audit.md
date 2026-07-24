# Harness Audit — Harbor Claims (FNOL Intake Service)

**Phase:** Close & Transfer · **Date:** 2026-07-24
**Sweep run by:** Wes Carter (pod, read-only Explore) · **Fixes merged by:** Devin Okoro (Client Setup Owner)
**Deputy on client harness changes:** Sana Iqbal (Harbor Mutual) · **Reads with:** `close-gate-evidence.md`, `../03-foundation/foundation-report.md`

> The audit of the method itself. One question governs it: **could the client's team operate this if the
> pod vanished tonight?** The answer is yes — but only after the findings below were fixed and merged by
> the client's own owner. This document records that the gates were enforced with no bypass path, that
> the HIGH-risk sign-off was exercised and effective, that each phase's artifact was consumed by the
> next, and — honestly — where the harness stops being machine-enforced and starts relying on receipts.

---

## 1. Gates were enforced — with no bypass path

The governing rule of the rails is **agent proposes, gate disposes**: an agent may produce any change,
but only as a reviewable artifact, and a deterministic check plus a named human decides whether it takes
effect. The engagement's own machine record proves the gates were not decorative:

- **Phase advance is confirm-only, never forced.** Transitions run through `advance_phase.py --confirmed`
  — there is **no `--force`** and no path that advances a phase over a MUST-severity failure. The proof
  is in the gate log: Discovery's first run was `blocked: true` on two MUST failures (missing
  `constitution.md`), and the phase advanced **only** after the artifact was added and the gate re-run
  came back `blocked: false`. The gate blocked; the fix cleared it; nothing was overridden.
  (`.sdlc/metrics/gate-log.jsonl`, 2026-07-23T22:21 → 22:22.)
- **Every transition carries a named sign-off** in `.sdlc/state.yaml` — Maya Chen on 0/1/2/Build/7/9,
  Rob Feld on 3/8 — not an automatic roll-forward. Gates report; humans decide.
- **The five CI checks are hard, required, and fail closed.** `build-and-test`, `spec-gate`,
  `correctness-review`, and `security-review` **block**; the `grader` is required to *run* but advises
  only. Branch protection (`branch-protection.json`, enforcement `active`) makes all five required
  status checks, demands a **non-author** approving review, requires **code-owner** review, and forbids
  the agent from approving or merging its own work. `correctness-review` and `security-review` fail
  **closed** — a review that cannot complete blocks rather than passes.
- **The rails were proven red, not merely present.** Every blocking rail was driven to failure by a
  deliberately-broken probe PR during Foundation (the shakedown drill): secret scan, coverage floor,
  spec-gate, correctness BLOCK, security HIGH-by-path, fail-closed, deploy-dev rollback, and the Stop
  gate. A gate that has never gone red is a gate nobody trusts; these all went red on demand.

**Verdict:** no bypass path was found. The only overrides that exist are *recorded* escapes with a name
attached (`no-spec:chore`, `accepted-risk:correctness`, a named `accepted-risk` security sign-off) —
each leaves a receipt on the PR, which is the opposite of a silent bypass.

## 2. The HIGH-risk sign-off was exercised — and it was effective

The risk-tier map put the matching decision, the store, the no-policy path, and the audit unit-of-work
at **HIGH**, which forced a named sign-off plus a non-author checker on exactly the code where a defect
is unrecoverable. This was not theatre — it caught the failure this product most exists to prevent:

- **Spec 0016 (duplicate-claim merge), HIGH tier.** The gated review — five required CI checks +
  non-author approval + code-owner review, security-review fired by the `risk:high` label on the
  matching data path — surfaced an **over-merge edge case under concurrency before it shipped**.
  Signed off by **Wes Carter**. Had the tier been mis-set to MEDIUM, the concurrency edge would have
  reached `main`; the HIGH bar is the reason it did not.
- The same HIGH bar was re-exercised **client-side** during the shadow flip on spec 0018 (a match-key
  change) — see §3 and `close-gate-evidence.md`. The mechanism transfers, not just the outcome.

**Verdict:** the HIGH-risk sign-off is load-bearing and was demonstrated effective on the one edge that
mattered most, then re-run by the client's own hands.

## 3. Each phase artifact was consumed by the next — the handoff chain held

The audit followed every phase's output into the next phase's input. Nothing was written and abandoned:

| Produced in | Artifact | Consumed by |
| --- | --- | --- |
| Discovery | `constitution.md`, `success-criteria.md` (four dimensions) | Requirements scope; certified in the final handoff §2 |
| Requirements | `requirements.md`, NFRs | Design ADRs and API contracts |
| Design | ADR-001…008, `api-contracts.md`, `risk-tier-map.md` inputs | Foundation rails + Build specs (0016 cites BR-01/ADR-001/002) |
| Foundation | `risk-tier-map.md`, `foundation-report.md`, `build-handoff.md` | Build tiering + gate configuration |
| Build | working service + specs 0001–0016 | Documentation runbook + Deployment |
| Documentation | `RUNBOOK.md`, `api-docs.md` | Deployment checklist + Monitoring incident response |
| Deployment | `smoke-test-results.md` (live idempotency pair) | Monitoring KPI baseline |
| Monitoring | `close-handoff.md`, `project-retrospective.md`, debt log, deferrals | **This Close phase** — every deferral and access item traced here |

The deferrals (FR-15, durable store, Phase 6 performance) were tracked end-to-end: each is an explicit
HITL decision named in Design/Build, carried in the Monitoring close-handoff, and recorded in the final
report as a deferral. No orphaned artifacts; no dropped decisions.

## 4. Transfer-risk findings — and the fixes the Client Setup Owner merged

The read-only sweep swept `CLAUDE.md`, `.claude/` (skills, hooks, settings), `.github/`, and `specs/` for
anything that assumes pod-only paths/permissions/tools, conventions referenced but not documented, or
knowledge living in pod memory rather than the repo. Every finding became a documented fix that **Devin
Okoro (Client Setup Owner)** merged, with **Sana Iqbal** as the non-author reviewer.

| # | Finding | Location | Why it would strand the client | Fix (PR merged by Devin Okoro) |
| --- | --- | --- | --- | --- |
| F1 | CODEOWNERS default owner is the reference handle `@MCKRUZ`, and the `<<CODE_OWNER>>` / `<<GATED_PATHS>>` placeholders were never swapped to a client team | `.github/CODEOWNERS` | Once pod seats are removed, code-owner review cannot be satisfied — every gated-path PR would be unmergeable, or the admin-bypass would silently defeat the code-owner rule | Swapped every `@MCKRUZ` to `@harbor-mutual/claims-platform`; confirmed the gated-path patterns stay in sync with `security.yml`. `require_code_owner_review` now resolves to a real client team |
| F2 | PagerDuty escalation and alert routing point at the pod (Maya Chen escalation) | `../09-monitoring/monitoring-config.md`, alert routing | Pages would fire to someone with no access post-close; a real incident would reach nobody accountable | Re-pointed on-call to the Harbor Mutual Claims Platform rotation; pod removed from the schedule (mirrored in `access-revocation-checklist.md`) |
| F3 | The "any change to the match key is HIGH" rule was applied by pod Checkers from judgment; the postal-code / `lossLocation` normalization path was not stated explicitly in the tier map | `../03-foundation/risk-tier-map.md` | The client under-called spec 0018 as MEDIUM (see §5) — the rule lived partly in pod memory, exactly the indispensable-pod-member risk | Documented the match-key→HIGH rule inline, naming the `lossLocation`/postal normalization path. **This was also Devin Okoro's own harness change** (§6) |
| F4 | `deploy-dev` deploy authority co-signed by Rob Feld (pod Setup Owner) | `deploy-dev.yml` / environment approval | Deploy authority tied to a pod identity that is about to be revoked | Transferred deploy authority to Devin Okoro; pod co-sign removed |
| F5 | SOC 2 audit-reconstruction procedure (pull operation id + `ruleVersion`/`specId` per claim) was documented but never executed by the client unaided | `../09-monitoring/incident-response.md` §5 | A documented-but-unpracticed procedure strands the audit team at the worst moment | No code change; a client audit-team dry-run was run and confirmed live with Renata Vance. Attested here (a receipt, not a machine log — see §7) |

**"Ask the pod" result.** After the fixes, Wes Carter re-ran the read-only sweep. It returned **zero**
undocumented knowledge: every convention now lives in the repo (`CLAUDE.md`, the tier map, the runbook),
and the one genuinely deep piece of reasoning — *why* the store is in-memory — lives in ADR-007, not in
anyone's head. The audit gate condition ("`ask the pod` returns zero results") is met.

## 5. The transfer gap the shadow flip exposed

The most valuable finding did not come from the static sweep — it came from watching the client drive.
On **spec 0018 (postal-code ZIP+4 → ZIP-5 normalization in the match key)**, orchestrated by Devin
Okoro, Devin initially labeled the spec **MEDIUM**. The pod Checker (Wes Carter) did not take the
keyboard; he asked: *"What does the risk-tier map say about a change to the match key?"* Devin re-read
the map, relabeled the spec **HIGH**, and the security-review + named sign-off fired as designed. That
coaching moment **is** finding F3 — the rule was under-documented — and it is why F3's fix was made the
Client Setup Owner's own change. The gap closed at its source. Full shadow-flip log in
`close-gate-evidence.md` §1.

## 6. Client Setup Owner ownership — merge history, not a title

Merge history is the test of an owner. Devin Okoro's is real:

- **Merged the audit fixes** F1, F2, F3, F4 above — his commits, on `harbor-mutual/harbor-claims`,
  each reviewed non-author by Sana Iqbal.
- **Shipped a harness change of his own:** the F3 fix — documenting the match-key→HIGH rule inline in
  `risk-tier-map.md` and adding a match-key self-check line to the PR template — was his improvement,
  motivated by the gap he personally hit on spec 0018. Not an assigned fix handed to him; a correction
  he identified and drove.
- **The no-role-without-a-deputy rule transferred.** Sana Iqbal is Devin's named deputy and reviewed
  every one of his harness changes; the pod's both-eyes discipline (Wes Carter deputized Rob Feld)
  now runs on the client's side.

A Setup Owner named in a deck who never merged anything is a label. Devin's merge history makes him the
owner in fact.

## 7. Honest gaps — where the harness is not machine-enforced

Overclaiming here would be its own transfer risk. The truth:

- **Many phase exit conditions are advisory REVIEW, not machine gates.** The hard, machine-enforced set
  is the five CI checks + branch protection + the Stop hook. The phase-gate *exit conditions* (e.g.
  "runbook complete," "retrospective done," "stakeholder approved") are human-judged REVIEW items — the
  `SHOULD`-severity cross-reference findings carried through phases 1, 2, 3, 7, and 8 in the gate log
  are exactly these advisories, and they were carried forward by judgment, not blocked. This is by
  design, but the client must know which conditions the machine enforces and which a human must still
  read. Devin documented the enforced-vs-advisory split so the distinction lives in the repo, not in
  pod memory.
- **The human rituals leave receipts only where authored.** Of the roughly 42 human rituals the method
  prescribes across the engagement, the machine captured the ones that touch an artifact or a gate;
  the rest — walkthroughs, coaching questions, the audit dry-run in F5 — exist as attestations in
  documents like this one, signed and dated, not as machine logs. That is honest bookkeeping, not a
  hidden gap: a receipt with a name and a date is the record. But a client expecting a machine trail
  for every ritual would be mistaken, and they have been told so.
- **Code-owner review is only as real as the team handle.** F1 armed it correctly, but on a repo with a
  single active collaborator the admin-bypass actor still exists in the ruleset; the rule becomes fully
  load-bearing the moment the client team has two active reviewers. Devin and Sana are that pair now.

**Audit verdict:** the harness ran as intended — gates enforced with no bypass, the HIGH-risk sign-off
exercised and effective, artifacts consumed downstream, and the transfer gaps found, fixed, and merged
by the client's own owner. The residual gaps are named above and documented in the repo, not left in
anyone's head.

**Signed:** Wes Carter, pod (audit) — 2026-07-24 · **Fixes owned and merged:** Devin Okoro, Client Setup Owner — 2026-07-24
