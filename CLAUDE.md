# Harbor Claims

## What this is
Harbor Mutual's **claims intake service** — the front door for a first notice of loss (FNOL).
An intake rep (or an upstream channel) posts a loss report; the service opens a claim and hands
back its id. It is a small ASP.NET Core service today, deliberately early: the business outcome it
serves is **every reported loss becomes exactly one claim, fast** — no duplicate claims for one
event, no dropped reports.

**Stack:** .NET 10 (minimal API) / xUnit + WebApplicationFactory / in-memory store (persistence not
yet wired) / Azure (planned) / GitHub Actions
**Build / test / verify:** `dotnet build HarborClaims.slnx` · `dotnet test HarborClaims.slnx` · `dotnet format HarborClaims.slnx --verify-no-changes`
**Done means the hook lets you stop.** A change is finished when it is proven against its
spec by something other than its author — not when the code exists. The blocking Stop hook
will not let you end a turn on a red test or a broken build.

---

## The one rule
Claude drafts and interrogates; humans decide and own. Every gate below exists to enforce it:
a machine reports, a named human signs.

## The build loop (every story runs this)
**Intent → Delegate → Discern → merged & deployed to dev.**
- **Intent** — a human writes a short, testable spec (`specs/NNNN-name.md`). No spec, no build.
- **Delegate** — you (the agent) plan and build inside the spec's stated bounds. The plan is
  approved before code on MEDIUM/HIGH work.
- **Discern** — automated gates plus a **non-author** human check it before it is trusted.

## Definition of Ready (a story before anyone builds it)
- Acceptance criteria pass the **vague-line test**: *could two people build different things
  from this line?* If yes, it's a wish, not a check — rewrite it.
- Scope in / out stated. The silent decisions answered (no open decision-list item for this story).
- A **risk tier** assigned. The harness context named.

## Definition of Checked (a change before it merges)
Proven against its spec by something other than its author. Written is cheap; **checked is the bar.**
The climb is set by risk tier — see the checking ladder below.

---

## Risk taxonomy (the tier sets the gates)
Assigned by the **pod lead** at intent triage, recorded in the spec, and lived here so
agents see it too. **Challenges escalate up, never down, without discussion.**

| Tier | Lands here | Triggers |
|---|---|---|
| **HIGH** | Auth / identity, payments, PII / claimant data, schema migrations, public API contract changes, IaC / pipeline changes, **prompt / model / tool-definition changes**, anything hard to undo | Tight agent permissions · full checking ladder · security-reviewer pass · **named human sign-off recorded in the PR** |
| **MEDIUM** | New business logic (claim intake rules, dedup, triage), external integrations, changes to shared internal services | Standard permissions · grader + non-author human Checker |
| **LOW** | Copy, internal tooling, additive CRUD on established rails | Lighter review; grader + mechanical gates still run |

## The checking ladder (you don't run every change up all five rungs)
| Rung | Check | Catches |
|---|---|---|
| 1 | Done-rule in this file | Sets the bar; persuasion only |
| 2 | Agent re-checks each turn | The agent's own mechanical slips |
| 3 | Blocking **Stop hook** | "Done" on red tests / broken build |
| 4 | Separate **grader** | The hole the author was blind to — check-by-check vs the spec |
| 5 | **Human / security gate** | Judgment calls no machine should own |

LOW stops after the grader's advisory + a light human look. MEDIUM = grader + Checker.
HIGH = all five rungs, including security-reviewer and a named human sign-off.

---

## Gated paths (extra review independent of the spec's risk tier)
Any change touching these is held to extra review and may trip the security gate:
- `**/Auth/**`, `**/Identity/**` — authentication / identity / authorization (not built yet; guarded ahead of it)
- `src/HarborClaims.Api/Claims/`, `**/Migrations/**` — the claims records + store, and schema migrations when persistence lands
- `.github/`, `.claude/hooks/`, `.claude/settings.json`, `scripts/rails/`, this `CLAUDE.md` — the pipeline and the rails themselves
- `infra/` — IaC is HIGH risk every time
- `prompts/`, model / tool definitions — none today; guarded ahead of any LLM feature

