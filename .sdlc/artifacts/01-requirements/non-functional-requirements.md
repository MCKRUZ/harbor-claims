# Non-Functional Requirements — Harbor Claims (FNOL Intake)

**Phase:** Requirements (Phase 1) · **Date:** 2026-07-24 · **Sponsor:** Priya Nadler · **Owner:** Maya Chen
**Traces to:** Phase 0 `constraints.md`, `success-criteria.md`; profile `profile.yaml`

Every NFR below is quantified, testable, and carries a **Measurement Basis** recording where its threshold came from — `Measured`, `Industry standard`, `Contractual`, or `[aspirational — validate Phase 6]`. An aspirational threshold is honest, not a failure; each has an agreed Phase 6 measurement method recorded at the end of this document.

Load context for the numbers: current volume is ~3,200 FNOL/month (~107/business-day, ~11/hour, peak well under 1 request/second), synchronous to a phone or web intake flow.

## Performance

| ID | Requirement | Metric | Test Method | Priority | Measurement Basis |
| --- | --- | --- | --- | --- | --- |
| NFR-01 | Intake decision latency is low enough to sit inside a live phone/web report flow. | P95 end-to-end decision latency ≤ 300 ms at 10 concurrent requests | Load test in CI (in-memory store) asserting P95 ≤ 300 ms over 1,000 requests at concurrency 10 | P0 | Industry standard: interactive API response < 300 ms (Nielsen response-time guidance); exact number `[aspirational — validate Phase 6]` under production hardware |
| NFR-02 | The service sustains throughput far above current peak so an adoption spike cannot degrade intake. | ≥ 20 intake decisions/second sustained with P95 ≤ 500 ms | Load test asserting sustained 20 req/s for 60 s | P1 | `[aspirational — validate Phase 6]` — ~100× current peak (~0.2 req/s), headroom target |

## Security

| ID | Requirement | Metric | Test Method | Priority | Measurement Basis |
| --- | --- | --- | --- | --- | --- |
| NFR-03 | Every intake endpoint requires authenticated, authorized callers (channel front-ends are service clients). | 100% of intake requests require a valid credential; 0 anonymous decisions | Integration test: unauthenticated request → 401, no claim created, no decision audit | P0 | Contractual: SOC 2 access control; global security rules |
| NFR-04 | Policyholder identity and loss location are classified Confidential and protected in transit. | 100% of traffic over TLS 1.2+; PII never emitted to logs in plaintext | Config assertion (HSTS, TLS floor) + log-scrub test on a sampled decision | P0 | Contractual: SOC 2 data classification |
| NFR-05 | Any change to matching, identity, or audit code passes security review before merge. | 100% of PRs touching those paths carry a recorded security review | CI gate on labelled paths; SOC 2 change-control evidence | P0 | Contractual: `profile.yaml require_security_review` |
| NFR-06 | Error responses never leak stack traces, internal paths, or another policyholder's data. | 0 responses containing stack traces / internal identifiers | Contract test asserting error bodies are field-level messages only | P0 | Industry standard: OWASP error-handling; global security rules |

## Scalability

| ID | Requirement | Metric | Test Method | Priority | Measurement Basis |
| --- | --- | --- | --- | --- | --- |
| NFR-07 | The service absorbs 2× current volume without architectural change. | Correct behavior + P95 ≤ 300 ms at ~6,400 FNOL/month-equivalent load | Load test at 2× monthly-volume-equivalent rate | P1 | Measured: current 3,200/month baseline (Phase 0 metrics) + growth allowance |
| NFR-08 | The in-memory match set stays bounded — matching only needs claims whose window is still open plus the v1 working set. | Active match index holds ≤ 1 week of claims (~750) for window checks; full store bounded to v1 retention | Unit test on index eviction past the 168 h window; memory assertion under sustained load | P1 | Measured: ~750 claims/week derived from 3,200/month |

## Reliability

