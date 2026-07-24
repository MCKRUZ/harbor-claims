# Risk-Tier Map — Harbor Claims (FNOL Intake Service)

**Phase:** Foundation (Phase 3) · **Date:** 2026-07-24 · **Setup Owner:** Rob Feld
**Mirrors:** `CLAUDE.md` (agents read the same taxonomy) · **Reads with:** `foundation-report.md`, `build-handoff.md`

This map assigns a risk tier to every codebase area so the loop applies the right ladder
before an agent writes a line. The tier drives agent permissions, the depth of the
checking ladder, whether a security pass fires, and whether a named human must sign off.

The one thing this product exists to get right: **never over-merge two distinct losses,
and never leak a duplicate under concurrency, without losing the audit trail.** That is
why the matching decision, the store, the no-policy path, and the audit unit-of-work are
**HIGH** — the highest-severity defect (BR-01) and the non-waivable safety rule (BR-02)
live there.

---

## 1. The risk taxonomy (what lands in each tier, what it triggers)

| Tier | What lands here | What it triggers |
| --- | --- | --- |
| **HIGH** | Auth/identity, personal or client data, schema migrations, public API contract changes, infrastructure and pipeline changes, AI-behavior changes (prompts/models/tool defs), and the matching/audit safety core — anything hard to undo or that can over-merge a loss | Tight agent permissions (`ask` on the path) · the full checking ladder · a security-review pass · a **named human sign-off** recorded in the PR · non-author + code-owner approval |
| **MEDIUM** | New business logic, external integrations, changes to shared internal services | Standard permissions · grader + mechanical gates + a non-author human Checker |
| **LOW** | Read paths and additive CRUD on established rails, catalog/config data, internal tooling, copy | Lighter review; the grader and the mechanical gates (build/test/coverage/spec) still run |

---

## 2. Tier map by codebase area (design sections S1–S10)

Sections are the `phase3-handoff.md` implementation breakdown. "Guarded path" means the
`security-review` workflow and code-owner review fire on it by path (§4).

| Area / section | Tier | Rationale |
| --- | --- | --- |
| **S3 — Match decision (pure)** | **HIGH** | The signature safety behavior. A wrong branch over-merges two distinct losses (BR-01) — the highest-severity defect. `risk:high` on every touch. |
| **S4 — Store ports + atomic `FindOrCreate`** | **HIGH** | Idempotency under concurrency (NFR-09). A race here leaks a duplicate claim id (R-08). Atomic compare-and-insert is the guarantee. |
| **S6 — No-policy advisory path** | **HIGH** | Where over-merge risk peaks (BR-02): two policy-less reports must **never** merge. Advisory is audit-only and structurally unable to influence the claim id. |
| **S5 — Audit record + unit-of-work** | **HIGH** | SOC 2 evidence integrity. No decision may commit without its audit record in the same unit of work (BR-06); an audit-append failure is a 503, not a silent success. |
| **S2 — Time + window** | **HIGH** | The 168 h inclusive boundary (BR-03) is where both failure modes live; an off-by-one over- or under-merges (R-02). Deterministic clock, no `DateTime.UtcNow`. |
| **S1 — Domain core (value objects, `MatchKey`, `LossLocation.Normalize`)** | **HIGH** | Location normalization feeds the match key; a normalization bug collapses distinct locations (ADR-001). Foundational to S3/S4. |
| **S8 — API surface: auth / security middleware** | **HIGH** | Identity and the public contract are the trust boundary. Guarded path (`/Security/`, `/Auth/`). Contract changes are hard to undo. |
| **S10 — Cross-cutting: CI gates, pipeline, infra** | **HIGH** | The rails and infra are the factory; a defect here ships in every change that rides them afterward. Guarded paths `^.github/`, `^.claude/hooks/`, `^scripts/rails/`, `^infra/`. |
| **S7 — Application orchestration (`IntakeService`, validators, `ReplayGuard`)** | **MEDIUM** | New business logic integrating the HIGH spine. Correct only if S1–S6 hold; carries the boundary validation and replay semantics but no new safety invariant of its own. |
| **S8 — API surface: endpoints, ProblemDetails, versioning (non-auth)** | **MEDIUM** | Public-facing but additive over the proven spine; contract-shape changes escalate to HIGH. |
| **S9 — Reconciliation seam (`NoOpReconciliationHook`)** | **LOW** *(inert in v1)* | Bound to a no-op; no section may call it. **Escalates to HIGH** the moment it is made live — reactivating retroactive matching reintroduces over-merge risk on the most dangerous path (FR-15, ADR-008). |

