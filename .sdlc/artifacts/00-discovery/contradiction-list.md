# Contradiction List
<!-- Produced by the discovery-analyst agent (Phase 0, Step 0d). Every entry needs TWO
     citations — a claim with one source is a question, not a contradiction; move it to
     question-list.md. Quote the conflicting passages so a human can judge without opening
     the sources. -->

Generated: 2026-04-14
Corpus: 5 documents (see `document-registry.md`)
Status: draft

## Summary

| Severity | Count |
|----------|-------|
| blocks-outcome | 1 |
| shapes-design | 0 |
| minor | 1 |

## Contradictions

<!-- Repeat this block per contradiction. Order by severity: blocks-outcome first. -->

### CON-01: "Merge every duplicate to zero" vs. "never merge what you can't positively match"

- **Type:** scope
- **Severity:** blocks-outcome
- **Source A — DOC-005:Section 3 (Objectives):** "Automatically detect and merge ALL duplicate claims so that no duplicate ever reaches an adjuster. The target end-state is that duplicate reconciliation becomes a hands-off, automated function and the manual reconciliation workload is driven to zero. We want duplicates eliminated, not flagged for someone to look at later."
- **Source B — DOC-002:Section "The standing rule":** "Adjusters never merge two losses they cannot positively match to the same policyholder. If we can't confirm it's the same person and the same loss — policy number, or a rock-solid identity match — the files stay separate. Full stop."
- **Why it matters:** DOC-004:HM-SOC2-2025-03 hardens Source B into a control — "Merges based on fuzzy/probable matches (name + address + date, absent a policy-number or equivalent hard identifier) must not proceed automatically and must not proceed at all without explicit human confirmation of identity." But DOC-001 and DOC-002 both put ~28% of FNOLs in intake with no policy number and "nothing clean to automatically match on." So the two mandates collide precisely on that 28%: you cannot both (a) auto-merge every duplicate to zero with no adjuster touch and (b) never auto-merge a pair you cannot positively match — and a wrong auto-merge is the exact SOC 2 incident (HM-SOC2-2025-03) the client is trying to design out. Success cannot be defined until the room picks which rule governs the unmatched-but-suspected set; this decides the whole safety posture of the system.
- **The question for the room:** For the ~28% of FNOLs with no policy number, does the system auto-merge on best-guess signals, or flag for adjuster review? "Zero duplicates reach an adjuster" and "never merge the unmatched" cannot both hold — which one gives?
- **Resolution:** open

### CON-02: Perceived duplicate rate ("roughly a quarter") vs. measured (12%)

- **Type:** fact
- **Severity:** minor
- **Source A — DOC-003 (sponsor kickoff email):** "Gut feel, roughly a quarter of what comes in is some kind of duplicate."
- **Source B — DOC-001:Section 1 (FNOL volume & duplicate rate):** "Measured duplicate rate | 12% | duplicates of a loss already on file, per claims system" — and the note: "12% is the measured figure ... This is lower than the perception among some staff, who feel it runs higher. Measured is measured; we report the 12%."
- **Why it matters:** The success metric's baseline (and therefore the reduction target the engagement is judged against) depends on which number anchors it. DOC-003 itself flags the gap ("I'll let the data be the data"), so this is likely quick to resolve — but it must be resolved explicitly, because a target set against 25% and one set against 12% are different commitments.
- **The question for the room:** Which duplicate-rate figure anchors the success baseline — the measured 12% (DOC-001) or the perceived ~25% (DOC-003) — and is the 12% the agreed starting point?
- **Resolution:** open

## Resolution Log

<!-- Filled during/after the workshop. Every blocks-outcome contradiction MUST be resolved
     (or explicitly accepted as a risk) before Phase 0 exit. -->

| ID | Resolved by | Answer | Date |
|----|-------------|--------|------|
| CON-01 | open | open | open |
| CON-02 | open | open | open |
