# Requirements — Harbor Claims (FNOL Intake)

**Phase:** Requirements (Phase 1) · **Date:** 2026-07-24 · **Sponsor:** Priya Nadler · **Owner:** Maya Chen
**Traces to:** Phase 0 `problem-statement.md`, `success-criteria.md`, `constraints.md`, `phase1-handoff.md`

This document decomposes the Discovery problem statement into verifiable functional requirements, the business rules that govern the safety-critical matching behavior, and the traceability from every P0/P1 requirement back to a Phase 0 stakeholder pain. Non-functional requirements live in `non-functional-requirements.md`; epics in `epics.md`. No document intake was performed in Phase 0, so no Source Document column appears below — the source of every requirement is the Discovery interview and its artifacts.

## Summary

| Domain | P0 | P1 | P2 | P3 | Total |
| --- | --- | --- | --- | --- | --- |
| Intake Contract | 3 | 0 | 0 | 0 | 3 |
| Matching & Deduplication | 5 | 0 | 0 | 0 | 5 |
| No-Policy Safety | 1 | 1 | 0 | 0 | 2 |
| Claim Report History | 0 | 1 | 0 | 0 | 1 |
| Audit Trail | 1 | 1 | 0 | 0 | 2 |
| Channel Support | 0 | 1 | 0 | 0 | 1 |
| Late Reconciliation | 0 | 0 | 0 | 1 | 1 |
| **Total** | **10** | **5** | **0** | **1** | **16** |

Priority key: **P0** launch blocker · **P1** core value · **P2** enhances · **P3** future.

## Functional Requirements

| ID | Requirement | Priority | Domain | Source |
| --- | --- | --- | --- | --- |
| FR-01 | The system SHALL accept a structured FNOL intake request and return a single claim id plus a decision outcome. | P0 | Intake Contract | Discovery interview |
| FR-02 | The system SHALL validate every intake request at the boundary and reject malformed requests with field-level errors, creating no claim. | P0 | Intake Contract | Discovery interview |
| FR-03 | The system SHALL return, with every accepted request, the decision outcome (`Created` / `MatchedExisting`) and whether the claim is new or pre-existing. | P0 | Intake Contract | Persona: Tomás Ellery |
| FR-04 | The system SHALL, on a repeat report of the same loss where a policy number is present and the report falls within the same-loss window, return the first claim's id without creating a new claim. | P0 | Matching & Deduplication | Success Dimension 2 |
| FR-05 | The system SHALL, on a report matching an existing claim's match key but arriving outside the same-loss window, create a new claim. | P0 | Matching & Deduplication | Discovery interview |
| FR-06 | The system SHALL determine "same loss" (policy present) from the match key: policy number + loss date + normalized loss location + loss type. No other field participates in the match decision. | P0 | Matching & Deduplication | Q-01 |
| FR-07 | The system SHALL measure the same-loss window as 168 hours (7 days), anchored on the first accepted report's server timestamp, inclusive of the 168-hour boundary. | P0 | Matching & Deduplication | Q-02, Q-03 |
| FR-08 | The system SHALL create a separate claim when two reports share a policy number and fall within the window but differ on loss date, normalized location, or loss type. | P0 | Matching & Deduplication | Success Dimension 1 |
| FR-09 | The system SHALL create a separate claim for every report that arrives with no policy number, and SHALL never merge two policy-less reports into each other. | P0 | No-Policy Safety | Constraint: non-waivable safety rule |
| FR-10 | The system SHALL, on the no-policy path, record an advisory "possible duplicate" signal referencing candidate claim ids that share soft signals (loss date + normalized location), without ever influencing the claim id returned. | P1 | No-Policy Safety | Q-05 |
| FR-11 | The system SHALL, when an in-window policy-present repeat carries new detail, append the incoming report as an immutable record to the existing claim and return the unchanged claim id, never editing prior records in place. | P1 | Claim Report History | Q-04 |
| FR-12 | The system SHALL write a structured, queryable audit record for every intake event and every match decision, including rejections. | P0 | Audit Trail | Constraint: SOC 2 |
| FR-13 | The system SHALL allow the full intake history of a claim to be reconstructed from audit records queried by claim id, and each report traced by report id. | P1 | Audit Trail | Success Dimension 4 (stretch) |
| FR-14 | The system SHALL apply identical matching behavior regardless of channel, record the originating channel on every report, and return the same claim id for an in-window policy-present repeat submitted through a different channel. | P1 | Channel Support | Q-08, Success Dimension 2 (stretch) |
| FR-15 | Reconciling a later-arriving policy number onto a claim first reported without one is **out of v1 scope**; the design SHALL leave an extension seam for it. | P3 | Late Reconciliation | Q-06 |

## Business Rules

Behavioral constraints that govern the requirements above. These are invariants, not capabilities — every acceptance criterion must hold them.

