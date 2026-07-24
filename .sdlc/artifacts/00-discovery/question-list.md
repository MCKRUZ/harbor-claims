# Question List
<!-- Produced by the discovery-analyst agent (Phase 0, Step 0d). What the corpus does NOT
     answer: gaps, ambiguities, unstated assumptions, dodged decisions. Questions only —
     no proposed answers, no draft outcomes. Q-NN IDs persist into phase1-handoff.md open
     questions; do not renumber after the brief is published. -->

Generated: 2026-04-14
Corpus: 5 documents (see `document-registry.md`)
Status: draft

## Routing Summary

| Route | Count |
|-------|-------|
| workshop (only the room can answer) | 8 |
| pre-workshop (answerable by email before day 3) | 5 |
| interview (better asked 1:1 on day 5) | 2 |

## Questions

<!-- Repeat this block per question, grouped under the agenda-block headings below.
     Route cheap questions OUT of the workshop: a question one email can answer does not
     belong in a room of senior stakeholders. -->

### Block: Problem

#### Q-01: For a no-policy-number FNOL, is there a provisional / pending-match claim state today, or does every report immediately become a full active claim an adjuster can work?
- **Why it matters:** DOC-002 says these reports "open the claim and chase the policy match later," but not whether adjusting proceeds meanwhile. Whether a held/provisional state exists changes where dedup can safely intervene before any adjuster touches the file.
- **Source:** DOC-002:Section "Why we can't just match on policy number" (states a claim opens; silent on its lifecycle state)
- **Likely answerer:** Tomás (intake) / Dana
- **Route:** pre-workshop
- **Answer:** open

#### Q-02: Is duplicate detection required synchronously at the point of intake, or is a batch pass (e.g. overnight, replacing the morning reconcile) acceptable?
- **Why it matters:** DOC-005 says "at or near the point of intake," which spans two very different architectures (real-time intake hook vs. scheduled batch). It shapes the whole build and cannot be inferred from the corpus.
- **Source:** DOC-005:Section 3 (Objective 1) — "at or near the point of intake" is ambiguous
- **Likely answerer:** Priya / Dana
- **Route:** workshop
- **Answer:** open

### Block: Outcomes

#### Q-03: When two reports are confirmed duplicates and merged, what happens to the second claim number — retired, retained as a cross-reference — and is it visible to the policyholder and to downstream reporting?
- **Why it matters:** DOC-005 requires all policyholder data to survive a merge but is silent on claim-ID semantics. The answer affects reporting accuracy (an SOW objective), customer-facing claim numbers, and the audit trail DOC-004 demands.
- **Source:** gap — no document addresses post-merge claim-ID handling
- **Likely answerer:** Dana / Priya
- **Route:** workshop
- **Answer:** open

#### Q-04: For pairs the system cannot positively match, what is the desired end-state — a review queue an adjuster works, an automated hold, or left as separate live claims exactly as today?
- **Why it matters:** This is the operational shape of CON-01. DOC-005 wants nothing left "flagged for someone to look at later"; DOC-002 leaves the unmatched separate and flags them. The room must choose the target behaviour for this set before success can be defined.
- **Source:** DOC-005:Section 3 vs. DOC-002:Section "The morning reconcile" (see CON-01)
- **Likely answerer:** Priya / Dana
- **Route:** workshop
- **Answer:** open

### Block: Success Metric

#### Q-05: Which single metric defines success — adjuster reconciliation hours (DOC-001: 141 hrs/mo), the share of duplicates that reach an adjuster, or open-claim reporting accuracy — and which source system is it read from?
- **Why it matters:** DOC-005 §6 lists several success criteria at once. Phase 1 needs exactly one primary metric with a named source system, or the engagement has no unambiguous definition of done.
- **Source:** DOC-005:Section 6 (Success Criteria) lists multiple; none is designated primary
- **Likely answerer:** Priya
- **Route:** workshop
- **Answer:** open

#### Q-06: Which duplicate-rate figure anchors the baseline — the measured 12% (DOC-001) or the perceived ~25% (DOC-003)?
- **Why it matters:** The reduction target is set against this baseline; a target against 25% and one against 12% are different commitments. DOC-003 already defers to the data, so one email likely settles it.
- **Source:** DOC-001:Section 1 vs. DOC-003 (see CON-02)
- **Likely answerer:** Priya / Claims Ops
- **Route:** pre-workshop
- **Answer:** open

#### Q-07: Is the target for incorrect merges literally zero (DOC-004), and if so, does that make any auto-merge without a hard identifier unacceptable by definition?
- **Why it matters:** DOC-004 calls zero incorrect merges non-negotiable. If taken literally, it may foreclose auto-merging the no-policy-number set entirely — directly constraining the CON-01 decision and the safety posture.
- **Source:** DOC-004:Section "Note to the delivery partner" vs. DOC-005:Section 3
- **Likely answerer:** Priya + Compliance
- **Route:** workshop
- **Answer:** open

### Block: Constraints

