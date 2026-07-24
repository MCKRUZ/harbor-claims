# Harbor Claims — FNOL Intake Service

Harbor Claims is the **First Notice of Loss (FNOL) intake service** for Harbor Mutual.
Its one job is to take a loss report from any channel — the call-center desktop, the
policyholder web portal, or the agent portal — and answer a single question honestly:

> *Is this a **new** claim, or is it the **same loss** we already have on file?*

It returns one trustworthy claim id, and it writes an immutable audit record for every
decision in the same unit of work as the decision itself. Nothing else. It is deliberately
small: a single in-process C#/.NET 10 backend behind an authenticated HTTP contract.

---

## Why it exists — the safety contract, in plain language

Harbor Mutual was opening **duplicate claims for one loss** when a policyholder reported the
same incident through two channels (phone, then web). Duplicate claims corrupt reserves,
confuse adjusters, and fail SOC 2 review. This service closes that gap with three promises a
non-engineer can hold the team to:

1. **Same loss → one claim id.** If the same loss (same policy, loss date, location, and loss
   type) is reported again **within a 7-day (168-hour) window**, every report collapses onto
   the **first** claim's id — even across channels. Callers get `MatchedExisting`, not a
   second claim.
2. **Two no-policy reports never merge.** A report submitted **without a policy number** is
   *always* a new claim and is *never* matched against anything. We would rather open two
   claims for one loss than silently merge two strangers' losses into one. Safety beats
   tidiness.
3. **Every decision is audited.** New or matched or rejected, each decision writes a fixed-field
   audit record. No decision is allowed to commit unless its audit record commits with it. If
   the audit store is unavailable, the request is refused (HTTP 503) and is safe to retry —
   there is no such thing as an unaudited decision.

These three promises are the product. The rest of this repository is the machinery that keeps
them true under retries, concurrency, and multi-channel traffic.

---

## Architecture — Clean Architecture, type-organized layers

Dependencies point **inward**: `API → Application → Domain`. Infrastructure implements
Domain-owned interfaces (ports) and is wired only at the composition root. The safety-critical
matching logic lives in the Domain as a **pure decision function**, so every branch is testable
in isolation at 100% coverage.

```
 Channel front-ends  (Phone desktop · Web portal · Agent portal)   external, authenticated
          │  HTTPS (TLS 1.2+), bearer service credential
 ─────────┼─────────────────────────────  trust boundary  ─────────
          ▼
┌─────────────────────────────────────────────────────────────────┐
│ API layer          IntakeEndpoint · ClaimEndpoint                 │  thin; owns no business
│                    ProblemDetailsMapper · Auth + Security headers  │  logic
├─────────────────────────────────────────────────────────────────┤
│ Application layer  IntakeService · IntakeRequestValidator          │  orchestration,
│                    ReplayGuard · Result<T>                         │  validation, replay
├─────────────────────────────────────────────────────────────────┤
│ Domain layer       MatchKey · LossLocation.Normalize · Claim       │  pure, safety-critical
│                    Report · AuditRecord · MatchDecision (pure)     │  decision function
│                    ports: IClaimStore · IAuditStore · IClock       │
├─────────────────────────────────────────────────────────────────┤
│ Infrastructure     InMemoryClaimStore · InMemoryAuditStore         │  implements the ports;
│                    SystemClock · TelemetrySink                     │  wired at composition root
└─────────────────────────────────────────────────────────────────┘
```

| Layer | Owns | Depends on |
| --- | --- | --- |
| **API** (`HarborClaims.Api`) | HTTP surface, authentication, deserialization, mapping `Result<T>` → success body or RFC 9457 problem-details. No business logic. | Application |
| **Application** | `IntakeService` orchestration, `IntakeRequestValidator` (FluentValidation), `ReplayGuard` (transport idempotency), `Result<T>`. | Domain |
| **Domain** | The pure `MatchDecision` function, `MatchKey`, location normalization, the append-only `Claim` aggregate, `AuditRecord`, and the store/clock **ports**. No I/O. | nothing |
| **Infrastructure** | In-memory `IClaimStore`/`IAuditStore`, `SystemClock`, the App Insights telemetry sink, DI `Add*Dependencies()` extensions. | Domain (implements its ports) |

**Persistence is in-memory and non-durable in v1** (ADR-007): state lives in process memory
behind the store ports and is lost on restart. The ports are shaped so a durable store (Azure
SQL / Cosmos) drops in behind them with **no change to matching logic**. See
[`RUNBOOK.md`](./RUNBOOK.md) for the operational consequences.

---

## Prerequisites

| Tool | Version | Why |
| --- | --- | --- |
| .NET SDK | **10.0.301** (pinned in `global.json`, `rollForward: latestFeature`) | Build/run/test the service. |
| Git | any recent | Clone and contribute. |
| An HTTP client | `curl`, or VS Code with the **REST Client** extension | Exercise the endpoints via the `.http` files in `requests/`. |

No database, container runtime, or cloud account is required to build, run, or test locally —
the v1 store is in-memory. Azure resources are only involved when deploying (see `RUNBOOK.md`).