| ID | Rule | Rationale | Non-waivable |
| --- | --- | --- | --- |
| BR-01 | Over-merging two distinct losses is the highest-severity defect. When evidence to match is absent or ambiguous, the system creates a new claim rather than risk a merge. Safety outranks completeness. | Constitution Principle 1; Success Dimension 1 (hard fail). | Yes |
| BR-02 | Two reports that both lack a policy number are never merged into each other under any circumstances. | No safe key exists on the no-policy path; this is where over-merge risk peaks. | Yes |
| BR-03 | The same-loss window is exactly 168 hours, anchored on the first accepted report's server-assigned UTC timestamp, and is inclusive at the 168-hour boundary (a report at elapsed = 168h matches; at 168h + 1s does not). | Deterministic, service-owned anchor; self-reported loss dates may be approximate. Resolves Q-02, Q-03. | No |
| BR-04 | The match key for a policy-present report is exactly: policy number + loss date (calendar date) + normalized loss location + loss type. Reporter and insured identity do NOT participate in matching. | An agent and a policyholder can report the same loss; keying on reporter identity would wrongly split a true duplicate. Resolves Q-01. | No |
| BR-05 | A claim and its reports are immutable once written. New detail on a repeat report is appended as a new report record; prior records are never edited in place. Corrections are new records. | Constitution Principle 5; SOC 2 evidence integrity. | Yes |
| BR-06 | No intake decision — `Created`, `MatchedExisting`, or `Rejected` — may occur without its audit record being written in the same unit of work. | Constitution Principle 4; closes the SOC 2 exceptions. | Yes |

### Location normalization (supporting definition for BR-04)

"Normalized loss location" means the loss location reduced to a canonical form before comparison: trimmed, case-folded, whitespace-collapsed, and — where a structured address is supplied — compared on postal code + street line. Free-text-only locations compare on the case-folded, whitespace-collapsed string. Normalization is deterministic and is itself audited (the normalized form is recorded on the audit record) so a match decision can be replayed.

## Error Specifications (P0/P1)

Each P0/P1 requirement states what it **Accepts**, what it **Returns** on success, and every **Error** case with explicit behavior. Expected failures surface as `Result<T>` (Constitution Principle 2), never exceptions.

**FR-01 — Accept intake request**
- Accepts: `channel`, optional `policyNumber`, `lossDate`, `lossLocation`, `lossType`, at least one of `reporterIdentity` / `insuredIdentity`, optional `description`. Server assigns `reportId` and `reportTimestamp` (UTC).
- Returns: `IntakeResult` = { `claimId`, `outcome` ∈ {Created, MatchedExisting}, `isNewClaim` (bool), `reportId` }.
- Errors: malformed body → delegated to FR-02. Duplicate `reportId` replay (same report submitted twice by a retrying client) → returns the same `IntakeResult` idempotently, no second decision, one audit record annotated as a replay.

**FR-02 — Validate at boundary**
- Accepts: a candidate intake request.
- Returns: on valid input, control passes to matching (FR-04+).
- Errors: missing required field (`channel`, `lossDate`, `lossLocation`, `lossType`, or all identities absent) → `Result.ValidationFailure` with one field-level message per offending field; no claim created; a `Rejected` audit record is written (BR-06). `lossDate` in the future or `channel` not in {Phone, Web, Agent} → validation failure, same behavior.

**FR-03 — Return decision outcome**
- Accepts: the outcome of a matching decision.
- Returns: `outcome` and `isNewClaim` on the response so an intake agent can tell a caller whether the claim already existed.
- Errors: none beyond FR-01/FR-02; the outcome is always one of the closed set.

**FR-04 — Idempotent in-window repeat (policy present)**
- Accepts: a valid request whose match key (BR-04) equals an existing claim's and whose elapsed time from that claim's anchor ≤ 168h.
- Returns: `{ claimId = existing, outcome = MatchedExisting, isNewClaim = false }`.
- Errors: if two such requests race, exactly one claim exists and both return its id (concurrency invariant, see NFR-09); never two claims for one match key in window.

**FR-05 — Out-of-window repeat → new claim**
- Accepts: a valid request whose match key equals an existing claim's but elapsed time > 168h.
- Returns: `{ claimId = new, outcome = Created, isNewClaim = true }`.
- Errors: none specific; boundary handling defined by BR-03.

**FR-06 — Match key definition**
- Accepts: a valid policy-present request.
- Returns: the computed match key used for lookup; the key's components are recorded on the audit record.
- Errors: if `policyNumber` is absent this rule does not apply — the request follows the no-policy path (FR-09).

**FR-07 — Window semantics**
- Accepts: an existing claim's anchor timestamp and an incoming report timestamp.
- Returns: `inWindow` = (incoming − anchor) ≤ 168h, boundary inclusive.
- Errors: clock skew is avoided by using a single server-side UTC clock for both anchor and incoming timestamps (see AQ-03 in the handoff); client-supplied timestamps are never used for the window.

**FR-08 — Distinct loss on same policy not merged**
- Accepts: a valid request sharing `policyNumber` with an existing in-window claim but differing on any of loss date / normalized location / loss type.
- Returns: `{ claimId = new, outcome = Created, isNewClaim = true }`.
- Errors: none; this is the safety-preserving default (BR-01).

