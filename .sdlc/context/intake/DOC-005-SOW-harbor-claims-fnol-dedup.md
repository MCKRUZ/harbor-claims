---
doc_id: "DOC-005"
filename: "SOW-harbor-claims-fnol-dedup.md"
type: "markdown"
source_path: "docs/intake/SOW-harbor-claims-fnol-dedup.md"
estimated_tokens: 1329
created: "2026-04-14"
---
<!-- TARGET: 750 tokens. Prioritize: Overview > Extractable Requirements > Key Terms > Relevance. -->

# DOC-005: SOW-harbor-claims-fnol-dedup.md

## Document Overview
The Statement of Work / RFP (HM-CLM-2026-0417, issued Apr 6, 2026) for the FNOL Duplicate Claim Detection & Auto-Merge Initiative, codename Harbor Claims. It frames the business problem (one loss reported across channels opens multiple claim files, reconciled by hand), states objectives, scope, an aggressive timeline, and success criteria. Its defining feature is the strength of the auto-merge mandate: it asks the vendor to automatically detect and merge ALL duplicates so no duplicate ever reaches an adjuster, drive manual reconciliation to zero, and eliminate duplicates rather than flag them. It also names the SOC 2 obligations and audit-trail expectations as non-negotiable.

## Key Information
- **Purpose:** Solicit a delivery proposal and define the target end-state and success criteria for the engagement.
- **Audience:** Prospective delivery vendors (procurement + business sponsor).
- **Scope:** Background, problem framing, objectives, in/out-of-scope, timeline, success criteria, assumptions/constraints, compliance note, budget.

## Extractable Requirements
- **Objective 2 (the mandate):** "Automatically detect and merge ALL duplicate claims so that no duplicate ever reaches an adjuster." Manual reconciliation workload "driven to zero." "We want duplicates eliminated, not flagged for someone to look at later."
- Detect duplicates at/near point of intake across all three channels; auto-merge/consolidate; **preserve all policyholder data** from every contributing report (e.g., photos survive the merge).
- Reduce adjuster reconciliation time to negligible; improve open-claim reporting accuracy.
- Primary success expectation (verbatim): a policyholder reports once/twice/five times, any channel, and Harbor ends with exactly one clean claim file, "and no adjuster had to touch it to make that happen."
- Out of scope for v1: fraud detection, policy-admin changes, claims-system re-platforming.
- Timeline: kickoff mid-Apr, discovery late Apr–May, design sign-off June, **v1 production end of Q3 2026** ("aggressive but achievable").
- Constraints: regulated claims data; SOC 2 org; two exceptions in the merge area (see DOC-004); audit-trail completeness on any claim modification "non-negotiable." Client provides sponsor (Priya), SME adjuster (Dana), and call-center intake access.

## Key Terms & Definitions
| Term | Definition |
|------|-----------|
| Auto-merge | Automatically consolidating duplicate claim files with no adjuster action — the SOW's target function. |
| Driven to zero / eliminated not flagged | The SOW's stated end-state: manual reconciliation approaches zero and duplicates are merged, not surfaced for review. |
| No duplicate reaches an adjuster | Success criterion: the adjuster queue never sees a duplicate. |
| v1 | First production delivery, targeted end of Q3 2026; fraud, re-platforming, policy-admin excluded. |

## Relevance to Project
The contractual objective document and Source A of the primary contradiction. Its "merge ALL duplicates / driven to zero / eliminated, not flagged" mandate collides head-on with DOC-002's never-merge-the-unmatched rule and DOC-004's ban on automatic fuzzy merges — a collision that lands squarely on the 28% no-policy-number FNOLs. It also anchors the candidate success metric (reconciliation hours to zero / no duplicate reaches an adjuster) and the timeline pressure the room is working under.
