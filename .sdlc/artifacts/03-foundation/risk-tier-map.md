# Risk-tier map — Harbor Claims

Owner: **Maya Chen (Pod Lead)**. Frozen at Foundation close (2026-04-10), lived in CLAUDE.md so
agents see it too. The tier on a spec sets its checking climb; **challenges escalate up, never
down, without discussion.** This map says where a change *lands by default* — the Pod Lead can tier
a specific spec higher.

| Area / change | Default tier | Why |
|---|---|---|
| Claim record shape, the merge write path, dedup/matching logic | **HIGH** | Touches policyholder data; hard to undo (no un-merge in v1) |
| Any schema migration, a public `POST /claims` / `GET /claims` contract change | **HIGH** | Hard to undo; ripples to every consumer |
| `.github/**`, `.claude/hooks/**`, `.claude/settings.json`, `scripts/rails/**`, `CLAUDE.md`, branch protection | **HIGH** | A defect in the rails ships in every later change |
| `infra/**` (IaC) | **HIGH** | IaC is HIGH every time |
| Auth / identity / authorization (not built yet — guarded ahead of it) | **HIGH** | — |
| New business logic on established rails (intake rules, triage, fast-path, external integrations) | **MEDIUM** | New logic, nothing hard to undo |
| Additive read endpoints, internal tooling, copy, log/format tweaks within existing patterns | **LOW** | Lighter review; grader + mechanical gates still run |

**The gates each tier fires** (see CLAUDE.md "checking ladder"):
- **HIGH** — tight permissions · full ladder · security-reviewer pass · **named human sign-off in the PR**
- **MEDIUM** — standard permissions · grader + a non-author human Checker
- **LOW** — grader advisory + a light human look; the mechanical rails still run