**FR-09 — No-policy reports never merge**
- Accepts: a valid request with `policyNumber` absent.
- Returns: `{ claimId = new, outcome = Created, isNewClaim = true }` — always a distinct claim.
- Errors: none. There is no code path by which two policy-less reports return the same claim id (BR-02); this is enforced by a test that must be able to fail.

**FR-10 — Possible-duplicate advisory (no-policy path)**
- Accepts: a valid policy-less request plus the set of existing claims sharing loss date + normalized location.
- Returns: the claim is still created (FR-09); the audit record carries `possibleDuplicateCandidates` = the matching claim ids (may be empty). Advisory only.
- Errors: the advisory computation MUST NOT influence the returned claim id; a failure to compute the advisory degrades to an empty candidate list and is logged, never blocking intake.

**FR-11 — Immutable append of new detail**
- Accepts: an in-window policy-present repeat (FR-04) carrying fields not on the original report.
- Returns: `{ claimId = existing, outcome = MatchedExisting, isNewClaim = false }`; the new report is appended to the claim's report list.
- Errors: an attempt to mutate an existing report record is a programming error (throws, not a `Result`) — corrections are always new records (BR-05).

**FR-12 — Audit every decision**
- Accepts: any intake decision (`Created`, `MatchedExisting`, `Rejected`).
- Returns: a persisted audit record whose required fields are listed below.
- Errors: if the audit record cannot be written, the decision is not committed — no claim is created or matched without its audit record (BR-06); the caller receives a `Result` failure and the intake may be safely retried.

**FR-13 — Reconstruct claim history**
- Accepts: a `claimId`.
- Returns: the ordered set of audit records for that claim, sufficient to reconstruct every report that touched it.
- Errors: unknown `claimId` → empty result, not an error.

**FR-14 — Channel-agnostic behavior**
- Accepts: a valid request on any `channel` ∈ {Phone, Web, Agent}.
- Returns: matching behavior identical to every other channel; `channel` recorded on the report and audit record.
- Errors: an unrecognized channel is a validation failure (FR-02), not a silent default.

### Required audit-record fields (resolves Q-07)

Every audit record (FR-12) carries: `auditId`, `reportId`, `claimId`, `channel`, `reporterIdentity`, `decisionOutcome` ∈ {Created, MatchedExisting, Rejected}, `policyNumberPresent`, `matchKeyComponents` (policy, loss date, normalized location, loss type), `windowAnchorTimestamp`, `elapsedHoursFromAnchor`, `inWindow`, `possibleDuplicateCandidates`, `rejectionReasons` (when Rejected), `ruleVersion`, `specId`, and the record's own UTC `timestamp`. **Sign-off authority (Q-07):** Priya Nadler confirms these fields satisfy the SOC 2 auditor's expectation for a claim-integrity decision trail; Harbor Mutual's compliance function is the escalation backstop if the auditor requests more.

## Traceability Matrix

Every P0 and P1 requirement links to a Phase 0 stakeholder pain and the success dimension it advances.

| Requirement | Phase 0 Pain (persona) | Success Dimension |
| --- | --- | --- |
| FR-01 | No shared intake step exists; each channel writes claims directly (Maya Chen). | Enables all dimensions |
| FR-02 | Thin/absent data at intake risks bad decisions (Dana Ruiz). | D1 Safety |
| FR-03 | Tomás cannot tell during a call whether a loss is already on file. | D2 Idempotency |
| FR-04 | Same loss reported twice opens two claims; policyholder gets two numbers (Sam Okafor, Tomás Ellery). | D2 Idempotency |
| FR-05 | A genuinely new loss on a known policy must still open its own claim (Dana Ruiz). | D1 Safety |
| FR-06 | "Which fields mean same loss?" was undefined, risking wrong merges (Maya Chen). | D1 Safety |
| FR-07 | Off-by-one window ambiguity is where both failure modes live (R-02). | D1 / D2 |
| FR-08 | Two distinct losses on one policy must never collapse into one (Maya Chen). | D1 Safety |
| FR-09 | ~28% of FNOLs arrive with no policy number — the most dangerous path. | D1 Safety |
| FR-10 | Adjusters still want a hint when a policy-less report looks like a duplicate (Dana Ruiz). | D3 Efficiency |
| FR-11 | Call-backs add detail; that detail must not spawn a claim and must not be lost (Dana Ruiz, Sam Okafor). | D2 Idempotency |
| FR-12 | Inconsistent duplicate-closure trail drew 2 SOC 2 exceptions (Priya Nadler, Auditor). | D4 Auditability |
| FR-13 | Auditor wants to reconstruct a claim's intake history without adjuster narrative. | D4 Auditability |
| FR-14 | Agent-plus-policyholder double entry across channels spawns duplicates (Independent Agent). | D2 Idempotency |

FR-15 (P3) is documented for scope clarity and carries no P0/P1 traceability obligation; it advances no v1 success dimension and is deferred by decision (Q-06).
