# API Contracts — Harbor Claims (FNOL Intake Service)

**Phase:** Design (Phase 2) · **Date:** 2026-07-24 · **Owner:** Maya Chen
**Traces to:** `requirements.md` (FR-01…FR-14), `non-functional-requirements.md` (NFR-03/04/06), `design-doc.md`, ADR-001…ADR-008

This document defines the HTTP contract Harbor Mutual's channel front-ends consume: the intake endpoint, the claim-read endpoints, request/response shapes, authentication, the error model, idempotency semantics, and versioning. It is the source of truth for the request/response shapes before implementation begins (profile eval: *API contract documented*).

The service is channel-agnostic (FR-14): every endpoint behaves identically regardless of `channel`; `channel` is a required, audited field, not a route selector.

---

## 1. Conventions

- **Base path:** `/v1` (version in the path — §7).
- **Media type:** `application/json; charset=utf-8` on requests and success responses.
- **Errors:** RFC 9457 `application/problem+json` (§5).
- **Timestamps:** server-assigned, UTC, ISO-8601 (`2026-07-24T14:03:11.482Z`). **Client-supplied timestamps are never used** for the window (ADR-003); a client `lossDate` is a calendar date (`YYYY-MM-DD`), not an instant.
- **Ids:** `claimId` and `reportId` are opaque UUIDs. Callers must treat them as opaque.
- **Transport:** HTTPS only, TLS 1.2+ floor, HSTS (NFR-04).

---

## 2. Endpoints

| Method | Path | Purpose | Auth | Requirement |
| --- | --- | --- | --- | --- |
| `POST` | `/v1/intake` | Submit an FNOL report; returns the decided claim id + outcome. | Required | FR-01…FR-11, FR-14 |
| `GET` | `/v1/claims/{claimId}` | Read a claim: its id, anchor, and its ordered reports. | Required | FR-11 |
| `GET` | `/v1/claims/{claimId}/history` | Reconstruct the claim's audit/intake history (FR-13). | Required | FR-12, FR-13 |

No other endpoints ship in v1. There is no update or delete endpoint — claims and reports are immutable (BR-05); corrections arrive as new intake requests that append (FR-11).

---

## 3. `POST /v1/intake`

Submit one FNOL report. The service validates it, decides `Created` vs `MatchedExisting` (or rejects), writes the audit record in the same unit of work, and returns a single claim id.

### 3.1 Request body

| Field | Type | Required | Notes |
| --- | --- | --- | --- |
| `channel` | enum `{Phone, Web, Agent}` | Yes | Recorded on the report and audit record (FR-14). Unrecognized value → validation failure. |
| `policyNumber` | string | No | Absent → the no-policy path (FR-09): always a new claim, never merged (BR-02). |
| `lossDate` | date `YYYY-MM-DD` | Yes | Calendar date. Must not be in the future (server UTC). Part of the match key (BR-04). |
| `lossLocation` | object or string | Yes | Structured `{ postalCode, streetLine, ... }` or free text. Normalized before matching (ADR-001). |
| `lossType` | enum | Yes | e.g. `Collision`, `Hail`, `Theft`, `Water`, `Fire`, `Other`. Part of the match key. |
| `reporterIdentity` | object | Conditional | At least one of `reporterIdentity` / `insuredIdentity` required. **Not** part of the match key (BR-04). |
| `insuredIdentity` | object | Conditional | See above. |
| `description` | string | No | Free text; carried on the report, not matched. |
| `reportId` | UUID | No | Client may supply to make a retry idempotent (§3.4 replay). If absent, the server assigns one. |

The server assigns `reportId` (if not supplied) and `reportTimestamp` (always). `reportTimestamp` is the sole time source for the window (ADR-003).

### 3.2 Request example

