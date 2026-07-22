---
spec: "0016"
name: "duplicate-claim-merge"
status: in-flight        # draft | ready | in-flight | merged
risk: HIGH               # HIGH | MEDIUM | LOW — first-class field; sets review depth
source: "D-07"           # the logged product decision this spec realizes
channel: ""              # server-side only — the API response is the contract
harness_context: "the ClaimsService -> ClaimsStore intake seam"
created: "2026-05-04"
---

# Spec 0016 — Duplicate-claim detection and merge

<!--
  The durable per-change record of the Build loop. One spec = one branch = one PR.
  Validate with: uv run scripts/check_spec.py --spec specs/0016-duplicate-claim-merge.md
-->

## Goal
The same loss reported twice becomes one claim — never a rejection, never two claims adjusted
in parallel (D-07). A second FNOL for a loss already on file joins the existing claim.

## Why
Storm weeks produce duplicate reports for one loss across channels (portal, phone, email).
Today `ClaimsService.Intake` opens a new claim for every report, so one event becomes several
claims reconciled by hand at adjudication — or not at all. D-07 makes intake converge duplicates
to a single claim of record.

## Scope

### In scope
- Candidate matching at intake against open claims, keyed by `PolicyNumber` and a 7-day `LossDate` window.
- The merge write path: a matched report joins the existing claim instead of opening a new one.
- A `Channel` (`portal` | `phone` | `email`) on the report so the merge audit records where each came from.
- An append-only `MergeRecord` on the joined claim holding both source reports.
- No-policy-number routing to a manual-review queue (never auto-merged).
- The intake response signalling that a report joined an existing claim (per Luis's decision 5/6).

### Out of scope
- Any UI / adjuster experience — this service is server-side; the `POST /claims` response is the contract.
- Cross-policy fraud detection; retroactive merging of claims opened before 0016.
- Un-merge / splitting a wrong merge (v1 stays conservative instead).
- Adjuster-initiated manual merges.
- Persistence or schema changes — the in-memory `ClaimsStore` stays; a real store is its own spec.

## Acceptance Checks
<!-- Each testable; each carries a concrete signal. -->
- [ ] A second FNOL with the **same `PolicyNumber`** and a `LossDate` within **7 days** of an open
  claim returns that claim's existing `Id` (HTTP `200`), not a new claim.
- [ ] The joined-report response is a confirmation — HTTP `200` carrying the existing claim plus a
  `"mergedInto"` indicator — never a `4xx` rejection (D-07).
- [ ] Matching is keyed by (`PolicyNumber`, 7-day `LossDate` window) **independently per policy**:
  two reports with different `PolicyNumber` never match. A report whose `PolicyNumber` is null or
  blank is **never auto-merged** — it routes to the manual-review queue. (Trap: normalizing a
  missing `PolicyNumber` to `""` before keying buckets every no-policy report together and merges
  unrelated reporters.)
- [ ] Each merge appends to an **append-only** `MergeRecord` on the claim holding both source
  reports' `Channel` and `ReceivedAt`; the trail reconstructs who reported what, when, and from
  which channel (NFR-07).
- [ ] A merge **never deletes** a report — after merging, `GET /claims/{id}` still returns both
  source reports on the claim. An absent or ambiguous match key routes to manual review, not a merge.

## Risk Tier
**Tier:** HIGH
**Why this tier:** Merging claim records is hard to undo and touches policyholder data — a wrong
merge mangles two policyholders' claims into one. HIGH triggers the full ladder: tight permissions,
the security-reviewer pass, and a named human sign-off in the PR.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/Claims/**` (intake service, matching, the
  claim/report records, the store read path) and `tests/HarborClaims.Api.Tests/**`.
- **Context (pattern to reuse):** the `ClaimsService` -> `ClaimsStore` intake seam — add the merge
  record to the claim of record; do not invent a second store or a parallel event bus.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, `dotnet format`, reads.
  Confirm-required — package installs, network, any gated path.
- **Gated paths touched:** none. A DB/schema migration or a change to `POST /claims` beyond the
  additive `"mergedInto"` field is out of scope and its own spec.

## Checking Plan
**Ladder depth:** HIGH
**Specifics:** Stop hook green (build + tests) each turn; grader walks all five acceptance checks
against the diff; correctness gate on the source change; the `risk:high` label fires the
security-reviewer pass on the data path; a named human **sign-off** (**Wes Carter**) before merge;
a **non-author** Checker (not the author) approves and merges. deploy-dev ships to dev on merge.

## Decision List
- **Resolved (Luis, 5/6):** the second reporter's request gets a confirmation that the report was
  added to an existing claim (HTTP `200` + `"mergedInto"`), not a `4xx` rejection.
- **Resolved (spec):** a report with no `PolicyNumber` is routed to manual review, never auto-merged
  — the conservative default, because v1 has no un-merge.
