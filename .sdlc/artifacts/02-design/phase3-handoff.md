# Phase 3 Handoff — Harbor Claims (FNOL Intake)

**From:** Design (Phase 2) · **To:** Foundation / Implementation (Phase 3)
**Date:** 2026-07-24 · **Sponsor:** Priya Nadler · **Owner / sign-off:** Maya Chen
**Reads with:** `design-doc.md`, `api-contracts.md`, `adr-registry.md` (ADR-001…ADR-008)

A Phase 3 implementer should be able to stand up the solution and split it into sections from this file plus the design doc, contracts, and ADRs — with no architectural ambiguity. This handoff gives the design summary and key decisions, the implementation section breakdown with order and rationale, the interface contracts between sections, open technical questions for implementation, and the risks carried into build.

## 1. Design Summary & Key Decisions

Harbor Claims is a single in-process C#/.NET 10 service exposing an authenticated HTTP contract (`POST /v1/intake`, `GET /v1/claims/{id}`, `GET /v1/claims/{id}/history`). It decides `Created` vs `MatchedExisting` for each FNOL report and writes an immutable audit record in the same unit of work. Clean Architecture; the matching rule is a **pure decision function** for 100% branch coverage on the safety-critical path.

| # | Decision | ADR | Why it matters to build |
| --- | --- | --- | --- |
| 1 | Match key = immutable value object (policy + loss date + normalized location + loss type); single normalizer used on write and lookup. | ADR-001 | The dedup key. Build the value object + normalizer first; everything matches through it. |
| 2 | Idempotency under concurrency via per-match-key atomic compare-and-insert (`ConcurrentDictionary.GetOrAdd`). | ADR-002 | Highest-risk seam. One claim per key in window, even under simultaneous reports. |
| 3 | 168 h inclusive window on a single server-UTC `IClock`; client timestamps rejected; loss date is calendar `DateOnly`. | ADR-003 | Boundary correctness (day 6/7/8). Route all time through `IClock`/`TimeProvider`. |
| 4 | Claim = append-only aggregate of immutable reports; stable id across appends; in-place edit throws. | ADR-004 | Immutability (BR-05). New detail appends; id never changes. |
| 5 | Audit record written in the decision's unit of work; no commit without it; queryable by claim/report id. | ADR-005 | BR-06. Audit store is transactional with the decision, not a side channel. |
| 6 | No-policy advisory is audit-only, computed after the claim id is fixed; no match-index lookup on the no-policy path. | ADR-006 | BR-02 enforced by absence of a merge path. Advisory can never change the id. |
| 7 | Stores behind `IClaimStore`/`IAuditStore`; in-memory v1; match index bounded to the open 168 h window. | ADR-007 | Durability deferred (NFR-10) without a future match-path rewrite; index stays small (NFR-08). |
| 8 | Late-policy reconciliation deferred; inert seam (no-op `IReconciliationHook` + already-emitted audit data). | ADR-008 | FR-15 out of v1; do **not** build reconciliation. Leave the seam only. |

## 2. What Foundation Must Stand Up

The Phase 3 skeleton (Rob Feld, Setup Owner, signs the Foundation gate):

- **Solution layout (Clean Architecture, one class per file, ≤400 lines/file):**
  - `Harbor.Claims.Domain` — `MatchKey`, `LossLocation`, `Claim`, `Report`, `AuditRecord`, enums (`Channel`, `LossType`, `DecisionOutcome`), `MatchDecision` (pure), ports `IClaimStore`/`IAuditStore`/`IClock`/`IReconciliationHook`.
  - `Harbor.Claims.Application` — `IntakeService`, `IntakeRequestValidator` (FluentValidation), `ReplayGuard`, `Result<T>`.
  - `Harbor.Claims.Api` — endpoints, `ProblemDetailsMapper`, auth + security-headers middleware, composition root.
  - `Harbor.Claims.Infrastructure` — `InMemoryClaimStore`, `InMemoryAuditStore`, `SystemClock`, `TelemetrySink`, `NoOpReconciliationHook`, `Add*Dependencies()` DI extensions.
  - `Harbor.Claims.Tests` — xUnit; unit (Domain), integration (`WebApplicationFactory<Program>` + in-memory stores), concurrency + boundary corpora.
