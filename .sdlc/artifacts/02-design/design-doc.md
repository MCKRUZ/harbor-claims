# Design Document — Harbor Claims (FNOL Intake Service)

**Phase:** Design (Phase 2) · **Date:** 2026-07-24 · **Sponsor:** Priya Nadler · **Owner / sign-off:** Maya Chen
**Traces to:** `01-requirements/requirements.md` (FR-01…FR-16), `non-functional-requirements.md` (NFR-01…NFR-15), `epics.md` (EP-01…EP-14), `phase2-handoff.md` (AQ-01…AQ-08), `constitution.md`
**Decisions of record:** ADR-001…ADR-008 (see `adr-registry.md`)

This document describes the architecture of the Harbor Claims First-Notice-of-Loss (FNOL) intake service: its components and what each owns, how a report flows through the system for every primary use case, the cross-cutting concerns, and the technology choices. Every significant decision is captured as an ADR and referenced inline. The architectural questions raised in the Phase 2 handoff (AQ-01…AQ-08) are each resolved here and mapped to a decision.

---

## 1. Architecture Overview

Harbor Claims is a single, in-process C#/.NET 10 backend service. It exposes an authenticated HTTP contract to Harbor Mutual's existing channel front-ends (call-center desktop, policyholder web portal, agent portal), decides whether an incoming loss report is a new claim or a repeat of one already on file, and returns a single trustworthy claim id. It writes an immutable audit record for every decision in the same unit of work as the decision itself.

The design follows **Clean Architecture** with type-organized layers. Dependencies point inward: API → Application → Domain; Infrastructure implements Domain-owned interfaces and is wired at the composition root. The safety-critical matching logic lives in the Domain as a **pure decision function** so every branch is testable in isolation at 100% coverage (NFR-12, Constitution Principle 3).

```
┌──────────────────────────────────────────────────────────────────┐
│  Channel front-ends (Phone desktop · Web portal · Agent portal)   │  external, authenticated clients
└───────────────────────────────┬──────────────────────────────────┘
                                 │  HTTPS (TLS 1.2+), bearer credential
                    ─────────────┼───────────── trust boundary ──────
                                 ▼
┌──────────────────────────────────────────────────────────────────┐
│  API layer            IntakeEndpoint · ClaimEndpoint               │
│                       AuthN/AuthZ · ProblemDetails mapper · CORS   │
├──────────────────────────────────────────────────────────────────┤
│  Application layer    IntakeService (orchestration)                │
│                       IntakeRequestValidator (FluentValidation)    │
│                       Result<T> · unit-of-work coordination        │
├──────────────────────────────────────────────────────────────────┤
│  Domain layer         MatchDecision (pure fn) · MatchKey · Claim   │
│                       Report · LossLocation · AuditRecord · enums  │
│                       IClaimStore · IAuditStore · IClock (ports)   │
├──────────────────────────────────────────────────────────────────┤
│  Infrastructure       InMemoryClaimStore (+ match index)           │
│                       InMemoryAuditStore · SystemClock             │
│                       AppInsights telemetry sink                   │
└──────────────────────────────────────────────────────────────────┘
```

A rendered version of this diagram, plus the request-flow, data-flow, section-dependency, and trust-boundary diagrams, is generated at `.sdlc/reports/architecture-diagrams.html` (Phase 2, Step 7).

### Architectural drivers (what the design optimizes for)

1. **Correctness over scale.** Real load is ~0.2 req/s peak (NFR-01/02 basis). The performance budget is spent almost entirely on the matching invariants, not throughput. No queue, cache tier, or async pipeline is warranted (YAGNI).
2. **Safety outranks completeness (BR-01).** Over-merging two distinct losses is the highest-severity defect. Every ambiguous case defaults to *create a new claim*.
3. **Structural impossibility of the worst case (BR-02).** Two reports with no policy number can never return the same claim id — enforced by control flow, not by a check that could be edited away.
4. **Auditability is a first-class output (BR-06).** No decision commits without its audit record in the same unit of work.
5. **Immutability (BR-05).** Claims and reports are append-only; corrections are new records.

---

## 2. Component Descriptions

### 2.1 API layer (`Harbor.Claims.Api`)

Owns the HTTP surface and the trust boundary. Thin by design — it authenticates, deserializes, delegates to the Application layer, and maps the returned `Result<T>` to either a success body or an RFC 9457 problem-details response. It owns no business logic.