---

## 3. Tier map by requirement area (FR / epic)

| Requirement area | FRs | Tier | Rationale |
| --- | --- | --- | --- |
| Matching & deduplication | FR-04…FR-08 | **HIGH** | Success Dimension 1 (no over-merge, hard fail) + Dimension 2 (idempotency). |
| No-policy safety | FR-09, FR-10 | **HIGH** | Non-waivable BR-02; advisory must never touch the claim id. |
| Audit trail | FR-12, FR-13 | **HIGH** | SOC 2; atomic write, queryable by claim id and report id. |
| Intake contract & validation | FR-01, FR-02, FR-03 | **MEDIUM** | Boundary validation and the create path; correctness gate + human Checker. |
| Claim report history (append-only) | FR-11 | **MEDIUM** | Immutability (BR-05); appends must never edit in place. |
| Channel support | FR-14 | **MEDIUM** | Channel-agnostic contract; matching identical across channels. |
| Read path (fetch claim by id) | FR-13 read | **LOW** | Additive read over the proven store. |
| Late reconciliation | FR-15 | **LOW (deferred)** | Inert seam in v1; **HIGH if activated** — confirm deferral with Priya (R-07). |

---

## 4. Registered security gates (Phase 2 gates — MUST appear here)

These are the build-time security gates carried from Phase 2. A change to any guarded path
fires `security-review` (`security.yml`) **and** pulls the code owner (`CODEOWNERS`),
independent of the spec's declared tier — path-triggered, not just tier-triggered. The
`risk:high` label fires the same review even when no guarded path changed (e.g. the
matching data path in spec 0016).

| Guarded path (regex, `security.yml`) | Protects | Fires |
| --- | --- | --- |
| `^\.github/` | The CI/CD rails — the factory | security-review + code-owner |
| `^\.claude/settings\.json` | Agent permission posture | security-review + code-owner |
| `^\.claude/hooks/` | Stop gate & review gate (self-validation) | security-review + code-owner |
| `^scripts/rails/` | Branch-protection / rail scripts | security-review + code-owner |
| `/Auth/` , `/Identity/` | Authentication & identity | security-review + code-owner |
| `/Security/` , `/SecurityAttributes/` | Authorization & security policy | security-review + code-owner |
| `/Migrations/` | Schema / data migrations | security-review + code-owner |
| `^infra/` | Infrastructure-as-code (Azure dev/prod) | security-review + code-owner |
| **`risk:high` label** | The matching data path & any HIGH spec | security-review (path-independent) + named sign-off |

**Fail-closed guarantee.** A gated change whose security review cannot complete (missing
credential, API hiccup) **blocks** — it never passes. HIGH findings block until resolved or
a named `accepted-risk` sign-off is on the record. Overrides are always a *named human*,
never the agent.

---

## 5. How a tier changes the loop (quick reference for Build)

- **HIGH** → agent runs with tight permissions; plan-mode bounded to the spec; the Stop
  gate + full CI ladder + correctness + security-review all apply; a **named human signs
  off** in the PR (e.g. Wes Carter on spec 0016); a non-author + code-owner Checker merges.
- **MEDIUM** → standard permissions; CI + spec-gate + grader + correctness; a non-author
  human Checker merges.
- **LOW** → lighter review; the mechanical gates (build/test/coverage/spec) and the grader
  still run; a non-author Checker merges.

No tier removes the mechanical floor. CI green, a present spec, a run grader, and a
non-author approval are the minimum bar for **every** merge to `main`.
