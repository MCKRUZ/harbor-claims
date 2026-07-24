# Epics — Harbor Claims (FNOL Intake)

**Phase:** Requirements (Phase 1) · **Date:** 2026-07-24 · **Sponsor:** Priya Nadler · **Owner:** Maya Chen

One epic per P0 and P1 functional requirement. Each has a persona-framed narrative and Given/When/Then acceptance criteria — at minimum a happy path and one error/edge scenario. Every criterion is concretely verifiable (profile Phase 1 eval: Requirement testability). "Loss L" denotes a fixed loss event; timestamps are the server-assigned UTC report times.

---

## EP-01 — Accept an FNOL intake request (FR-01, P0)

**As** the call-center intake desktop (on Tomás Ellery's behalf), **I want** to submit a loss report to one shared intake endpoint **so that** I get back a single trustworthy claim id instead of always opening a new claim.

- **AC-1 (happy):** *Given* a valid report for loss L with a policy number, *when* it is submitted and no prior claim matches, *then* the response is `{ outcome: Created, isNewClaim: true, claimId: <new>, reportId: <assigned> }`.
- **AC-2 (replay):** *Given* a client retries the exact same submission with the same `reportId`, *when* it arrives a second time, *then* the same `IntakeResult` is returned, no second decision is made, and the audit record is annotated as a replay.

## EP-02 — Validate intake at the boundary (FR-02, P0)

**As** the delivery pod (Maya Chen), **I want** malformed reports rejected with field-level errors **so that** thin or bad data never drives a match decision.

- **AC-1 (happy):** *Given* a report with `channel`, `lossDate`, `lossLocation`, `lossType`, and at least one identity present, *when* submitted, *then* validation passes and matching proceeds.
- **AC-2 (error):** *Given* a report missing `lossType` and with a future `lossDate`, *when* submitted, *then* the response is a validation failure listing exactly those two fields, no claim is created, and a `Rejected` audit record is written.

## EP-03 — Return the decision outcome to the caller (FR-03, P0)

**As** Tomás Ellery, **I want** the response to tell me whether the claim already existed **so that** I can read the caller the right claim number without guessing.

- **AC-1 (existing):** *Given* loss L is already on file within window, *when* a repeat is submitted, *then* the response carries `outcome: MatchedExisting` and `isNewClaim: false` with the original claim id.
- **AC-2 (new):** *Given* no prior claim matches, *when* a report is submitted, *then* the response carries `outcome: Created` and `isNewClaim: true`.

## EP-04 — Idempotent in-window repeat returns the first id (FR-04, P0)

**As** a policyholder (Sam Okafor), **I want** reporting the same loss twice to return one claim number **so that** I don't receive two conflicting letters.

- **AC-1 (happy):** *Given* claim C exists for loss L on policy P (anchored at T0), *when* the same loss on policy P is reported again at T0 + 2 days, *then* the response returns C's id with `MatchedExisting` and no new claim is created.
- **AC-2 (cross-channel):** *Given* claim C was created from a phone report, *when* the same loss on policy P is reported via the web portal within window, *then* C's id is returned (behavior is channel-independent).

## EP-05 — Out-of-window repeat opens a new claim (FR-05, P0)

**As** Dana Ruiz (adjuster), **I want** a report matching an old claim's key but arriving after the window to open its own claim **so that** a genuinely new loss on a known policy is never folded into a stale one.

- **AC-1 (happy):** *Given* claim C anchored at T0, *when* a same-key report arrives at T0 + 8 days, *then* a new claim is created (`Created`, `isNewClaim: true`).
- **AC-2 (boundary):** *Given* claim C anchored at T0, *when* a same-key report arrives at exactly T0 + 168 h, *then* C's id is returned (boundary inclusive, BR-03); at T0 + 168 h + 1 s a new claim is created.

## EP-06 — Match key defines "same loss" (FR-06, P0)

**As** the delivery pod (Maya Chen), **I want** "same loss" pinned to policy + loss date + normalized location + loss type **so that** matching is deterministic and reviewable.

- **AC-1 (happy):** *Given* two reports agree on policy, loss date, normalized location, and loss type, *when* the second arrives in window, *then* they match and one claim id is returned.
- **AC-2 (identity irrelevant):** *Given* an agent and the policyholder report the same loss L on policy P with different reporter identities, *when* the second arrives in window, *then* they still match (reporter identity is not part of the key, BR-04).

## EP-07 — Window semantics are deterministic (FR-07, P0)

**As** the delivery pod, **I want** the window measured as 168 h from the first accepted report's server timestamp, inclusive **so that** boundary behavior has one unambiguous answer.

- **AC-1 (day 6/7/8):** *Given* claim C anchored at T0, *when* same-key repeats arrive at day 6, day 7, and day 8, *then* day 6 and day 7 return C's id and day 8 creates a new claim.
- **AC-2 (no client clock):** *Given* a report supplies a client timestamp that disagrees with the server, *when* the window is evaluated, *then* only the server UTC timestamps are used (client timestamp cannot shift the boundary).

## EP-08 — Distinct losses on one policy stay separate (FR-08, P0)

**As** Dana Ruiz, **I want** two different losses on the same policy in the same week to remain two claims **so that** a real claim is never silently destroyed by a merge.

- **AC-1 (happy):** *Given* claim C for a collision on policy P (loss date D1), *when* a hail loss on policy P with a different loss date/type is reported two days later, *then* a separate claim is created.
- **AC-2 (near-miss):** *Given* same policy and same loss date but a different normalized location, *when* the second report arrives in window, *then* a separate claim is created (any key-component difference blocks the merge, BR-01).

## EP-09 — No-policy reports never merge (FR-09, P0)

**As** the delivery pod (Maya Chen), **I want** every policy-less report to produce its own claim **so that** the worst-case over-merge on the no-policy path is structurally impossible.

- **AC-1 (happy):** *Given* two reports both with no policy number, identical name/date/location, arriving minutes apart, *when* both are submitted, *then* two distinct claims are created — never one.
- **AC-2 (invariant):** *Given* any sequence of policy-less reports, *when* processed, *then* no two of them ever return the same claim id (BR-02); this is proven by a test that fails if the code path is changed to merge them.

## EP-10 — Possible-duplicate advisory on the no-policy path (FR-10, P1)

**As** Dana Ruiz, **I want** a non-binding "possible duplicate" hint when a policy-less report resembles an existing claim **so that** I can review candidates without the service ever risking a merge.

- **AC-1 (happy):** *Given* an existing policy-less claim with loss date D and location X, *when* a new policy-less report with the same D and normalized X arrives, *then* a new claim is created AND its audit record lists the existing claim id in `possibleDuplicateCandidates`.
- **AC-2 (never binding):** *Given* the advisory computation fails, *when* intake runs, *then* the claim is still created with an empty candidate list — the advisory never blocks or alters the returned claim id.

## EP-11 — New detail appends immutably (FR-11, P1)

**As** Dana Ruiz, **I want** a call-back that adds detail to attach to the existing claim without losing anything **so that** I never re-key detail off a duplicate and history stays intact.

- **AC-1 (happy):** *Given* claim C for loss L, *when* an in-window repeat adds the other driver's name, *then* C's id is returned and the new report is appended to C's report list (both reports retrievable).
- **AC-2 (immutability):** *Given* an appended report, *when* any operation attempts to edit a prior report in place, *then* the operation is rejected as a programming error — corrections are only ever new records (BR-05).

## EP-12 — Every decision is audited (FR-12, P0)

**As** Priya Nadler and the SOC 2 auditor, **I want** a structured audit record for every intake and match decision **so that** the Q4 2025 claim-integrity exceptions are closed.

- **AC-1 (happy):** *Given* any decision (`Created`, `MatchedExisting`, or `Rejected`), *when* it is committed, *then* an audit record exists carrying all required fields (reportId, claimId, outcome, match-key components, window anchor, elapsed hours, inWindow, policyNumberPresent, candidates, rejection reasons, ruleVersion, specId, timestamp).
- **AC-2 (atomic):** *Given* the audit record cannot be written, *when* a decision is attempted, *then* the decision does not commit — no claim is created or matched without its audit record (BR-06), and the caller may safely retry.

## EP-13 — Reconstruct a claim's intake history (FR-13, P1)

**As** the SOC 2 auditor, **I want** to reconstruct a claim's full intake history from audit records **so that** I don't depend on adjuster narrative.

- **AC-1 (happy):** *Given* claim C touched by three reports, *when* audit records are queried by C's id, *then* all three decisions are returned in order, each traceable to its report id.
- **AC-2 (unknown):** *Given* an unknown claim id, *when* queried, *then* an empty result is returned (not an error).

## EP-14 — Channel-agnostic matching (FR-14, P1)

**As** an independent agent (Harbor's agent channel), **I want** matching to behave the same whichever channel filed the report **so that** an agent-plus-policyholder double entry returns one claim, not two.

- **AC-1 (happy):** *Given* a policyholder reported loss L on policy P by phone, *when* the agent files the same loss via the agent portal within window, *then* the phone claim's id is returned and the channel is recorded on both reports.
- **AC-2 (error):** *Given* a report with an unrecognized channel value, *when* submitted, *then* it is a validation failure (EP-02), not a silent default to a known channel.