```json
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

### 3.3 Success response — `200 OK`

`IntakeResult`:

| Field | Type | Notes |
| --- | --- | --- |
| `claimId` | UUID | The single claim id the caller should trust. For a repeat, this is the **first** claim's id (FR-04). |
| `outcome` | enum `{Created, MatchedExisting}` | The decision (FR-03). |
| `isNewClaim` | bool | `true` iff a new claim was created this request. |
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

A repeat of the same loss within the 168 h window returns the **same** `claimId` with `outcome: MatchedExisting`, `isNewClaim: false` — even across channels (FR-14, EP-04 AC-2).

> **Status-code note:** both `Created` and `MatchedExisting` return `200 OK`, because the resource the caller cares about (the decided claim id) is always returned in the body and the *decision* — not resource creation semantics — is the contract. `outcome`/`isNewClaim` carry the created-vs-matched distinction. This keeps the idempotent-repeat and first-report responses shape-identical for the caller.

### 3.4 Idempotency semantics (in the contract)

Idempotency operates at **two** levels, both first-class in this contract:

1. **Business idempotency (FR-04, the signature rule):** the same loss (same match key, policy present) reported again within 168 h returns the first claim's id. This is decided by matching, independent of any client retry token. Two *distinct* channels reporting the same loss collapse to one claim id (FR-14).
2. **Transport idempotency (FR-01 replay):** if a client retries with the **same `reportId`**, the service returns the original `IntakeResult` byte-for-byte, makes **no** second decision, and annotates the single audit record as a replay (EP-01 AC-2). This protects against network retries double-submitting.

Under **concurrent** identical submissions (NFR-09), exactly one claim is ever created for a match key in window; all concurrent callers receive the same `claimId` (guaranteed by the store's atomic compare-and-insert, ADR-002).

**Safety carve-out (BR-02):** a request with **no** `policyNumber` is never idempotent against another report — it always creates a new claim. Transport replay (same `reportId`) still applies; business matching does not.

### 3.5 Error responses

| Condition | Status | `type` | Body |
| --- | --- | --- | --- |
| Missing/invalid field, future `lossDate`, unknown `channel`, no identity (FR-02) | `400` | `/problems/validation` | field-level `errors` array (§5) |
| Missing/invalid credential (NFR-03) | `401` | `/problems/unauthorized` | generic message, no detail |
| Audit record cannot be written (BR-06) | `503` | `/problems/audit-unavailable` | safe-to-retry message |
| Unexpected fault | `500` | `/problems/internal` | generic message, no stack trace (NFR-06) |

On `400` and `503` **no claim is created**. On `400` a `Rejected` audit record is written (BR-06); on `503` the decision did not commit and the request may be safely retried.

---

## 4. Claim read endpoints

### 4.1 `GET /v1/claims/{claimId}` — `200 OK`

Returns the claim aggregate: its stable id, its anchor timestamp, and its ordered, immutable reports (FR-11). Unknown `claimId` → `404` `/problems/claim-not-found`.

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

### 4.2 `GET /v1/claims/{claimId}/history` — `200 OK`

Reconstructs the claim's intake history from audit records (FR-13), ordered, each traceable to its `reportId`. Unknown `claimId` → **empty list**, `200 OK` (not an error — FR-13 error spec).

```json
200 OK
{
  "claimId": "6f9c2b7a-1d34-4e2f-9a01-2b8e5c7d4f10",
  "records": [
    {
      "auditId": "a1...", "reportId": "b21e...", "decisionOutcome": "Created",
      "channel": "Phone", "policyNumberPresent": true,
      "matchKeyComponents": { "policyNumber": "HM-4471-88231", "lossDate": "2026-07-22", "normalizedLocation": "04101|88 commercial st", "lossType": "Water" },
      "windowAnchorTimestamp": "2026-07-24T14:03:11.482Z", "elapsedHoursFromAnchor": 0, "inWindow": true,
      "possibleDuplicateCandidates": [], "rejectionReasons": [],
      "ruleVersion": "1.0.0", "specId": "harbor-claims-v1", "timestamp": "2026-07-24T14:03:11.500Z"
    }
  ]
}
```

The full audit-record field set is fixed in `requirements.md` (Q-07) and reproduced in `design-doc.md` §5.2. PII fields (identity) are returned only to authorized callers; telemetry never carries raw PII (NFR-04).

---

## 5. Error model

All errors are RFC 9457 problem-details (`application/problem+json`). Expected failures are surfaced from the Application layer as `Result<T>` and mapped by the API (design-doc §5.1) — they are **not** exceptions (Constitution Principle 2).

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

| `type` slug | Status | Meaning |
| --- | --- | --- |
| `/problems/validation` | 400 | Field-level validation failure; `errors[]` lists each offending field (FR-02). No claim created; `Rejected` audit written. |
| `/problems/unauthorized` | 401 | Missing/invalid credential (NFR-03). No decision, no audit. |
| `/problems/claim-not-found` | 404 | `GET /v1/claims/{id}` for an unknown id. |
| `/problems/audit-unavailable` | 503 | Audit write failed; decision not committed; safe to retry (BR-06). |
| `/problems/internal` | 500 | Unexpected fault; no stack trace or internal path leaked (NFR-06). |

Error bodies are field-level only — never a stack trace, internal path, or another policyholder's data (NFR-06). The `errors` array carries one entry per offending field with a human-readable, non-leaky message.

---

## 6. Authentication & authorization

- **Every** endpoint requires a valid service credential (bearer token) — channel front-ends are authenticated service clients (NFR-03). Anonymous requests receive `401` with no decision and no audit side effect.
- Authorization is coarse in v1: a valid intake-service credential authorizes all three endpoints. There is no per-policyholder authorization surface because callers are trusted channel front-ends, not end users.
- CORS: explicit allowlist of the channel front-end origins only; never wildcard (global security rules).
- Rate limiting is applied at the edge on `POST /v1/intake` (defense in depth; real load is far below any threshold).

---

## 7. Versioning strategy

- **URI versioning** (`/v1/...`). The major version increments only on a breaking change to a request/response shape or to matching semantics.
- **Additive, non-breaking changes** (new optional response field, new `lossType` enum value) ship within `v1` without a version bump; clients must ignore unknown response fields.
- **Breaking changes** (removing/renaming a field, changing idempotency or window semantics) require `/v2` and a documented migration; `/v1` runs in parallel through a deprecation window.
- `ruleVersion` and `specId` on every audit record (§4.2) track the *matching-rule* version independently of the API version, so a rule change is auditable and replayable (NFR-15) even when the API contract is unchanged.
- Any contract change is reflected in the `.http` request file and this document (profile eval: *API contract documented*).