#### Q-08: What exactly counts as a "positive, verifiable match" / "rock-solid identity match" when there is no policy number — which fields, at what confidence, and confirmed by whom?
- **Why it matters:** DOC-002 and DOC-004 both hinge on this term but neither defines the evidence bar below a policy number. Detection logic and the human-confirmation step can't be designed until the bar is concrete.
- **Source:** DOC-002:Section "The standing rule" / DOC-004:HM-SOC2-2025-03 (term used, never defined)
- **Likely answerer:** Dana / Compliance
- **Route:** workshop
- **Answer:** open

#### Q-09: Is there a time window beyond which a later report is treated as a new loss rather than a duplicate of an earlier one (same policyholder/address, weeks apart)?
- **Why it matters:** No document states a dedup time bound. Without one, detection either over-merges distinct losses or misses legitimate late duplicates. It sets a core parameter of the matching logic.
- **Source:** gap — no document specifies a duplicate time window
- **Likely answerer:** Dana
- **Route:** workshop
- **Answer:** open

#### Q-10: What is the claims-data retention period, and what audit-record queryability is required? DOC-004 references "our claims-data retention policy" but the policy itself is not in the corpus.
- **Why it matters:** DOC-004 requires audit records "retained per our claims-data retention policy and be queryable for audit sampling," but gives no durations or query interface. These are hard, factual inputs to the audit-trail design — retrievable by email.
- **Source:** DOC-004:HM-SOC2-2025-07 (references a policy not provided)
- **Likely answerer:** Compliance / Priya
- **Route:** pre-workshop
- **Answer:** open

#### Q-11: Does the existing claims system of record support merge and full-fidelity unmerge/reversal, or must the new system store pre-merge snapshots itself to satisfy DOC-004's reversibility control?
- **Why it matters:** DOC-004 requires every merge be reversible with the pre-merge state reconstructable. Whether that capability exists in the system of record or must be built determines a large slice of scope. Best explored 1:1 with the system owner.
- **Source:** DOC-004:HM-SOC2-2025-07 + DOC-005:Section 4 (integration in scope; capability unspecified)
- **Likely answerer:** Priya + claims-system owner / IT
- **Route:** interview
- **Answer:** open

### Block: Product Ownership

#### Q-12: Who is the named product owner for Harbor Claims, and at what committed weekly hours? DOC-005 names a sponsor (Priya) and an SME (Dana) but no PO.
- **Why it matters:** Phase 1 needs a decision-making PO. Absent a named owner at agreed hours, requirements will stall on unavailable sign-off. This is a commitment the room must leave with.
- **Source:** DOC-005:Section 9 (Budget & Resourcing) — names sponsor and SME, no PO
- **Likely answerer:** Priya
- **Route:** workshop
- **Answer:** open

### Block: Tooling & Access

#### Q-13: What claims data will be available for the v1 build and evaluation — format, volume, PII/anonymization, when — and does it include labeled confirmed-duplicate / not-duplicate examples to test detection against?
- **Why it matters:** DOC-005 §7 promises "anonymized/representative claims data" but gives no specifics. Without labeled examples the detection logic can't be evaluated. Fact-find by email so the data pipeline isn't the critical path.
- **Source:** DOC-005:Section 7 (Assumptions & Constraints) — promised but unspecified
- **Likely answerer:** Priya / Claims Ops / IT
- **Route:** pre-workshop
- **Answer:** open

#### Q-14: How does the system integrate with the claims system of record — what API/interface is available, and can it write merges back, or only read and recommend?
- **Why it matters:** DOC-005 puts integration in scope with no interface detail. Read-only vs. write-back changes both architecture and the CON-01 posture (a read-only system cannot auto-merge). A technical 1:1 with the system owner.
- **Source:** DOC-005:Section 4 (Scope) — integration named, no interface detail
- **Likely answerer:** claims-system owner / IT
- **Route:** interview
- **Answer:** open

### Block: Other

#### Q-15: DOC-005 excludes fraud from v1 — confirm that a duplicate which looks like potential fraud is routed out of this system rather than auto-merged.
- **Why it matters:** Duplicate patterns can overlap with fraud signals. If a suspected-fraud duplicate must divert instead of merge, that is a branch in the flow; confirming the boundary keeps scope clean. A quick scope confirmation.
- **Source:** DOC-005:Section 4 (Out of scope for v1) — boundary stated, handoff behaviour unstated
- **Likely answerer:** Priya / Dana
- **Route:** pre-workshop
- **Answer:** open

## Answer Log

<!-- Filled during/after the workshop and interviews. Unanswered questions at Phase 0 exit
     carry into phase1-handoff.md open questions under the SAME Q-NN IDs, each with an owner. -->

| ID | Answered by | Answer | Date |
|----|-------------|--------|------|
| Q-01 | open | open | open |
| Q-02 | open | open | open |
| Q-03 | open | open | open |
| Q-04 | open | open | open |
| Q-05 | open | open | open |
| Q-06 | open | open | open |
| Q-07 | open | open | open |
| Q-08 | open | open | open |
| Q-09 | open | open | open |
| Q-10 | open | open | open |
| Q-11 | open | open | open |
| Q-12 | open | open | open |
| Q-13 | open | open | open |
| Q-14 | open | open | open |
| Q-15 | open | open | open |