## Spec convention
One feature = one file `specs/NNNN-name.md` = one branch `spec/NNNN-name` = one squash-merged PR.
The spec is part of the diff so the reviewer sees intent and implementation in one view. The
seven parts: **Goal · Why · Scope in/out · Acceptance checks · Risk tier · Delegation plan
(what you may touch, what's gated) · Checking plan (which rungs).** Template: `spec-template.md`.

## Repo etiquette
- Branch `spec/NNNN-name`. You push **only to branches you create**, never to `main`.
- You **cannot approve or merge your own work** — platform-enforced.
- Every agent commit is **co-authored** (provenance in history).
- Squash merge; conventional-commit title (`type: description`, imperative, under 72 chars).

---

## Metrics discipline (so the dashboard doesn't lie)
- **When a metric has no data, report "no data" — never a fabricated zero.** A zero reads as a
  measured result and steers the room wrong.
- **Never tracked, never reported:** velocity, story points, PR count, lines of code. Agents
  inflate all of them.

## Data boundary & secrets (non-negotiable)
- Secrets live in Harbor Mutual's Key Vault and GitHub secrets. **Never in code, never in this file,
  never in specs.** A key in a commit is the one unrecoverable mistake.
- The Anthropic key is Harbor-Mutual-procured under their own agreement.
- Claimant data is regulated (PII). Tag genuinely sensitive material out of agent context. When
  real persistence and claimant records land, write `docs/data-flow-brief.md` — a one-pager on what
  data agents may see, where it flows, and what stays out of context — and reference it here. The
  in-memory skeleton holds only test data today.

---

## Agentic work
This service ships **no LLM-powered features today**, so no eval gates run here. If that changes,
the delivery standard's agentic rules apply and are non-negotiable: **evals are acceptance
criteria** (a versioned golden set + threshold, run in CI like tests), and **prompt / model /
tool-definition changes are HIGH risk** and run the eval-regression gate. No drive-by prompt edits.

---

## Stack standards — .NET 10

**Current shape (read the code, not just the standard):** a single minimal-API project,
`src/HarborClaims.Api`. Endpoints are thin and delegate to `ClaimsService` over an in-memory
`ClaimsStore`. There is no MediatR, EF Core, or FluentValidation yet — the service is early, and
YAGNI applies. The standards below are where it goes **as complexity warrants**, not a claim about
what exists today. `@./.claude/rules/clean-architecture.md` and `@./.claude/rules/testing.md` carry
the depth.

- **Architecture (target):** Clean Architecture, dependencies point inward; introduce CQRS via
  MediatR and FluentValidation-at-boundaries only when the endpoint count and branching justify it.
  One class per file, files under 400 lines.
- **Immutability first:** `IReadOnlyList<T>` / `IReadOnlyDictionary<K,V>` on public surfaces.
  `record` for value types (`Claim`, `FnolReport` are records) — never mutate one, re-create it.
- **Error handling:** `Result<T>` for expected failures (validation, business rules) via
  `Result<T>.Success(v)` / `Result<T>.Fail(msg)`. Exceptions only for the genuinely exceptional.
  Never swallow errors; structured JSON logging.
- **DI & config:** registrations live in `Program.cs` today (`ClaimsStore` singleton, `ClaimsService`
  scoped); extract to per-layer `Add*Dependencies()` when a second project appears. `IOptionsMonitor<T>`
  for config.
- **Project defaults:** `<ImplicitUsings>enable</ImplicitUsings>` and `<Nullable>enable</Nullable>`
  in every `.csproj` (already set).
- **Tests:** xUnit, Arrange-Act-Assert, `WebApplicationFactory<Program>` for the API. Mock only
  external services and time (`TimeProvider`). 80% coverage floor on new code. Name
  `MethodName_Scenario_ExpectedResult`.
- **Common gotchas (things the code won't tell you):**
  - `ClaimsStore` is a singleton in-memory `ConcurrentDictionary` — **data does not survive a
    restart**, and every integration test gets a fresh app so state never leaks between tests.
  - `ClaimsService.Intake` today **always opens a new claim** — reporting the same loss twice yields
    two claims. That is the seam **spec 0016** closes (the duplicate-claim merge rule).