---

## Local setup

```bash
git clone <harbor-claims repo url>
cd harbor-claims

# Restore + build the whole solution (Domain, Application, Infrastructure, API, Tests)
dotnet build HarborClaims.slnx
```

The pinned SDK in `global.json` means `dotnet` will use 10.0.301 (or the latest 10.0 feature
band). If `dotnet --version` reports an older major, install the .NET 10 SDK first.

---

## Running the service

**Development (local Kestrel):**

```bash
dotnet run --project src/HarborClaims.Api
```

Configuration is layered: `appsettings.json` → `appsettings.Development.json` → environment
variables. The service exposes the three `/v1` endpoints described in
[`api-docs.md`](./api-docs.md). Every endpoint requires a valid bearer service credential; there
is no anonymous surface. See [`RUNBOOK.md`](./RUNBOOK.md) for the full configuration reference
(window length, `ruleVersion`, `specId`, retention bounds, auth settings) and for how the
credential is supplied locally vs. in Azure.

**Exercise it:** ready-to-run request files live in `requests/*.http` (open in VS Code with the
REST Client extension, run top-to-bottom). For a quick manual check with `curl`, see the
worked examples in [`api-docs.md`](./api-docs.md).

**Production:** the service is deployed to Azure App Service by the GitHub Actions
`deploy-dev` pipeline on merge to the default branch, with automatic rollback on a failed
health check. The deployment and rollback procedures are in [`RUNBOOK.md`](./RUNBOOK.md).

---

## Testing

```bash
# Full suite: Domain unit tests, WebApplicationFactory integration tests,
# the concurrency burst, and the adversarial matching corpus.
dotnet test HarborClaims.slnx

# With coverage (the CI gate enforces 80% overall / 100% on the matching-dedup path)
dotnet test HarborClaims.slnx --collect:"XPlat Code Coverage"
```

**The adversarial matching corpus** is the heart of the test suite and the evidence behind the
safety contract. It drives the decision function through the four canonical cases (in-window
repeat, out-of-window new, distinct-loss-same-policy new, no-policy always-new), the
day-6 / day-7 / day-8 and **168 h + 1 s** window boundary on a fake clock, and a 64-way
concurrency burst asserting exactly one claim per match key. In dev it runs **green**:
over-merge rate **0**, idempotency **100%**. It runs as part of `dotnet test`; to run it in
isolation, filter by the corpus test names, e.g.:

```bash
dotnet test HarborClaims.slnx --filter "FullyQualifiedName~Corpus"
```

Time is injected via `TimeProvider`/`IClock`, so the window-boundary cases are deterministic
and do not depend on wall-clock time.

---

## Configuration — where the knobs live

| Setting | Home | Notes |
| --- | --- | --- |
| Window length (default **168 h**) | `IOptionsMonitor` options (`appsettings*.json` / env) | Fixed by policy (BR-03), externalized only as a test seam. |
| `ruleVersion`, `specId` | `IOptionsMonitor` options | Stamped on every audit record; a matching-rule change **bumps `ruleVersion`** so decisions stay replayable (see `RUNBOOK.md`). |
| Match-index retention bounds | `IOptionsMonitor` options | Keeps the in-window working set bounded (~750 claims/week). |
| Auth settings, CORS allowlist | `IOptionsMonitor` options | Explicit channel-origin allowlist; never wildcard. |
| **Secrets** | Client's **GitHub org vault** (dev) / Azure Key Vault (prod) | **No secret is ever committed to source.** |

Full reference with valid values: [`RUNBOOK.md`](./RUNBOOK.md).

---

## Contributing

- **Branching:** feature branch off the default branch; open a PR. The default branch is
  protected — you cannot push to it directly.
- **CI gates (all blocking):** `build-and-test`, the coverage gate (80% overall / 100% on the
  matching-dedup critical path), the analyzer gate (file/function size limits, `Result<T>`
  pattern, coding-style rules), `correctness-review`, and `security-review`. A PR merges only
  when every gate is green.
- **Test-first is the rule, not a suggestion** (Constitution Principle 3): no production
  behavior lands before a test that fails without it. Matching/dedup branches — especially the
  no-policy path and the window boundary — must carry a test that encodes *why* the behavior
  matters.
- **Risk ladder:** changes touching the matching/dedup core carry the `risk:high` label and
  require a named human sign-off plus a non-author checker before merge.
- **Immutability & style:** records with `init` accessors for value types, `IReadOnlyList<T>`
  on public surfaces, `Result<T>` for expected failures (exceptions only for the truly
  exceptional). One class per file; files under 400 lines.

---

## Where to look next

| You want to… | Read |
| --- | --- |
| Call the API | [`api-docs.md`](./api-docs.md) |
| Deploy, roll back, or diagnose an incident | [`RUNBOOK.md`](./RUNBOOK.md) |
| Understand the design decisions | `.sdlc/artifacts/02-design/design-doc.md` and the ADRs |
| See what shipped and what was deferred | [`phase8-handoff.md`](./phase8-handoff.md) |