| Component | Responsibility |
| --- | --- |
| `IntakeEndpoint` | `POST /v1/intake` — accepts an FNOL request, returns `IntakeResult` or problem-details. |
| `ClaimEndpoint` | `GET /v1/claims/{claimId}` and `GET /v1/claims/{claimId}/history` — read claim and reconstruct audit history (FR-13). |
| `ProblemDetailsMapper` | Translates `Result<T>` failure categories to HTTP status + problem-details body (§5.1). |
| `AuthenticationMiddleware` | Enforces a valid service credential on every route (NFR-03); rejects anonymous with 401 before any decision. |
| `SecurityHeadersMiddleware` | HSTS, `X-Content-Type-Options`, `X-Frame-Options: DENY`, restrictive CSP (NFR-04, global security rules). |

### 2.2 Application layer (`Harbor.Claims.Application`)

Owns orchestration and boundary validation. It coordinates the unit of work but delegates the *decision* to the Domain's pure function so the decision stays independently testable.

| Component | Responsibility |
| --- | --- |
| `IntakeService` | The orchestrator (§4). Assigns `reportId`/`reportTimestamp` via `IClock`, runs validation, invokes the store's atomic compare-and-insert wrapping `MatchDecision`, ensures the audit record is written in the same unit of work, returns `Result<IntakeResult>`. |
| `IntakeRequestValidator` | FluentValidation rules for FR-02: required fields, `channel` ∈ {Phone, Web, Agent}, `lossDate` not in the future, at least one identity. Produces field-level messages. |
| `ReplayGuard` | Detects a duplicate client `reportId` and returns the original `IntakeResult` idempotently (FR-01 replay, EP-01 AC-2). |

The `IntakeService` is deliberately small (target ≤ 50 lines of orchestration); the branching complexity lives in the pure `MatchDecision`.

### 2.3 Domain layer (`Harbor.Claims.Domain`)

The heart of the system. It owns the matching rule, the immutable aggregate, the value objects, and the *ports* (interfaces) that Infrastructure implements. It has no dependency on any other layer.

| Component | Responsibility | ADR / AQ |
| --- | --- | --- |
| `MatchDecision` | **Pure function** `(incoming, candidate?, anchor) → Decision ∈ {Created, MatchedExisting, Rejected}`. No I/O, no clock, no state. Encodes BR-01…BR-04. | ADR-001, ADR-003 |
| `MatchKey` | Immutable value object: policy number + loss calendar date + normalized location + loss type. Provides a stable structural equality + hash for O(1) indexing. | ADR-001 / AQ-01 |
| `LossLocation` | Normalization to canonical form (trim, case-fold, whitespace-collapse; postal+street when structured). Deterministic; the normalized form is recorded for replay. | ADR-001 / AQ-01 |
| `Claim` | Append-only aggregate: stable `ClaimId` + ordered, immutable `IReadOnlyList<Report>`. Appends never mutate prior reports. | ADR-004 / AQ-06 |
| `Report` | Immutable record of one submission (`reportId`, server timestamp, channel, submitted fields, normalized location). | ADR-004 / AQ-06 |
| `AuditRecord` | Immutable record of one decision with the fixed field set (§5.2, requirements Q-07). | ADR-005 / AQ-04 |
| `PossibleDuplicateAdvisory` | Computes candidate claim ids on the no-policy path from soft signals; audit-only, never enters the match path. | ADR-006 / AQ-05 |
| `IClaimStore` | Port: atomic `FindOrCreate(matchKey, window, factory)` + append + read by id. | ADR-002, ADR-007 |
| `IAuditStore` | Port: append audit record; query by claim id and report id. | ADR-005 |
| `IClock` | Port over `TimeProvider` for server UTC now; the single time source (AQ-03). | ADR-003 |

### 2.4 Infrastructure layer (`Harbor.Claims.Infrastructure`)

Implements the Domain ports. In v1 the stores are in-memory; the interface isolation (ADR-007) lets a durable store replace them later without touching matching logic (NFR-10).

