# Document Registry
<!-- TARGET: 5000 tokens. If over budget, truncate Topic Clusters first, then trim 1-line descriptions. -->

Generated: 2026-04-14
Intake Path: `docs/intake`

## Document Corpus Summary

| Metric | Value |
|--------|-------|
| Total Documents | 5 |
| Total Estimated Tokens | 4,988 |
| File Types | markdown (5) |
| Index Budget | 5000 tokens |

## Document Index

| ID | Filename | Type | Est. Tokens | Key Topics | Summary |
|----|----------|------|-------------|------------|---------|
| DOC-001 | claims-ops-metrics-q1-2026.md | markdown | 718 | measured duplicate rate 12%, 28% no-policy-number, 141 reconcile hrs/mo, channel mix, SOC 2 summary | [Summary](../../context/intake/DOC-001-claims-ops-metrics-q1-2026.md) |
| DOC-002 | current-process-fnol-intake.md | markdown | 1285 | current-state process, morning reconcile, never-merge-the-unmatched rule, error asymmetry | [Summary](../../context/intake/DOC-002-current-process-fnol-intake.md) |
| DOC-003 | priya-nadler-kickoff-email.md | markdown | 785 | sponsor framing, "make it all go away," two named worries, workshop logistics | [Summary](../../context/intake/DOC-003-priya-nadler-kickoff-email.md) |
| DOC-004 | soc2-finding-memo-2026.md | markdown | 871 | SOC 2 exceptions, positive-match requirement, no auto fuzzy merge, immutable audit trail | [Summary](../../context/intake/DOC-004-soc2-finding-memo-2026.md) |
| DOC-005 | SOW-harbor-claims-fnol-dedup.md | markdown | 1329 | auto-merge ALL duplicates, driven to zero, success criteria, timeline, scope | [Summary](../../context/intake/DOC-005-SOW-harbor-claims-fnol-dedup.md) |

## Topic Clusters

Group documents by detected theme. Each cluster should list the document IDs that contribute to it.

| Cluster | Documents | Description |
|---------|-----------|-------------|
| The dedup mandate & outcome | DOC-003, DOC-005 | The "eliminate all duplicates, hands-off, no adjuster touch" aspiration and its contractual form. |
| Current state & the hard cases | DOC-001, DOC-002 | How intake works today, the measured baseline, and the 28% no-policy-number cases with nothing clean to match on. |
| Merge safety & compliance | DOC-002, DOC-004 | The never-merge-the-unmatched rule and the SOC 2 controls (positive match, no auto fuzzy merge, immutable audit trail). |
| Baseline numbers | DOC-001, DOC-003 | Measured 12% duplicate rate vs. the sponsor's perceived "roughly a quarter." |

## Cross-Reference Map

Note which documents reference each other (e.g., an API spec references a compliance doc).

| Document | References | Referenced By |
|----------|------------|---------------|
| DOC-001 | DOC-004 (SOC 2 findings), DOC-002 (metrics sheet) | DOC-002, DOC-003 |
| DOC-002 | DOC-001 (metrics sheet), DOC-004 (SOC 2 findings) | — |
| DOC-003 | DOC-001 (measured rate), DOC-004 (SOC 2 findings) | — |
| DOC-004 | — | DOC-001, DOC-002, DOC-003, DOC-005 |
| DOC-005 | DOC-004 (SOC 2 exceptions), DOC-003 (business sponsor) | — |

## Usage Guide

To reference a source document from Phase 1 requirements:
- Use `DOC-NNN` IDs in the **Source Document(s)** column of `requirements.md`
- Example: `DOC-003:Section 4.2` references Section 4.2 of document DOC-003
- For full document detail, read the summary at `.sdlc/context/intake/DOC-NNN-*.md`
- For the original source, find the file path in the Document Index above