- **CI (GitHub Actions):** build, `dotnet test --collect` with coverage gate (80% overall / **100% matching-dedup path**, NFR-12); analyzer gate for file/function size, `Result<T>` pattern, console-write ban (NFR-13); security-review gate on matching/identity/audit paths (NFR-05); the CI load test harness stub for NFR-01/02 (aspirational, Phase 6).
- **Azure:** App Service + App Insights wiring; TLS 1.2+ floor / HSTS config (NFR-04); health probe for RTO ≤ 60 s (NFR-10).
- **`Program`** exposed for `WebApplicationFactory<Program>` integration tests (testing rules).

## 3. Implementation Section Breakdown (logical units of work)

Sized so each is independently testable. Order reflects dependency, not size.

| Sec | Section | Delivers | Depends on | ADR |
| --- | --- | --- | --- | --- |
| S1 | Domain core — value objects | `MatchKey`, `LossLocation.Normalize`, enums, `Report`, `Claim` (append) | — | ADR-001, ADR-004 |
| S2 | Time + window | `IClock`, `SystemClock`, window computation | S1 | ADR-003 |
| S3 | Match decision (pure) | `MatchDecision` fn over (incoming, candidate?, anchor) → `Created`/`MatchedExisting`/`Rejected` | S1, S2 | ADR-001, ADR-003 |
| S4 | Store ports + in-memory adapters | `IClaimStore`/`IAuditStore`, `InMemoryClaimStore` (atomic `FindOrCreate` + bounded index), `InMemoryAuditStore` | S1, S3 | ADR-002, ADR-005, ADR-007 |
| S5 | Audit record + unit-of-work | `AuditRecord`, atomic audit write, by-claim/by-report queries | S4 | ADR-005 |
| S6 | No-policy advisory | `PossibleDuplicateAdvisory` (audit-only), no-policy create path | S4, S5 | ADR-006 |
| S7 | Application orchestration | `IntakeService`, `IntakeRequestValidator`, `ReplayGuard`, `Result<T>` | S3, S4, S5, S6 | all |
| S8 | API surface | endpoints, `ProblemDetailsMapper`, auth/security middleware, versioning | S7 | api-contracts |
| S9 | Reconciliation seam | `IReconciliationHook` + `NoOpReconciliationHook`, no-op wiring | S4 | ADR-008 |
| S10 | Cross-cutting | telemetry sink, config (`IOptionsMonitor`), CI gates, load harness stub | S8 | design §5 |

### Recommended order & rationale

**S1 → S2 → S3 → S4** is the critical spine and must come first: the handoff names AQ-01+AQ-02 (match key + concurrency) the highest-risk part, and S3's pure decision + S4's atomic store are exactly that. Write the four canonical matching cases (idempotent in-window repeat, out-of-window new, distinct-loss-same-policy new, no-policy always-new) and the **day-6/7/8 + 168 h+1 s** boundary as the first tests (TDD, Constitution Principle 3) before broadening. **S5, S6, S9 hang off S4** and can proceed in parallel once the store exists. **S7** integrates the spine; **S8** exposes it; **S10** is cross-cutting throughout. S9 (reconciliation seam) is trivial and can land any time after S4 — it is inert.

Parallelization: after S4, {S5, S6, S9} run concurrently; S10's CI/analyzer gates can be stood up in parallel with S1 from day one.

## 4. Interface Contracts Between Sections

- **S3 → S7:** `MatchDecision(incoming, candidate?, anchorTimestamp) → Decision`. Pure, no I/O, no clock. S7 supplies the candidate (from S4) and anchor (from the candidate claim).
- **S4 → S7:** `IClaimStore.FindOrCreate(matchKey, incomingReport, nowUtc) → (Claim, DecisionOutcome)` is **atomic** (ADR-002). `Append`, `GetById`. No-policy path calls a distinct `CreateUnmatched(incomingReport)` that never touches the index (ADR-006).
- **S5 → S7:** `IAuditStore.Append(record)` participates in the same unit of work; `GetByClaimId`, `GetByReportId`. S7 must treat an audit-append failure as a decision-not-committed 503 (BR-06).
- **S2 → S3/S4/S7:** `IClock.UtcNow` is the **only** time source; no direct `DateTime.UtcNow` anywhere (analyzer-enforced).
- **S6 → S5:** advisory returns `IReadOnlyList<ClaimId>` written only to `AuditRecord.possibleDuplicateCandidates`; failure degrades to empty (never blocks S7).
- **S7 → S8:** `IntakeService.Handle(request) → Result<IntakeResult>`; S8 maps `Result` failure categories to problem-details (api-contracts §5).
- **S9 → composition root:** `IReconciliationHook` bound to `NoOpReconciliationHook`; **no** section may call it in v1.

