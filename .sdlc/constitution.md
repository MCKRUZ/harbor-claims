# Project Constitution

## Project Identity
- **Name:** Harbor Claims
- **Profile:** harbor-mutual
- **Created:** 2026-04-01

## Project Type
`service` — a backend API (First Notice of Loss intake service). No user-facing UI ships in v1; the service is consumed by Harbor Mutual's existing channel front-ends (call-center desktop, policyholder web portal, agent portal). This field drives template selection in Phases 6–9.

## Mission Statement
Harbor Claims is the front door for reporting an insurance loss at Harbor Mutual. When a policyholder tells us about a loss — by phone, on the web, or through their agent — this service records that report once, cleanly, and gives back a single claim number that every channel and every adjuster can trust. Its job is to make sure that reporting the same accident twice does not create two claims, while never confusing two genuinely different accidents for the same one. Getting that balance right protects policyholders from conflicting claim numbers, saves adjusters the hours they currently lose reconciling duplicates, and keeps the claim record clean enough to satisfy a SOC 2 audit.

## Governing Principles

### 1. A loss is recorded once — but two losses are never confused for one
Idempotent intake is the reason this project exists. Reporting the same loss a second time must return the original claim's id, not a new one. The inverse is a safety rule with no exceptions: two reports that cannot be positively matched to the same loss must produce two separate claims. When the evidence to match is absent — most importantly when an early report arrives with no policy number — the service creates a new claim rather than risk merging two different losses. Over-merging is treated as a defect of the highest severity; leaving a duplicate is a lesser, recoverable fault.

### 2. Expected failures are values, not exceptions
Validation problems, business-rule rejections, and "cannot match" outcomes are ordinary results of intake, not exceptional conditions. They surface through `Result<T>`. Exceptions are reserved for genuinely unexpected faults (infrastructure, programming errors). A `try/catch` that could have been a `Result` is a code-review finding.

### 3. Test-first, and the test must be able to fail
No production behavior is written before a test that fails without it. Every branch of matching and dedup logic — especially the no-policy-number path and the 7-day window boundary — carries a test that encodes *why* the behavior matters, not merely that the method runs. Coverage floor is 80% overall and 100% on the dedup/matching critical path.

### 4. Every claim action is auditable
Harbor Mutual is SOC 2 in scope. Each intake, each match decision, and each returned claim id leaves a structured, queryable trace explaining what was decided and on what evidence. No silent merges, no un-logged rejections. The audit trail is a first-class output of the service, not a debugging afterthought.

### 5. Small, immutable, reviewed
Claims and the events that shape them are immutable once written; corrections are new records, not in-place edits. Files stay under 400 lines and functions under 50. Every change is peer-reviewed, and any change touching matching, identity, or the audit trail additionally passes security review before merge.

## Decision Authority
- **Phase transitions:** Require the phase gate to pass (automated checks) plus manual sign-off. **Maya Chen** (Pod Lead / engagement owner) signs the Discovery, Requirements, and Design gates. **Rob Feld** (Setup Owner) signs the Foundation gate. Sign-off is recorded in `state.yaml`.
- **Business scope and acceptance:** **Priya Nadler** (Claims Operations Manager, Harbor Mutual — Sponsor / Client Product Owner) is the authority on what "solved" means for the business. Changes to the success criteria or the in/out-of-scope boundary require her approval.
- **Architecture decisions:** Documented via ADRs in Phase 2. The pod proposes; Maya Chen approves. Any decision affecting the matching rule or the audit trail is flagged for Priya Nadler's awareness.
- **Scope changes:** Require re-evaluation starting from the affected phase and Priya Nadler's approval before the boundary moves.
- **Compliance overrides:** Any deviation from SOC 2 audit-trail or peer-review requirements MUST be documented with justification and approved by both Maya Chen and Priya Nadler. Overriding the safety principle (Principle 1) is out of bounds — it cannot be waived.

## Amendment Process
This constitution MAY be amended during any phase. Changes MUST be:
1. Documented with rationale in the amendment note.
2. Reviewed by Maya Chen; business-facing amendments additionally reviewed by Priya Nadler.
3. Recorded in the SDLC state history with the amending phase and date.

Principle 1 (idempotent intake without over-merging) is the project's reason for existing. It may be clarified but not removed or weakened by amendment.
