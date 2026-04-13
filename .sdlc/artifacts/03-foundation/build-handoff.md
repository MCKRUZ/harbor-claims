# Foundation → Build handoff — Harbor Claims

Authored at Foundation close, **Fri 2026-04-10**. This is what the Build loop receives once: the
factory Foundation built, plus the ordered backlog it will consume one ready spec at a time. The
loop does not re-eat a bundle at a gate — it takes in a single `specs/NNNN-name.md` per trip.

## System state at handoff
- Walking skeleton live in Harbor's **dev** environment: `POST /claims` (intake) and
  `GET /claims/{id}` (fetch), over an in-memory `ClaimsStore`. A real store is a later spec.
- The five rails proven (see `.github/RAILS.md` shakedown): CI build/test/coverage, grader,
  correctness, security, deploy-dev. Branch protection armed for `main`.
- `CLAUDE.md` adapted; `risk-tier-map.md` frozen (this folder).

## What Build must honor (carried from earlier phases)
- **C-04** — the 15-business-day regulatory clock on a claim; date logic is timezone-sensitive.
- **ADR-001** — the read-replica staleness contract (relevant once persistence lands).
- **NFR-07** — claim actions are audit-logged (who did what, when, from which channel).
- **D-07** — the same loss reported twice becomes one claim (realized by spec 0016).
- **D-09** — ~61% of claims are "simple" and belong on a fast path (realized by spec 0015).

## The ordered backlog (the plan — one spec, one branch, one PR)
Tiers are defaults from `risk-tier-map.md`; the Pod Lead confirms per spec at triage. Numbering is
the durable spec sequence — a spec traces back to a D-/C-/REQ-/ADR- from an earlier phase, or it is
scope that crept in.

| Spec | Title | Tier | Traces to |
|---|---|---|---|
| 0001–0011 | Intake foundations: FNOL fields, fetch-by-id, validation, claim status, adjuster assignment, audit-log writer, loss-type catalog, … | mixed L/M, 0006 (schema) HIGH | REQ-series, NFR-07 |
| 0012 | Document upload for a claim | HIGH | REQ-041 (PII on the data path) |
| 0013 | Coverage-decision recording | MEDIUM | REQ-052 |
| 0014 | Adjuster worklist filtering | LOW | REQ-055 |
| **0015** | **Fast-path work queue (simple claims)** | **MEDIUM** | **D-09** |
| **0016** | **Duplicate-claim detection and merge** | **HIGH** | **D-07** |
| 0017+ | Un-merge / split (deferred), cross-channel reconciliation, surge hardening | TBD at triage | Q-18 |

**In flight at the current flow check:** 0012 (document upload) is in the security queue — it reads
on its own line because it clears slower. **Next ready specs:** 0015 (MEDIUM) and 0016 (HIGH).

## Open questions carried into Build
- **Q-18** — the surge load-test dataset (built from the 2024 CAT event). Owner: Priti Shah / Nadia
  Brooks. Needed for hardening pass 1.

## How Build is left (not now — recorded so the exit is known)
A **human declares the backlog feature-complete** (no checker can make that call), then
`phase7-handoff.md` is written and checked. `advance_phase.py` requires both before moving on.
