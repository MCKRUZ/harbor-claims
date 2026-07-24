---
doc_id: "DOC-004"
filename: "soc2-finding-memo-2026.md"
type: "markdown"
source_path: "docs/intake/soc2-finding-memo-2026.md"
estimated_tokens: 871
created: "2026-04-14"
---
<!-- TARGET: 750 tokens. Prioritize: Overview > Extractable Requirements > Key Terms > Relevance. -->

# DOC-004: soc2-finding-memo-2026.md

## Document Overview
An internal Compliance & Internal Audit memorandum (Apr 3, 2026) to Priya Nadler, restating the two open SOC 2 Type II exceptions in the claims-merge area so the Claims Ops team and the delivery partner design around them. Both findings remain open pending remediation, and the memo states plainly that any new system that merges claim files **inherits these control expectations**. It details HM-SOC2-2025-03 (a High-severity wrong merge that combined two different policyholders' losses on superficially similar attributes) and HM-SOC2-2025-07 (Medium-severity incomplete audit trail on merge/unmerge). It closes by declaring two non-negotiable principles: zero incorrect merges, and a complete, immutable audit trail on every merge.

## Key Information
- **Purpose:** Put the two open merge-related SOC 2 exceptions in front of Ops and the vendor as hard design constraints, not aspirations.
- **Audience:** Priya Nadler / Claims Operations and the delivery partner (under NDA).
- **Scope:** Two findings — wrong cross-policyholder merge and incomplete merge audit trail — with descriptions, impact, root observation, and requested remediations.

## Extractable Requirements
- **HM-SOC2-2025-03 (High, open):** No two claim files may be merged without a **positive, verifiable match** confirming same policyholder + same loss. Fuzzy/probable matches (name+address+date absent a hard identifier) **must not proceed automatically** and must not proceed at all without explicit human confirmation of identity.
- Management directive any automated system must uphold (not relax): "never merge two losses that cannot be positively matched to the same policyholder."
- **HM-SOC2-2025-07 (Medium, open):** Every merge/unmerge must write a complete, immutable audit record — actor, timestamp, source claim IDs, resulting claim ID, and match basis/evidence.
- Pre-merge state must be reconstructable; a merge must be reversible with full fidelity.
- Audit records retained per claims-data retention policy and queryable for audit sampling.
- Two non-negotiables for anything built: (1) zero incorrect merges (a wrong merge is worse than a missed duplicate); (2) complete immutable audit trail on every merge. Compliance will participate in design review.

## Key Terms & Definitions
| Term | Definition |
|------|-----------|
| Positive, verifiable match | Confirmation two files are the same policyholder + same loss via a hard identifier; the bar before any merge. |
| Incorrect merge | Combining two different policyholders' losses into one file — a confidentiality breach (HM-SOC2-2025-03). |
| Audit trail (merge) | Immutable record of actor, time, source/result IDs, and match basis; must make pre-merge state reconstructable. |
| Non-negotiable | Zero incorrect merges + complete audit trail; framed as hard constraints, not aspirations. |

## Relevance to Project
The compliance backbone of the corpus and Source B (with DOC-002) of the primary contradiction: it forbids automatic merges on fuzzy matches without explicit human confirmation — the exact case that arises for the 28% no-policy-number FNOLs. It hard-constrains the safety posture and adds a second firm requirement (immutable, reversible audit trail) that any merge design must satisfy.
