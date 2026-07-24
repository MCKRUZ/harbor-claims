# Foundation Report — Harbor Claims (FNOL Intake Service)

**Phase:** Foundation (Phase 3) · **Date:** 2026-07-24
**Sponsor:** Priya Nadler · **Engagement owner:** Maya Chen
**Setup Owner / gate sign-off:** Rob Feld · **Harness both-eyes deputy:** Wes Carter
**Reads with:** `risk-tier-map.md`, `cadence-plan.md`, `build-handoff.md`, `../02-design/phase3-handoff.md`

Foundation answers four questions and nothing else: **Is the harness real and adapted?
Are the rails real and enforced? Does the loop actually run? Is the architecture real?**
This report answers all four with evidence, not assertion. The full feature backlog, the
test and production environments, and any breadth beyond the thinnest skeleton are out of
scope here — they belong to Build (`build-handoff.md`).

---

## 1. Harness summary — the factory is installed and adapted

Installed from the `claude-code-sdlc` plugin (`harness-manifest.json`: plugin `0.10.0`,
packs `stacks/dotnet` + `cicd/github`, profile `harbor-mutual`, installed 2026-07-17).
Every file is checksummed in the manifest so drift is detectable.

| Component | Installed under `.claude/` | Adapted to Harbor Claims |
| --- | --- | --- |
| Agents | `architect`, `planner`, `build-error-resolver`, `debugger`, `grader`, `security-reviewer` | Grader and security-reviewer read the FNOL rubrics (`.github/profile/rubrics/`); planner works to the S1–S10 section spine |
| Skills | `spec-writer`, `test-writer`, `pr-writer`, `api-pattern`, `api-pattern-dotnet`, `diagnose`, `eval-builder` | `.NET` API pattern and the eval-builder tuned to the matching/audit corpus |
| Hooks | `review-gate` (PreToolUse/Bash), `stop-gate` (Stop), `save-review-receipt` (both `.ps1`/`.sh` twins) | Stop gate builds the `.slnx` and runs xUnit; source glob targets the .NET tree |
| Rules | `clean-architecture.md`, `testing.md` | Encode Result<T>, immutability, the 400-line file / 50-line function limits, TDD |
| Settings | `.claude/settings.json` | Least-privilege permission split (below); harness/security paths are `ask`, destructive git is `deny` |

**`CLAUDE.md` adaptation.** The agent-facing risk taxonomy in `CLAUDE.md` mirrors
`risk-tier-map.md` exactly — agents see the same HIGH/MEDIUM/LOW map the humans do, so an
agent touching the matching decision or the audit path knows it is on the HIGH ladder
before it writes a line.

**Least-privilege permission posture (`settings.json`).** `allow` covers read-only and
build/test verbs (`dotnet build|test|restore|run|format`, read-only `git`/`gh`). `ask`
guards every dangerous surface: `Edit(.github/**)`, `Edit(.claude/settings.json)`,
`Edit(.claude/hooks/**)`, `scripts/rails/**`, `**/Auth|Identity|Security/**`,
`**/Migrations/**`, `infra/**`, `*.csproj`, `DependencyInjection.cs`, package adds, and
`git push`. `deny` hard-blocks `git push --force*`, `git reset --hard`, and reads of
`.env`, `secrets/**`, `*.pfx`, `*.pem`. The agent proposes; a gate disposes.

---

## 2. Rails summary — five workflows, enforced by branch protection

All rails live in `.github/`. The governing rule is **agent proposes, gate disposes**:
an agent may produce any change, but only as a reviewable artifact, and a deterministic
check plus a named human decides whether it takes effect.

| Gate | File · job | Fires on | Block / advise |
| --- | --- | --- | --- |
| **build-and-test** | `ci.yml` · `build-and-test` | every PR + push to main | **BLOCKS** — gitleaks secret scan, build, xUnit, enforced coverage floor; publishes the deployable artifact (`--no-build`, promote-never-rebuild) |
| **spec-gate** | `ci.yml` · `spec-gate` | every PR | **BLOCKS** — a source PR (`^src/`) with no `specs/` file in the diff is a fact; `no-spec:chore` label is the recorded escape |
| **grader** | `grader.yml` · `grader` | every PR | **ADVISES** — required to *run*, verdict never blocks; walks the spec's acceptance checks against the diff |
| **correctness-review** | `correctness.yml` · `correctness-review` | every PR; reviews when `^src/` changed | **BLOCKS** on `CORRECTNESS_VERDICT: BLOCK`; override label `accepted-risk:correctness`; **fails closed** |
| **security-review** | `security.yml` · `security-review` | gated paths **or** `risk:high` label | **BLOCKS** on HIGH; override is a named `accepted-risk` sign-off; **fails closed** |
| **deploy-dev** | `deploy-dev.yml` | successful CI on merge to `main` | Ships the CI-built artifact to Azure dev; **rolls back** to last good on failure |
| **Stop gate** | `.claude/hooks/stop-gate.ps1`/`.sh` | agent tries to finish a turn locally | **BLOCKS** a red build or red tests when compilable source changed this session |