| Component | Responsibility | ADR / AQ |
| --- | --- | --- |
| `InMemoryClaimStore` | `ConcurrentDictionary<MatchKey, Claim>` as the match index + `ConcurrentDictionary<ClaimId, Claim>`. Implements atomic compare-and-insert via `GetOrAdd` so exactly one claim is created per key in window. Evicts closed-window entries from the match index (NFR-08). | ADR-002, ADR-007 / AQ-02, AQ-08 |
| `InMemoryAuditStore` | Append-only list + indexes by claim id and report id. Participates in the decision's unit of work. | ADR-005 / AQ-04 |
| `SystemClock` | `IClock` over `TimeProvider.System`; the only source of server UTC. | ADR-003 |
| `TelemetrySink` | Emits one structured App Insights event per decision (NFR-14). No console logging (NFR-13). |

---

## 3. Data Model

All Domain types are immutable (C# `record` / `init`-only). Public collection surfaces are `IReadOnlyList<T>` / `IReadOnlyDictionary<K,V>` (coding-style rules).

### 3.1 Entities and relationships

- A **Claim** is the aggregate root. It has a stable `ClaimId` and owns an ordered list of one or more **Reports**. A claim's identity never changes across appends (BR-05, ADR-004).
- A **Report** is a single submission. It belongs to exactly one claim. It is immutable once written.
- A **MatchKey** is derived from a policy-present report; it is the index key for the claim it first created. No-policy reports have **no** match key and never enter the index (ADR-006, structural enforcement of BR-02).
- An **AuditRecord** is written for every decision (Created / MatchedExisting / Rejected). It references a `reportId` and (when a claim resulted) a `claimId`. It is the replayable evidence (NFR-15).

```
MatchKey ──(1:1 index entry, policy-present only)──▶ Claim ──(1:N, ordered, immutable)──▶ Report
                                                       ▲                                      │
AuditRecord ──(N:1 by claimId)─────────────────────────┘                                      │
AuditRecord ──(1:1 by reportId)───────────────────────────────────────────────────────────────┘
```

### 3.2 Key fields and types

| Type | Key fields |
| --- | --- |
| `ClaimId` | `Guid` (opaque, server-assigned, stable). |
| `ReportId` | `Guid` (server-assigned; client may echo it on retry for replay detection). |
| `MatchKey` | `PolicyNumber` (string), `LossDate` (`DateOnly`, calendar date), `NormalizedLocation` (string), `LossType` (enum). |
| `Report` | `ReportId`, `ClaimId`, `ReportTimestamp` (`DateTimeOffset` UTC), `Channel`, `PolicyNumber?`, `LossDate`, `RawLocation`, `NormalizedLocation`, `LossType`, identities, `Description?`. |
| `Claim` | `ClaimId`, `AnchorTimestamp` (`DateTimeOffset` UTC = first report's server time), `MatchKey?`, `IReadOnlyList<Report> Reports`. |
| `AuditRecord` | Fixed field set — see §5.2. |

### 3.3 Persistence strategy

v1 is **in-memory, non-durable** (NFR-10, ADR-007). State lives in process memory behind `IClaimStore`/`IAuditStore`. On restart, state is lost (RPO = since last start; RTO ≤ 60 s to healthy); the documented channel fallback (NFR-11) covers correctness during an outage. The store interfaces are shaped so a durable implementation (e.g. Azure SQL / Cosmos) drops in behind the same ports with no change to matching logic. The match index is **bounded to the open-window working set** (~750 claims/week, NFR-08): entries whose anchor is older than 168 h are evicted from the *match index* (they can no longer match), while the claim-by-id map retains the v1 retention set for history reads.

---

## 4. Key Data Flows

The primary use case is a single intake decision. `IntakeService.Handle` is the one orchestration path; the four outcomes below differ only in which branch of the pure `MatchDecision` fires and whether the store creates or appends.

### 4.1 Happy path — new policy-present loss (EP-01, FR-01)

1. API authenticates the caller, deserializes the request, delegates to `IntakeService`.
2. Service stamps `reportId` + `reportTimestamp` from `IClock` (server UTC — client timestamps ignored, ADR-003).
3. `ReplayGuard` checks the client-supplied `reportId`; no prior → continue.
4. `IntakeRequestValidator` runs (FR-02). Valid → continue.
5. Service computes the `MatchKey` (policy present) via `LossLocation` normalization (ADR-001).
6. Store performs **atomic compare-and-insert** on the match key (ADR-002): no existing in-window claim → creates a new `Claim` (anchor = this report's timestamp), returns `Created`.
7. In the **same unit of work**, the `AuditRecord` is written (ADR-005). If the audit write fails, the decision does not commit (BR-06) and a `Result` failure is returned.
8. Service returns `Result.Success(IntakeResult{ claimId, outcome: Created, isNewClaim: true, reportId })`.

### 4.2 Idempotent in-window repeat (EP-04, FR-04) — the signature behavior

Same as §4.1 through step 5. At step 6 the store finds an existing claim for the match key whose elapsed time from anchor ≤ 168 h (inclusive, ADR-003). `MatchDecision` returns `MatchedExisting`. The incoming report is **appended** to the existing claim (immutably, ADR-004) so any new detail is preserved (FR-11). The **first** claim's id is returned; no new claim is created. Under two simultaneous identical reports, the atomic compare-and-insert guarantees exactly one claim exists and both callers receive its id (NFR-09, ADR-002).

### 4.3 No-policy path (EP-09/EP-10, FR-09/FR-10)

At step 5, `policyNumber` is absent → **no match key is computed and the match index is never consulted** (ADR-006). The store always creates a new claim (`Created`, `isNewClaim: true`). Separately and *after* the claim id is fixed, `PossibleDuplicateAdvisory` computes candidate claim ids sharing loss date + normalized location and records them on the audit record only. Two policy-less reports can never return the same claim id (BR-02), enforced by the absence of an index lookup, not by a comparison.

### 4.4 Rejection (EP-02, FR-02)

At step 4, validation fails → the service returns `Result.ValidationFailure` with one field-level message per offending field, **creates no claim**, and writes a `Rejected` audit record in the same unit of work (BR-06). The API maps this to `400` problem-details (§5.1).

### 4.5 Out-of-window repeat (EP-05, FR-05)

Same match key but elapsed > 168 h → `MatchDecision` returns `Created`; a new claim is created with its own anchor. Boundary is inclusive at exactly 168 h (ADR-003).

---

## 5. Cross-Cutting Concerns

### 5.1 Error handling — `Result<T>` surfaced as problem-details

Expected failures (validation, business-rule rejections, audit-write failure) are **values**, not exceptions (Constitution Principle 2). `IntakeService` returns `Result<IntakeResult>`; the API maps failure categories to RFC 9457 problem-details:

| Failure category | HTTP status | `type` (problem-details) |
| --- | --- | --- |
| Validation failure (FR-02) | 400 | `/problems/validation` |
| Unauthenticated (NFR-03) | 401 | `/problems/unauthorized` |
| Audit-write failure (BR-06) | 503 | `/problems/audit-unavailable` (safe to retry) |
| Unexpected fault | 500 | `/problems/internal` (no detail leaked) |

Exceptions are reserved for genuinely unexpected faults and for programming errors (e.g. an attempt to mutate an existing report — BR-05, FR-11 AC-2, which *throws*). Error bodies are field-level only; no stack traces, internal paths, or other policyholders' data (NFR-06).

### 5.2 Audit & logging

Every decision emits (a) an immutable `AuditRecord` written in the decision's unit of work and (b) one structured App Insights telemetry event (NFR-14). No `console` logging (NFR-13). The audit record's fixed field set (requirements Q-07, signed off by Priya Nadler): `auditId`, `reportId`, `claimId`, `channel`, `reporterIdentity`, `decisionOutcome`, `policyNumberPresent`, `matchKeyComponents` (policy, loss date, normalized location, loss type), `windowAnchorTimestamp`, `elapsedHoursFromAnchor`, `inWindow`, `possibleDuplicateCandidates`, `rejectionReasons`, `ruleVersion`, `specId`, `timestamp`. `ruleVersion` + `specId` + recorded match-key components make every decision replayable (NFR-15).

### 5.3 Security

- **AuthN/AuthZ (NFR-03):** every route requires a valid service credential; anonymous → 401 with no decision and no audit side effect.
- **Confidentiality (NFR-04):** TLS 1.2+ floor, HSTS; PII (identity, loss location) classified Confidential and never emitted to logs in plaintext — telemetry carries `policyNumberPresent` and normalized-location *hashes/derived* signals, not raw PII.
- **Safe errors (NFR-06):** §5.1.
- **Change control (NFR-05):** PRs touching matching, identity, or audit code carry a recorded security review (CI gate).

### 5.4 Configuration

Strongly-typed options via `IOptionsMonitor<T>` (coding-style rules): window length (default 168 h, fixed by BR-03 but externalized for test seams), `ruleVersion`, `specId`, retention bounds for the match index (NFR-08), auth settings. No secrets in config files — fetched at runtime (global security rules).

### 5.5 Concurrency

The single hardest constraint (NFR-09). Idempotency under simultaneous identical reports is guaranteed by a **per-match-key atomic compare-and-insert** in the store (ADR-002), not a read-then-write check. The matching *decision* is a pure function with no shared state; all shared-state mutation is confined to the store's atomic operations. A concurrency test firing N simultaneous identical requests and asserting exactly one claim id is part of the critical-path corpus (R-08).

---

## 6. Technology Choices (with rationale)

| Choice | Rationale | Reference |
| --- | --- | --- |
| C# / .NET 10, xUnit | Profile-mandated stack; mature immutability (`record`, `init`), `TimeProvider` for testable time, first-class async and analyzers. | `profile.yaml`; ADR-003 |
| In-memory store behind `IClaimStore`/`IAuditStore` | v1 has no durability requirement (NFR-10); interface isolation lets a durable store replace it with no matching change. | ADR-007 / AQ-08 |
| Pure `MatchDecision` function | Enables 100% branch coverage on the safety-critical path (NFR-12) and deterministic replay (NFR-15). | ADR-001 / AQ-01 |
| Atomic compare-and-insert (`ConcurrentDictionary.GetOrAdd`) | Closes the check-then-create race; exactly one claim per key in window (NFR-09). | ADR-002 / AQ-02 |
| Append-only Claim aggregate | Immutability (BR-05) with stable claim id across appends (FR-11). | ADR-004 / AQ-06 |
| Audit in the decision's unit of work | No decision commits without its record (BR-06, NFR-14). | ADR-005 / AQ-04 |
| Azure App Service + App Insights | Profile-mandated cloud; App Insights is the sanctioned telemetry sink (NFR-14). | `profile.yaml` |
| GitHub Actions | Profile-mandated CI/CD; hosts the coverage, load, security-review, and analyzer gates. | `profile.yaml`; NFR-05/12/13 |

---

## 7. AQ Resolution Map

Every architectural question from the Phase 2 handoff is resolved by a decision recorded here and in an ADR.

| AQ | Resolved by | One-line resolution |
| --- | --- | --- |
| AQ-01 match-key representation/indexing | ADR-001 | Immutable `MatchKey` value object with structural equality/hash keys a dictionary index; `LossLocation` normalization applied identically on write and lookup. |
| AQ-02 concurrency / idempotency | ADR-002 | Per-match-key atomic compare-and-insert (`GetOrAdd`) wrapping the pure decision; exactly one claim per key in window. |
| AQ-03 168 h inclusive window | ADR-003 | Single server-UTC `IClock`; elapsed = incoming − anchor; inclusive at 168 h; client timestamps rejected; loss date is calendar `DateOnly`. |
| AQ-04 audit store shape / atomicity | ADR-005 | Fixed-field immutable `AuditRecord` written in the decision's unit of work; queryable by claim id and report id; no commit without it. |
| AQ-05 no-policy advisory | ADR-006 | Audit-only `PossibleDuplicateCandidates`; computed after the claim id is fixed; structurally cannot enter the match path or change the id. |
| AQ-06 append-only aggregate | ADR-004 | `Claim` = stable id + ordered immutable `Report` list; new detail appends; prior records never edited. |
| AQ-07 late-reconciliation seam | ADR-008 | Deferred (FR-15); a `IReconciliationHook` seam + advisory candidates leave a v2 path without reworking v1 matching. |
| AQ-08 in-memory store isolation | ADR-007 | `IClaimStore`/`IAuditStore` ports; in-memory impl swappable for durable; match index bounded to the open window (NFR-08). |

---

## 8. Open Design Questions (for later phases)

- **R-07 (carry-forward):** the deferral of late-policy reconciliation (FR-15) must be confirmed on record with Priya Nadler **before Design closes** — tracked in `phase3-handoff.md` as an accepted deferral pending her sign-off.
- Durable-store selection (Azure SQL vs Cosmos) is out of v1 scope; ADR-007 leaves the seam. Revisit when durability is prioritized.
- Aspirational NFR-01/02/11 thresholds are validated in Phase 6 with the methods already agreed in `non-functional-requirements.md`.