## 5. Risk Tiers Implied by the Design

| Tier | Sections | Why | Required evidence |
| --- | --- | --- | --- |
| **Critical** | S3, S4 (match decision + atomic store) | Over-merge (R-01) and concurrent-duplicate (R-08) both live here; BR-01/BR-02 non-waivable. | 100% branch coverage; adversarial safety corpus; N-way concurrency test asserting one id. |
| **High** | S2 (window), S5 (audit UoW), S6 (no-policy) | Boundary off-by-one (R-02); un-evidenced decision (BR-06); no-policy advisory leaking into the id. | Day-6/7/8 + 168 h+1 s tests; "no committed decision lacks a record" invariant test; two-policy-less-reports-distinct-id test. |
| **Standard** | S1, S7, S8, S10 | Supporting structure; correctness flows from the tiers above. | 80% coverage; contract tests; analyzer + security-review gates. |
| **Inert** | S9 (reconciliation seam) | No-op in v1; cannot affect behavior. | Test asserting the hook is never invoked on any v1 path. |

Every PR touching S2–S6 (matching, identity, audit) carries a recorded security review (NFR-05).

## 6. Open Technical Questions for Implementation

1. **Location normalization edge rules (ADR-001):** exact handling of partial structured addresses (postal present, street absent) and non-ASCII case-folding — pin during S1 with the safety corpus; must stay conservative (never collapse two distinct locations).
2. **`FindOrCreate` factory side-effect ordering (ADR-002):** confirm in S4 that the `GetOrAdd` factory does no observable work (audit is written by S7 after the winning claim resolves), so a discarded losing factory has no effect.
3. **Match-index eviction mechanism (ADR-007):** evict-on-touch vs a lightweight sweep — measure under the concurrency test; must never evict a still-in-window claim.
4. **Replay vs business-match interaction (api-contracts §3.4):** confirm a same-`reportId` retry returns the original result *without* re-running matching, and that this is distinct from business idempotency.
5. **`ruleVersion`/`specId` source (ADR-005):** where these are configured (`IOptionsMonitor`) and how a rule change bumps `ruleVersion` for replay (NFR-15).

## 7. Risks Carried Into Build

| ID | Risk | Impact | Mitigation in build |
| --- | --- | --- | --- |
| R-01 | Matching over-merges two distinct losses (esp. no-policy). | Critical | Pure `MatchDecision` + adversarial corpus at 100%; BR-01/BR-02 as fail-able tests (S3, S6). |
| R-02 | Window off-by-one at the boundary. | High | ADR-003 single rule; day-6/7/8 + 168 h+1 s corpus on a fake clock (S2). |
| R-03 | No-policy reports carry too little signal to match safely. | High | Accepted by decision — always a separate claim (FR-09); advisory only (S6, ADR-006). |
| R-04 | Channels can't all integrate in the window. | Medium | Channel-agnostic contract (FR-14); phased rollout owned by Priya; service unaffected. |
| R-06 | Audit record misses a field the auditor expects. | High | Fixed Q-07 field set (ADR-005); `ruleVersion`/`specId` included; Priya Nadler signed the field set. |
| **R-07** | **Client assumes late reconciliation is in v1; pod defers it.** | **Medium** | **FR-15 P3 + ADR-008 inert seam. ACCEPTED DEFERRAL — must be confirmed on record with Priya Nadler before Design closes (see §8).** |
| R-08 | Concurrency race leaks a duplicate. | High | ADR-002 atomic compare-and-insert; N-way concurrency test in the critical-path corpus (S4). |

## 8. Accepted Deferral — R-07 (gate item before Design closes)

**Late-policy-number reconciliation (FR-15) is deferred out of v1 by design decision (ADR-008).** The seam is left (inert `IReconciliationHook` + already-emitted audit candidates/rule-version) so v2 adds it with no v1 match-path change. Per the Phase 2 handoff and R-07, **the deferral must be confirmed on record with Priya Nadler before the Design gate is signed** — the client may have assumed reconciliation ships in v1. This is recorded here as an **accepted deferral pending Priya Nadler's on-record confirmation**; Maya Chen holds the Design gate open on this item. If Priya does not confirm, scope reopens from Requirements for FR-15 (ADR-008 review trigger).