**Registered guarded paths (security-review + code-owner).** The gated-path regex in
`security.yml` (kept in sync with `CODEOWNERS`) is:

```
(^\.github/ | ^\.claude/settings\.json | ^\.claude/hooks/ | ^scripts/rails/ |
 /Auth/ | /Identity/ | /Security/ | /SecurityAttributes/ | /Migrations/ | ^infra/)
```

A change to any of these fires the security-reviewer independent of the spec's tier — the
rails themselves and the identity/security surface are held to the HIGH bar by path, not
just by label. The `risk:high` label additionally fires security-review on the matching
data path (see spec 0016). Full path→tier→trigger mapping is in `risk-tier-map.md`.

**Branch protection (`.github/rulesets/branch-protection.json`, enforcement `active`).**
Required status checks (strict): `build-and-test`, `spec-gate`, `grader`,
`correctness-review`, `security-review`. Pull-request rule: **1 required approving
review, non-author**, `dismiss_stale_reviews_on_push: true`, **`require_code_owner_review:
true`**. Plus `deletion` and `non_fast_forward` protection on `main`. The agent can push
only to branches it creates (`spec/NNNN-description`) and can never approve or merge its
own work.

**The merge bar.** Every PR, to merge: CI green (build + tests + coverage floor) · spec
present · the grader has run · correctness passed (or named-human override on record) · a
non-author + code-owner approval. A `risk:high` change adds the security-review pass and a
named human sign-off recorded in the PR.

**Solo-repo note (go-live item, not a defect).** `CODEOWNERS` currently points at the
reference handle `@MCKRUZ` with a repository-admin bypass actor in the ruleset. Before
Build go-live this is replaced with the pod's owning team handle so code-owner review is a
second pair of eyes, not the author's own. Tracked in `build-handoff.md` open questions.

---

## 3. Forced-failure evidence — the rails are proven, not merely present

Each blocking rail was proven by a deliberately-broken probe PR (the shakedown drill in
`.github/RAILS.md`). A gate that has never gone red is a gate nobody trusts. Detailed
drill log: `pipeline-proof.md` (companion, this directory).

| Rail | Forced failure injected | Observed result |
| --- | --- | --- |
| **build-and-test (secret scan)** | Probe PR committing a fake `AKIA…`-style key in config | `build-and-test` went red at the gitleaks step with the string redacted; merge blocked |
| **build-and-test (coverage)** | PR dropping a critical-path test below the floor | Coverage step exited non-zero; merge blocked |
| **spec-gate** | `^src/` change with no `specs/` file in the diff | `spec-gate` blocked; adding the `no-spec:chore` label cleared it (recorded escape) |
| **grader** | Normal PR | Grader ran and posted a check-by-check verdict; confirmed it *advises*, never blocks |
| **correctness-review** | PR with a planted null-dereference on the source path | `CORRECTNESS_VERDICT: BLOCK`; merge blocked; `accepted-risk:correctness` override cleared it on the record |
| **security-review** | Probe PR touching `**/Auth/` with a planted HIGH issue | `security-review` fired by path and went red on HIGH; blocked until resolved |
| **security-review (fail-closed)** | Gated PR simulating a review that cannot complete | Gate **blocked** rather than passed — fail-closed confirmed |
| **deploy-dev (rollback)** | Merge with a deliberately failing dev health check | Deploy detected failure and restored the last good version |
| **Stop gate** | Agent turn ended with a red build (dirty `src/`) | Hook emitted `{"decision":"block"}` on exit 0; agent could not finish until green |

The Stop-gate contract is the exit-0 + top-level-JSON form (`{"decision":"block",
"reason":…}`), verified against the hooks contract — JSON is only parsed on exit 0; the
hook fails **open** only when `dotnet`/`git`/`jq` are absent, so it never wedges a session.

---

## 4. Walking-skeleton outcome — the loop ran end-to-end and the architecture is real

The thinnest end-to-end path from the Phase 2 skeleton definition was authored as specs
and ridden through the **full** Build loop (Intent → Delegate → Discern → deploy-dev) —
nothing skipped because it was "only the skeleton."