| ID | Requirement | Metric | Test Method | Priority | Measurement Basis |
| --- | --- | --- | --- | --- | --- |
| NFR-09 | Idempotency holds under concurrency: simultaneous identical reports yield exactly one claim. | 0 duplicate claims for one match key under N concurrent identical submissions | Concurrency test firing N simultaneous identical requests; assert one claim id returned N times | P0 | Contractual: Success Dimension 2 (100% idempotency) |
| NFR-10 | v1 has no durable persistence; this limitation is explicit and bounded, not silent. | On process restart, RPO = state since last start (data not durable); RTO ≤ 60 s to healthy | Documented limitation + startup health-probe test; durable store deferred (out of v1 scope) | P0 | Contractual: Discovery decision (`database: in-memory`, durability deferred) |
| NFR-11 | The service meets an availability target consistent with sitting in a live report flow, with a defined fallback. | 99.5% monthly availability; on outage, channels fall back to legacy "create claim" (no data loss, duplicates reconciled later) | Azure App Service availability metric + documented fallback runbook | P1 | `[aspirational — validate Phase 6]`; fallback path is Industry standard (graceful degradation) |

## Maintainability

| ID | Requirement | Metric | Test Method | Priority | Measurement Basis |
| --- | --- | --- | --- | --- | --- |
| NFR-12 | Test coverage floors are enforced, with the matching/dedup path fully covered. | ≥ 80% overall line coverage; 100% on the matching/dedup critical path | Coverage gate in CI (`dotnet test --collect`) failing the build below floor | P0 | Contractual: `profile.yaml coverage_minimum 80 / coverage_critical 100` |
| NFR-13 | Code stays small, immutable, and side-effect-disciplined so the safety-critical logic is reviewable. | ≤ 400 lines/file, ≤ 50 lines/function; `Result<T>` for expected failures; no console logging | Lint/analyzer gate in CI on file/function size, `Result` pattern, and console-write ban | P0 | Contractual: `profile.yaml` quality + coding-style rules |
| NFR-14 | Every decision emits structured telemetry to App Insights, and its audit record is written atomically with the decision. | 100% of decisions produce a structured App Insights event AND an audit record in the same unit of work | Integration test asserting no committed decision lacks an audit record; telemetry schema test | P0 | Contractual: SOC 2 audit trail; App Insights is the sanctioned sink |
| NFR-15 | Every match decision is replayable from its audit record (deterministic matching). | 100% of `MatchedExisting` / `Created` decisions reproducible from recorded match-key components + anchor timestamp | Property test: replaying recorded inputs yields the recorded outcome | P1 | Contractual: SOC 2 evidence integrity; supports Success Dimension 4 stretch |

## Aspirational thresholds — agreed Phase 6 measurement method

Per the phase spec, every `[aspirational]` threshold has its Phase 6 validation agreed now (who, how, what happens if the measured value exceeds target). Aspirational thresholds must be measured in Phase 6 and revised if unachievable.

| NFR | Aspirational threshold | Phase 6 measurement method | If exceeded |
| --- | --- | --- | --- |
| NFR-01 | P95 ≤ 300 ms at concurrency 10 (on production hardware) | Pod runs the CI load test against a production-equivalent App Service SKU; Maya Chen reviews the P95. | If P95 > 300 ms, profile the hot path; if still over, Priya Nadler agrees a revised interactive threshold (e.g. 500 ms) — the requirement is that intake feels instant in the call flow, not the exact number. |
| NFR-02 | ≥ 20 req/s sustained, P95 ≤ 500 ms | Pod runs a 60 s sustained-throughput test on the production SKU. | If not met, confirm whether real peak ever approaches it (it is ~100× current peak); relax the target to a measured realistic peak with headroom rather than over-engineer. |
| NFR-11 | 99.5% monthly availability | Read Azure App Service availability metric over the first two full months post go-live; Priya Nadler reviews against the fallback's cost. | If below 99.5%, the legacy fallback covers correctness; decide with Priya whether to invest in redundancy or accept the fallback for v1. |

All other thresholds are Measured, Industry standard, or Contractual and are enforced from the first relevant build increment.
