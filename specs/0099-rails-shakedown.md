---
spec: "0099"
name: "rails-shakedown"
status: ready            # draft | ready | in-flight | merged
risk: LOW                # HIGH | MEDIUM | LOW — first-class field; sets review depth
source: "—"              # a rails shakedown, not a product story
channel: ""
harness_context: "the ClaimsService intake seam"
created: "2026-05-04"
---

# Spec 0099 — Rails shakedown (prove the gates, not the product)

<!--
  A deliberately trivial change whose only purpose is to prove the rails run green end to end
  with the CI credential wired: CI, spec-gate, grader, correctness, and (with the risk:high probe
  label) security. Not a product change — close this PR once the checks are green.
-->

## Goal
`ClaimsService.Intake` carries a `<summary>` doc-comment naming the D-07 duplicate-merge seam, so
the "always opens a new claim" behaviour and the seam 0016 closes are documented at the call site.

## Why
Shakedown of the delivery rails before spec 0016 rides them on camera: confirm the CI credential
(`CLAUDE_CODE_OAUTH_TOKEN`) authenticates the grader/correctness/security gates and they post green.

## Scope

### In scope
- A `<summary>` XML doc-comment on `ClaimsService.Intake` in `src/HarborClaims.Api/Claims/ClaimsService.cs`.

### Out of scope
- Any behaviour change — this is comment-only; `Intake` still opens a new claim (0016 changes that).
- Any other file.

## Acceptance Checks
- [ ] `ClaimsService.Intake` has a `/// <summary>` doc-comment that names the D-07 seam.
- [ ] `dotnet build HarborClaims.slnx` stays green (`0` warnings, `0` errors) and all tests pass.

## Risk Tier
**Tier:** LOW
**Why this tier:** A doc-comment on an existing method within the established pattern — no behaviour
change, nothing hard to undo.

## Delegation Plan
- **Scope (file patterns):** `src/HarborClaims.Api/Claims/ClaimsService.cs`.
- **Context (pattern to reuse):** the existing `ClaimsService` comment style.
- **Permissions:** auto-allowed — `dotnet build`, `dotnet test`, reads.
- **Gated paths touched:** none.

## Checking Plan
**Ladder depth:** LOW
**Specifics:** CI green + spec-gate; grader advisory verdict; correctness gate on the source change;
a non-author look. Security runs only via the `risk:high` shakedown probe label on this PR.

## Decision List
- none