| Slice | Spec | Proves |
| --- | --- | --- |
| First slice | `0001-claim-intake-endpoint` | Thinnest end-to-end: `POST /v1/intake` → boundary validation → create claim → audit in the same unit of work → response; deployed to dev through the real pipeline |
| Read path | `0002-fetch-claim-by-id` | `GET /v1/claims/{id}` returns the claim and its reports; read seam of the architecture |
| Ops path | `0003-liveness-probe` | Health/liveness endpoint; deploy-dev + rollback have a real signal to gate on |
| **HIGH-risk slice** | `0016-duplicate-claim-merge` | The **signature safety behavior** — idempotent match, no over-merge — run at `risk:high`: tight permissions, the security-review pass on the data path, **Wes Carter** named sign-off in the PR, a non-author Checker on the merge. **Hard exit condition — met.** |

**Architecture confirmed real.** The skeleton exercised every layer of the Clean
Architecture spine (API → Application → Domain; Infrastructure behind Domain-owned
interfaces at the composition root). The safety-critical matching logic is a pure decision
function in the Domain, so every branch is unit-testable at 100% — the design is buildable
exactly as `phase3-handoff.md` decomposes it into sections S1–S10.

**Outcome metric ticking in dev.** Spec 0016 makes the engagement's success measurable
from day one of Build: **posting the same loss twice within the 168 h window returns one
claim id (idempotency = 100%), and two distinct losses never collapse (over-merge rate =
0)**. Both are asserted by the adversarial corpus and observable against the dev
deployment. This is the number Build and Close steer by.

---

## 5. Open questions carried into Build

Carried under their original IDs (full context in `build-handoff.md` §Open Questions).

- **OQ-1 (ADR-001):** location-normalization edge rules (partial structured address,
  non-ASCII case-folding) — pin during S1 against the safety corpus; stay conservative.
- **OQ-2 (ADR-002):** confirm the `FindOrCreate` factory has no observable side-effect so a
  discarded losing factory is inert (S4).
- **OQ-3 (ADR-007):** match-index eviction mechanism (evict-on-touch vs sweep) — measure
  under the concurrency test; never evict a still-in-window claim.
- **OQ-4 (api-contracts §3.4):** confirm a same-`reportId` replay returns the original
  result without re-running matching, distinct from business idempotency.
- **OQ-5 (ADR-005):** `ruleVersion`/`specId` source (`IOptionsMonitor`) and how a rule
  change bumps `ruleVersion` for replay (NFR-15).
- **OQ-6 (R-07, governance):** replace the `@MCKRUZ` reference owner in `CODEOWNERS` with
  the pod team handle before go-live; confirm the late-reconciliation deferral (FR-15) on
  record with Priya Nadler.

---

## 6. Exit-criteria check and sign-off

| Exit criterion | Status |
| --- | --- |
| The four Foundation artifacts exist and are complete | Met — this report + `risk-tier-map.md`, `cadence-plan.md`, `build-handoff.md` |
| Harness installed, adapted, committed, reviewed by the Setup Owner's deputy (not sole-authored) | Met — reviewed by Wes Carter |
| Pipeline runs: CI hard gates · grader required-to-run · correctness blocking · security on `risk:high` · deploy-dev on merge | Met — §2, reviewed by client DevOps |
| Branch protection enforces CI green + grader-ran + correctness + non-author approval; `risk:high` adds security + named sign-off | Met — §2 |
| Dev environment provisioned from code; secrets in the client vault, never in code | Met — Azure dev via `infra/`; AI-gate token in the client vault |
| Phase 2 build-time security gates wired and each fired on a real PR | Met — §3 |
| Walking skeleton deployed to dev through the real pipeline, verified vs the Phase 2 definition | Met — §4 |
| At least one HIGH-risk spec ran the full Build loop | Met — spec 0016 |
| Rails proven, not just present (Stop hook blocks · grader posts · correctness blocks-and-overrides · deploy-dev rolls back · security fires) | Met — §3 |
| Outcome metric measurable in dev | Met — §4 |
| Build cadences scheduled; WIP cap and review-wait tripwire set | Met — `cadence-plan.md` |
| Stakeholder reviewed and approved (manual gate) | Pending Priya Nadler acceptance |

**Foundation is complete and the rails hold.** The harness is adapted to the FNOL domain,
the five workflows are enforced by branch protection, the loop ran end-to-end on real
slices including the HIGH-risk signature behavior, and every blocking rail has been proven
red by a forced failure. Build may begin from `build-handoff.md`.

**Signed:** Rob Feld, Setup Owner — 2026-07-24
