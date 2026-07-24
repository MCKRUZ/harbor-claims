# Workshop Brief — Harbor Mutual Outcome Workshop
<!-- HARD RULES:
     1. The brief proper (everything above the appendices) fits on ONE PAGE. If an attendee
        can't read it in five minutes, it won't be read. Cut until it fits.
     2. Questions only. The brief never proposes outcomes, metrics, or solutions. Corpus
        framings appear only as attributed claims: "DOC-003 frames this as X — is that right?"
     3. Every claim carries a DOC-NNN reference. No orphan facts.
     4. This is a CURATED artifact: the discovery-analyst supplies candidates; the Pod Lead
        chooses what makes the page. Generate-and-send is the failure mode. -->

**When/where:** Tue Apr 15, 2026, 9:30–11:00am · Harbor Mutual HQ + video · **Runs:** 90 min
**Attendees:** Priya Nadler (Claims Operations Manager, sponsor/PO) · Dana Ruiz (Senior Adjuster) · Tomás Ellery (FNOL intake rep)
**Facilitator:** Maya Chen (Pod Lead) · **Pre-reading:** this page only

## What we read

5 documents provided by your team (full registry in Appendix C). The load-bearing ones: the SOW mandate to auto-merge every duplicate to zero (DOC-005); the current-state floor process and its never-merge-the-unmatched rule (DOC-002); the two open SOC 2 merge exceptions (DOC-004); the measured Q1 metrics baseline (DOC-001); and the sponsor kickoff framing (DOC-003).

## What the documents say

- FNOL volume is ~3,200/mo across phone, web portal, and independent agents; the **measured** duplicate rate is 12% (DOC-001).
- ~28% of FNOLs arrive with **no policy number** at intake, mostly phone and agent — "nothing clean to automatically match on" (DOC-001; DOC-002).
- Manual reconciliation costs ~141 adjuster-hours/mo, ~90 min per adjuster each morning (DOC-001; DOC-002).
- The SOW's target end-state is that "no duplicate ever reaches an adjuster" and reconciliation is "driven to zero," "eliminated, not flagged" (DOC-005).
- A prior wrong merge combined two different policyholders' losses and remains an open SOC 2 High finding; automatic fuzzy merges are prohibited without explicit human confirmation of identity (DOC-004).

## Where the documents disagree

<!-- The top contradictions by severity — each ends in its resolving question. Detail in Appendix B. -->

1. DOC-005 says auto-merge ALL duplicates so none reaches an adjuster; DOC-002 and DOC-004 say never merge a pair you cannot positively match, and ~28% of FNOLs have no policy number to match on (DOC-001). **For those no-policy-number FNOLs, does the system auto-merge on best-guess signals, or flag for adjuster review? "Zero duplicates" and "never merge the unmatched" cannot both hold.** (CON-01)
2. DOC-003 puts duplicates at "roughly a quarter" (gut feel); DOC-001 measures 12%. **Which figure anchors the success baseline?** (CON-02)

## What nobody has written down

<!-- Workshop-routed questions only; pre-workshop questions were already emailed. Full list in Appendix A. -->

- **Problem:** Is detection required synchronously at intake, or is a batch pass (replacing the morning reconcile) acceptable? (Q-02)
- **Outcomes:** For pairs the system cannot positively match, what is the desired end-state — a review queue, an automated hold, or left separate as today? (Q-04) · When duplicates merge, what happens to the second claim number, and is it visible downstream? (Q-03)
- **Success metric:** Which single metric defines success, and from which source system? (Q-05) · Is the target for incorrect merges literally zero — and does that rule out auto-merge without a hard identifier? (Q-07)
- **Constraints:** What exactly counts as a "positive, verifiable match" when there is no policy number? (Q-08) · Is there a time window beyond which a later report is a new loss, not a duplicate? (Q-09)
- **Product ownership:** Who is the named PO, at what committed weekly hours? (Q-12)

## Decisions we need from the room

<!-- The must-leave-with list. If the workshop produces only these, it succeeded. -->

1. The safety posture for no-policy-number FNOLs — auto-merge on best-guess signals vs. flag for adjuster review (resolves CON-01)
2. The one success metric — and the named system it is read from, with its agreed baseline (resolves CON-02)
3. The named product-owner commitment: a named PO at agreed hours, or proxy mode

## Agenda

| Block | Time | Output |
|-------|------|--------|
| The problem, in your words | 45 min | Problem narrative, current state, who hurts and how much |
| The three outcomes | 45 min | Business, software, capability — one sentence each |
| The one metric | 30 min | The metric, its baseline (or the admission nobody knows it), its source system |
| Constraints | 30 min | What's fixed, what's negotiable |
| Product ownership | 20 min | Named PO with hours, or proxy mode acknowledged |
| Tooling status | 10 min | Procurement status, who unblocks it, fallback date |

---

## Appendix A: Full question list

See [`question-list.md`](./question-list.md) — 15 questions (8 workshop, 5 pre-workshop, 2 interview).

## Appendix B: Contradiction detail

See [`contradiction-list.md`](./contradiction-list.md) — CON-01 (blocks-outcome), CON-02 (minor).

## Appendix C: Document registry

See [`document-registry.md`](./document-registry.md) — full 5-document index, topic clusters, and cross-reference map.
