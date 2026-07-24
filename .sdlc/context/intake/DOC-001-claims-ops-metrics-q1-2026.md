---
doc_id: "DOC-001"
filename: "claims-ops-metrics-q1-2026.md"
type: "markdown"
source_path: "docs/intake/claims-ops-metrics-q1-2026.md"
estimated_tokens: 718
created: "2026-04-14"
---
<!-- TARGET: 750 tokens. Prioritize: Overview > Extractable Requirements > Key Terms > Relevance. -->

# DOC-001: claims-ops-metrics-q1-2026.md

## Document Overview
A Claims Operations metrics sheet covering Q1 2026 (Jan–Mar) monthly averages, pulled from the claims system of record and Ops timekeeping on April 8, 2026. It quantifies FNOL volume, the *measured* duplicate rate, the missing-policy-number problem, the channel mix, and the adjuster effort spent on manual reconciliation. It also lists the two open SOC 2 exceptions in the claims-merge area and gives data-quality observations for the vendor. Its through-line: report the numbers as measured, and flag that measured duplicate rate (12%) runs lower than staff perception.

## Key Information
- **Purpose:** Give the delivery partner the hard, measured baseline numbers for the engagement rather than anecdote.
- **Audience:** The Harbor Claims delivery pod (vendor) and Claims Operations.
- **Scope:** FNOL volume, duplicate rate, channel breakdown, reconciliation effort, SOC 2 exception summary, data-quality notes. Q1 2026 monthly averages.

## Extractable Requirements
- Baseline to beat: ~3,200 FNOLs/mo; **measured duplicate rate 12%** (~384 duplicate files/mo).
- **28% of FNOLs arrive with no policy number** (~896/mo) — concentrated on phone and agent channels.
- Manual reconciliation costs **141 adjuster-hours/mo**, ~90 min/adjuster each morning — the cost the engagement is meant to reduce.
- Policy number is the single most reliable match key; name/address/loss-date are present but quality varies (nicknames, mis-keyed addresses).
- No system "duplicate flag" field exists today; duplicates are found by manual reconcile, not a field.
- Any merge system inherits two SOC 2 exceptions: HM-SOC2-2025-03 (wrong merge across policyholders, High) and HM-SOC2-2025-07 (incomplete merge audit trail, Medium).

## Key Terms & Definitions
| Term | Definition |
|------|-----------|
| Measured duplicate rate | 12% — duplicates of a loss already on file, confirmed by the claims system or a reconcile pass (not perception). |
| No-policy-number FNOL | An intake with no policy number captured; 28% of volume, mostly phone/agent. |
| Manual reconciliation | The morning adjuster pass that finds and merges duplicates by hand; 141 hrs/mo. |
| Caught vs. missed | Caught = duplicate found in the reconcile pass; missed = surfaces downstream (e.g., customer call), costlier. |

## Relevance to Project
This is the quantitative anchor for the engagement. It supplies the candidate success baseline (12% measured, 141 hrs/mo) and is the corpus's authoritative counter to the "roughly a quarter" perception in DOC-003. The 28%-no-policy-number figure is the technical crux the whole dedup approach must contend with, and the SOC 2 summary points at DOC-004.
