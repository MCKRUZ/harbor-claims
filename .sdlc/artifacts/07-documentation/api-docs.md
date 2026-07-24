# Harbor Claims — API Documentation (v1)

The Harbor Claims FNOL intake service exposes **three** HTTP endpoints under `/v1`. This
document is the operator-facing reference for callers (Harbor Mutual's channel front-ends). It
is kept in **lockstep** with the design source of truth, `.sdlc/artifacts/02-design/api-contracts.md`
§3–7; where this document and the contract disagree, the contract wins and the drift is a defect.

- Base path: `/v1` (URI versioning — see [Versioning](#versioning))
- Content type: `application/json` on success; `application/problem+json` on error (RFC 9457)
- Auth: bearer service credential on **every** endpoint (see [Authentication](#authentication))
- The service is **channel-agnostic**: `channel` is a required, audited field, never a route
  selector. Every endpoint behaves identically regardless of channel.

| Method | Path | Purpose |
| --- | --- | --- |
| `POST` | `/v1/intake` | Submit one FNOL report; get back a single claim id and the decision. |
| `GET` | `/v1/claims/{claimId}` | Read a claim: its id, anchor timestamp, and ordered reports. |
| `GET` | `/v1/claims/{claimId}/history` | Reconstruct the claim's decision history from audit records. |

---

## `POST /v1/intake`

Submit one FNOL report. The service validates it, decides **`Created`** vs
**`MatchedExisting`** (or rejects it), writes the audit record in the same unit of work as the
decision, and returns a single claim id.

### Request body

| Field | Type | Required | Notes |
| --- | --- | --- | --- |
| `channel` | enum `{Phone, Web, Agent}` | Yes | Recorded on the report and audit record. Unrecognized value → 400. |
| `policyNumber` | string | No | **Absent → the no-policy path: always a new claim, never merged.** |
| `lossDate` | date `YYYY-MM-DD` | Yes | Calendar date; must not be in the future (server UTC). Part of the match key. |
| `lossLocation` | object or string | Yes | Structured `{ postalCode, streetLine, ... }` or free text. Normalized before matching. |
| `lossType` | enum | Yes | e.g. `Collision`, `Hail`, `Theft`, `Water`, `Fire`, `Other`. Part of the match key. |
| `reporterIdentity` | object | Conditional | At least one of `reporterIdentity` / `insuredIdentity` is required. **Not** part of the match key. |
| `insuredIdentity` | object | Conditional | See above. |
| `description` | string | No | Free text; carried on the report, not matched. |
| `reportId` | UUID | No | Client may supply to make a retry idempotent (see [Idempotency](#idempotency)). If absent, the server assigns one. |

The server assigns `reportId` (when not supplied) and always assigns `reportTimestamp`.
**`reportTimestamp` is the sole time source for the 168-hour window** — client-supplied times
never move the window.

### Request example

```http
POST /v1/intake
Authorization: Bearer <service-credential>
Content-Type: application/json

{
  "channel": "Phone",
  "policyNumber": "HM-4471-88231",
  "lossDate": "2026-07-22",
  "lossLocation": { "postalCode": "04101", "streetLine": "88 Commercial St" },
  "lossType": "Water",
  "reporterIdentity": { "name": "Sam Okafor", "role": "Policyholder" },
  "description": "Burst pipe in basement, water damage to finished floor."
}
```

### Success response — `200 OK`

The body is an `IntakeResult`:

| Field | Type | Notes |
| --- | --- | --- |
| `claimId` | UUID | The single claim id the caller should trust. For a repeat, this is the **first** claim's id. |
| `outcome` | enum `{Created, MatchedExisting}` | The decision. |
| `isNewClaim` | bool | `true` iff a new claim was created by *this* request. |
| `reportId` | UUID | The id of this report (server-assigned or echoed). |

```json
200 OK
{
  "claimId": "6f9c2b7a-1d34-4e2f-9a01-2b8e5c7d4f10",
  "outcome": "Created",
  "isNewClaim": true,
  "reportId": "b21e7f44-9c0a-4d51-8f22-6a1b3c9e0d77"
}
```

A repeat of the same loss within the 168-hour window returns the **same** `claimId` with
`"outcome": "MatchedExisting"`, `"isNewClaim": false` — **even across channels**.

> **Why both outcomes return `200 OK`, not `201`:** the resource the caller cares about is the
> *decided claim id*, and it is always in the body. The contract is the **decision**, not
> resource-creation semantics; `outcome`/`isNewClaim` carry the created-vs-matched distinction.
> This keeps the first-report and idempotent-repeat responses shape-identical for the caller,
> which is exactly what a retrying client needs.

### The closed outcome set

The `IntakeResult.outcome` enum is **closed** to two values: `Created` and `MatchedExisting`.
There is no third success outcome. A report the service refuses to accept **does not** produce
an `IntakeResult` at all — it returns a `400` problem-details response and creates no claim.

For the **audit trail**, the decision is recorded with a third value: `decisionOutcome ∈
{Created, MatchedExisting, Rejected}`. `Rejected` exists only in the audit record (a 400 still
writes an audit row — see the error catalog), never in a success body. Keeping the success
enum closed at two values is what lets a caller treat "did I get a claim id?" as a total
question.

### Error responses

| Condition | Status | `type` | Body |
| --- | --- | --- | --- |
| Missing/invalid field, future `lossDate`, unknown `channel`, no identity | `400` | `/problems/validation` | field-level `errors` array (see [Error catalog](#error-catalog)) |
| Missing/invalid credential | `401` | `/problems/unauthorized` | generic message, no detail |
| Audit record cannot be written | `503` | `/problems/audit-unavailable` | safe-to-retry message |
| Unexpected fault | `500` | `/problems/internal` | generic message, no stack trace |

On `400` and `503` **no claim is created.** On `400` a `Rejected` audit record is written; on
`503` the decision did **not** commit and the request may be safely retried.

---

## Idempotency — two levels, both first-class

Idempotency operates at **two independent levels**. Understanding the difference is the single
most important thing about this API.

### 1. Business idempotency — the signature rule (FR-04)

The **same loss** (same match key: policy present + loss date + normalized location + loss
type) reported again **within 168 hours** returns the **first** claim's id. This is decided by
*matching*, entirely independent of any client retry token. Two **distinct channels** reporting
the same loss collapse to one claim id. This is the product's core promise.

**Safety carve-out:** a request with **no `policyNumber`** is *never* idempotent against another
report — it always creates a new claim. Business matching does not apply to the no-policy path.

### 2. Transport idempotency — replay protection (FR-01)

If a client retries with the **same `reportId`**, the service returns the original
`IntakeResult` **byte-for-byte**, makes **no** second decision, and annotates the single audit
record as a replay. This protects against a network retry double-submitting.

### They compose predictably

| Scenario | `reportId` | Match key | Result |
| --- | --- | --- | --- |
| First report | new | new | `Created`, new claim |
| Network retry of that report | **same** | same | original result replayed byte-for-byte; **no** new decision |
| Same loss, different report, in window | new | **same** | `MatchedExisting`, **first** claim's id |
| Same loss, different channel, in window | new | same | `MatchedExisting`, first claim's id (channel-agnostic) |
| Same loss, out of window (>168 h) | new | expired | `Created`, a new claim |
| No-policy report, then another no-policy report | new | n/a | two separate `Created` claims — **never merged** |

Under **concurrent** identical submissions, exactly one claim is ever created for a match key
in window; all concurrent callers receive the same `claimId` (guaranteed by the store's atomic
compare-and-insert).

---

## `GET /v1/claims/{claimId}`

Returns the claim aggregate: its stable id, its anchor timestamp, and its ordered, immutable
reports.

- Unknown `claimId` → `404` `/problems/claim-not-found`.

```json
200 OK
{
  "claimId": "6f9c2b7a-1d34-4e2f-9a01-2b8e5c7d4f10",
  "anchorTimestamp": "2026-07-24T14:03:11.482Z",
  "reports": [
    { "reportId": "b21e...", "reportTimestamp": "2026-07-24T14:03:11.482Z", "channel": "Phone", "lossType": "Water", "lossDate": "2026-07-22" },
    { "reportId": "c73f...", "reportTimestamp": "2026-07-25T09:12:44.109Z", "channel": "Web",   "lossType": "Water", "lossDate": "2026-07-22" }
  ]
}
```

The `reports` array is append-only and ordered; the claim id is stable across appends.

---

## `GET /v1/claims/{claimId}/history`

Reconstructs the claim's decision history from **audit records**, ordered, each traceable to
its `reportId`. This is the endpoint a SOC 2 auditor's request is answered from.

- Unknown `claimId` → **empty list**, `200 OK` (this is **not** an error, by design — a history
  request for an id we never issued is a legitimate "nothing here" answer, not a 404).

```json
200 OK
{
  "claimId": "6f9c2b7a-1d34-4e2f-9a01-2b8e5c7d4f10",
  "records": [
    {
      "auditId": "a1...", "reportId": "b21e...", "decisionOutcome": "Created",
      "channel": "Phone", "policyNumberPresent": true,
      "matchKeyComponents": {
        "policyNumber": "HM-4471-88231", "lossDate": "2026-07-22",
        "normalizedLocation": "04101|88 commercial st", "lossType": "Water"
      },
      "windowAnchorTimestamp": "2026-07-24T14:03:11.482Z",
      "elapsedHoursFromAnchor": 0, "inWindow": true,
      "possibleDuplicateCandidates": [], "rejectionReasons": [],
      "ruleVersion": "1.0.0", "specId": "harbor-claims-v1",
      "timestamp": "2026-07-24T14:03:11.500Z"
    }
  ]
}
```

Identity (PII) fields are returned only to authorized callers; telemetry never carries raw PII.

### The audit record field set (fixed, SOC 2)

Every audit record carries **exactly** this field set. It is fixed by requirements (Q-07,
signed off by Priya Nadler as satisfying the SOC 2 auditor's claim-integrity decision trail)
and reproduced here verbatim — **do not add or remove fields without a requirements change**:

| Field | Meaning |
| --- | --- |
| `auditId` | Unique id of this audit record. |
| `reportId` | The report this decision was made for. |
| `claimId` | The claim the decision resolved to. |
| `channel` | `Phone` / `Web` / `Agent`. |
| `reporterIdentity` | Who reported (PII; authorized callers only). |
| `decisionOutcome` | `Created` \| `MatchedExisting` \| `Rejected`. |
| `policyNumberPresent` | Whether a policy number was supplied (drives the no-policy carve-out). |
| `matchKeyComponents` | `{ policyNumber, lossDate, normalizedLocation, lossType }` — the exact key matched on. |
| `windowAnchorTimestamp` | The anchor the 168-h window was measured from. |
| `elapsedHoursFromAnchor` | Hours between this report and the anchor. |
| `inWindow` | Whether this report fell inside the window. |
| `possibleDuplicateCandidates` | Audit-only advisories (never change the returned claim id). |
| `rejectionReasons` | Populated only when `decisionOutcome = Rejected`. |
| `ruleVersion` | Version of the matching rule set that made this decision. |
| `specId` | The spec identity the decision traces to. |
| `timestamp` | The record's own UTC timestamp. |

`ruleVersion` and `specId` let a decision be **replayed** against the exact rules that produced
it, even after the rules later change.

---

## Authentication

- **Every** endpoint requires a valid **bearer service credential.** Callers are authenticated
  channel front-ends (service clients), not end users. Anonymous requests receive `401` with
  **no decision and no audit side effect.**
- **Authorization is coarse in v1:** a valid intake-service credential authorizes all three
  endpoints. There is no per-policyholder authorization surface — callers are trusted front-ends.
- **CORS:** explicit allowlist of the channel front-end origins only; never a wildcard.
- **Rate limiting** is applied at the edge on `POST /v1/intake` as defense in depth.

The credential is never stored in source; see [`RUNBOOK.md`](./RUNBOOK.md) for how it is
supplied.

---

## Error catalog

All errors are RFC 9457 problem-details with `Content-Type: application/problem+json`. Expected
failures are surfaced from the Application layer as `Result<T>` and mapped by the API — they are
**not** exceptions. Bodies are field-level only: **never** a stack trace, an internal path, or
another policyholder's data.

```json
400 Bad Request
Content-Type: application/problem+json
{
  "type": "https://harbor-claims/problems/validation",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "detail": "The request was rejected. No claim was created.",
  "errors": [
    { "field": "lossType", "message": "lossType is required." },
    { "field": "lossDate", "message": "lossDate must not be in the future." }
  ]
}
```

| `type` slug | Status | Meaning | Caller resolution |
| --- | --- | --- | --- |
| `/problems/validation` | `400` | Field-level validation failure; `errors[]` lists each offending field. No claim created; a `Rejected` audit record is written. | Fix the listed fields and resubmit. |
| `/problems/unauthorized` | `401` | Missing/invalid credential. No decision, no audit. | Present a valid bearer service credential. |
| `/problems/claim-not-found` | `404` | `GET /v1/claims/{id}` for an unknown id. (History returns an empty list instead — it does not 404.) | Verify the claim id. |
| `/problems/audit-unavailable` | `503` | Audit write failed; the decision did **not** commit. | **Safe to retry** — no decision was made. |
| `/problems/internal` | `500` | Unexpected fault; no stack trace or internal path leaked. | Retry; if persistent, escalate (see `RUNBOOK.md`). |

---

## Versioning

- **URI versioning** (`/v1/...`). The major version increments **only** on a breaking change to
  a request/response shape or to matching semantics.
- **Additive, non-breaking changes** (a new optional response field, a new `lossType` enum
  value) ship **within `v1`** with no version bump. **Clients must ignore unknown response
  fields.**
- **Breaking changes** (removing/renaming a field; changing idempotency or window semantics)
  require `/v2` and a documented migration; `/v1` runs in parallel through a deprecation window.
- `ruleVersion` and `specId` track the **matching-rule** version *independently* of the API
  version, so a rule change is auditable and replayable even when the HTTP contract is unchanged.

---

## Changelog — drift from the Phase 2 API contract

The shipped v1 surface matches `api-contracts.md` §3–7 exactly. Every endpoint was diffed
against the Phase 2 contract on URL, method, request schema, response schema, and auth model:

| Endpoint | Method | Request | Response | Auth | Drift |
| --- | --- | --- | --- | --- | --- |
| `/v1/intake` | POST | as contract | `IntakeResult`, `200` for both outcomes | bearer | **none** |
| `/v1/claims/{claimId}` | GET | path id | claim aggregate + ordered reports | bearer | **none** |
| `/v1/claims/{claimId}/history` | GET | path id | audit-record list; empty list for unknown id | bearer | **none** |

No intentional or unintentional drift from the design contract was found at documentation time.
The audit-record field set, the closed outcome set, the two-level idempotency semantics, and the
error catalog are all as designed. Any future change must update both this document and
`api-contracts.md` in the same PR, and — for a breaking change — bump the URI version.
