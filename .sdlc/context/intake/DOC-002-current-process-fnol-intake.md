---
doc_id: "DOC-002"
filename: "current-process-fnol-intake.md"
type: "markdown"
source_path: "docs/intake/current-process-fnol-intake.md"
estimated_tokens: 1285
created: "2026-04-14"
---
<!-- TARGET: 750 tokens. Prioritize: Overview > Extractable Requirements > Key Terms > Relevance. -->

# DOC-002: current-process-fnol-intake.md

## Document Overview
A candid current-state narrative written by Claims Ops on 4/9/2026 to show the vendor how FNOL intake and duplicate reconciliation actually work on the floor — "warts and all." It walks the three intake doors (phone, web portal, independent agents), the classic Monday-call/Tuesday-photo duplicate, the ~28% of FNOLs that arrive with no policy number, and the manual morning reconcile. Crucially it states the floor's non-negotiable standing rule: never merge two losses that cannot be positively matched to the same policyholder. It closes by scoping what a system should help with — catch the obvious matches — and explicitly declining to guess on the hard no-policy-number cases.

## Key Information
- **Purpose:** Ground the vendor in the real process before designing, and pre-empt an over-promise on the hard cases.
- **Audience:** The Harbor Claims delivery pod (vendor).
- **Scope:** Intake channels, how duplicates arise, why policy-number matching fails for a quarter of volume, the manual reconcile flow, the never-merge-the-unmatched rule, caught-vs-missed outcomes.

## Extractable Requirements
- Every report opens a **new claim**; the system does not link a phone call and a later web upload for the same loss.
- **~28% of FNOLs have no policy number** at intake; for those there is "nothing clean to automatically match on" — only fuzzy name/address/loss/date.
- **Standing rule (non-negotiable):** "Adjusters never merge two losses they cannot positively match to the same policyholder." No policy number / can't confirm same person → LEAVE SEPARATE, do not merge; flag for follow-up.
- Asymmetry of error: a missed duplicate costs reconcile time; a **wrong merge is a genuine incident** (privacy/compliance), and drove the SOC 2 tightening.
- Stated desire for the system: catch the obvious ones (same policy number, same loss date, clearly same person); the no-policy-number cases are "a discovery conversation," not a place to guess.
- Morning reconcile ≈ 90 min/adjuster; team total tracked in DOC-001.

## Key Terms & Definitions
| Term | Definition |
|------|-----------|
| Positively match | Confirm same policyholder + same loss via policy number or a rock-solid identity match — the bar required before any merge. |
| The standing rule | Never merge two losses that cannot be positively matched to the same policyholder; when in doubt, do not merge. |
| Reconcile pass | The manual morning sort by policyholder/address/loss-date to find duplicate pairs. |
| Caught / Missed | Caught in the morning pass vs. surfaced later (often via customer call), which is a bigger cleanup. |

## Relevance to Project
This is the load-bearing constraint document. It supplies Source B of the primary contradiction: the floor's absolute never-merge-the-unmatched rule set against DOC-005's "merge ALL duplicates, driven to zero" mandate. It also frames the 28%-no-policy-number cases as the exact place the author does *not* want the system to guess — directly relevant to the auto-merge-vs-flag safety decision the workshop must make.
