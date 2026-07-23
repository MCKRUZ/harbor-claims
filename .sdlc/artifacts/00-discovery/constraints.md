# Constraints — Harbor Claims (FNOL Intake)

**Phase:** Discovery (Phase 0) · **Date:** 2026-04-03 · **Sponsor:** Priya Nadler · **Owner:** Maya Chen

These are the non-negotiables that shape the solution space. Each has a rationale — an undocumented constraint gets challenged later, so the "why" is recorded here. Every assumption embedded below is a risk if wrong; the riskiest ones are carried into `phase1-handoff.md`.

## Constraint table

| Constraint | Type | Rationale | Impact if violated |
| --- | --- | --- | --- |
| Backend implemented in C# on .NET 10 | Technical | Harbor Mutual's engineering standard and the delivery pod's expertise; the profile fixes the stack. | Team cannot maintain it; falls outside Harbor's supported runtime and CI images. |
| Tests written with xUnit; TDD required | Technical / Process | Profile mandates test-first; the dedup rule's correctness is the whole product and must be pinned by tests before code. | Untested matching logic ships; the safety guarantee (zero wrong merges) becomes unverifiable. |
| Persistence is an in-memory store; no database, no migrations in v1 | Technical | Profile sets `database: in-memory`. v1 proves the intake and matching behavior; durable storage is a later concern. | Scope balloons into schema/migration work v1 was never meant to carry; timeline slips. |
| Host on Azure App Service with Application Insights | Technical / Operational | Harbor Mutual's approved cloud footprint; App Insights is the sanctioned telemetry sink and feeds the audit/observability story. | Deployment lands outside Harbor's governed environment; telemetry and audit trail have no approved home. |
| CI/CD via GitHub Actions | Technical / Operational | Profile standard; gates (coverage, review, security) run in the pipeline. | Quality gates aren't enforced automatically; SOC 2 change-control evidence is lost. |
| SOC 2: every intake and match decision writes a structured audit record | Compliance | Harbor Mutual is SOC 2 in scope and the last cycle logged 2 claim-integrity exceptions; a uniform decision trail is required to close them. | Audit exceptions recur; the engagement fails its own success Dimension 4; client-facing compliance risk. |
| All changes peer-reviewed; matching/identity/audit changes also pass security review | Compliance / Process | Profile requires code review and security review; change approval is peer-review under SOC 2. | Change-control evidence is incomplete; unreviewed changes to the safety-critical path merge. |
| Safety rule: two reports both lacking a policy number must never be merged | Business / Compliance | The core danger — merging two distinct losses silently destroys a real claim. With no policy number there is no safe key, so these reports must produce separate claims. | The single worst outcome of the project occurs: a genuine loss is erased by a wrong merge. Non-waivable. |
| Idempotency rule: a repeat of the same loss within the policy window returns the first claim's id | Business | The signature behavior Harbor Mutual is buying; it is the mechanism that removes duplicates at the source. | Duplicates persist; the efficiency and idempotency success criteria cannot be met. |
| Same-loss matching uses a 7-day window when a policy number is present | Business | Operationally agreed boundary for "same loss" — long enough for call-backs and cross-channel re-reports, short enough to avoid colliding with a genuinely new loss on the same policy. | Window too wide merges distinct losses on one policy; too narrow lets duplicates through. |
| No user-facing UI in v1; consumed by existing channel front-ends via API | Technical / Scope | `project_type: service`. Harbor Mutual already owns the phone/web/agent front-ends; the value is the shared intake decision, not new screens. | Effort diverts to UI Harbor did not ask for; the service contract with existing channels is under-specified. |
| Max 400 lines/file, 50 lines/function; immutability; `Result<T>` for expected failures; no console logging | Technical / Style | Profile coding standards; keeps the safety-critical matching logic small, reviewable, and side-effect-free. | Code review rejects the change; complex matching logic becomes unreviewable and error-prone. |
| Delivery cadence follows the SDLC phase gates; sign-off required per phase | Process / Timeline | The engagement is run under the `claude-code-sdlc` harness; Maya Chen signs Discovery/Requirements/Design, Rob Feld signs Foundation. | Phases advance without evidence or sign-off; SOC 2 change-control and engagement governance break down. |
| Branches named `spec/NNNN-description`; commits `type: description` | Process | Profile conventions; ties commits to spec IDs for traceability required by the audit trail. | Traceability from requirement to code is lost; audit walkthrough cannot follow the thread. |

## Assumptions treated as given (each a risk if wrong)
- FNOL volume stays near ~3,200/month; an in-memory store is adequate for v1 at that scale.
- The three channels can be adapted to call a shared intake API rather than writing claims directly — this integration is available within the engagement window.
- A 7-day window is the correct operational definition of "same loss" when a policy is present; this is confirmed with Priya Nadler's operations team, not assumed by the pod.
- Reports carry enough consistent signal (loss date, loss location, reporter/insured identity) to support safe matching when a policy number is present.
- Durable persistence, cross-region availability, and historical back-fill of existing duplicates are explicitly out of v1 scope.
