# Problem Statement — Harbor Claims (FNOL Intake)

**Client:** Harbor Mutual (profile `harbor-mutual`)
**Engagement phase:** Discovery (Phase 0)
**Date:** 2026-04-03
**Author:** Harbor Claims delivery pod — Maya Chen (Pod Lead)
**Sponsor:** Priya Nadler, Claims Operations Manager, Harbor Mutual

## Executive Summary
The same insurance loss is being reported to Harbor Mutual more than once — across phone, web, and the agent portal, and again when policyholders call back — and each report currently opens a new claim. Roughly 12% of the ~3,200 First Notice of Loss (FNOL) reports Harbor Mutual takes each month are duplicates of a loss already on file, costing adjusters about 141 hours a month to reconcile, handing conflicting claim numbers to policyholders, and producing duplicate claim records that drew two exceptions in Harbor Mutual's most recent SOC 2 audit. This document defines the problem and its root cause; it does not propose a solution.

## Problem Definition (Observable Symptoms)
These are the things people at Harbor Mutual actually experience today. None of them is an inferred cause.

- **Two claim numbers for one accident.** A policyholder reports a fender-bender by phone Monday, then files the same loss on the web portal Tuesday "to attach photos." Two claims open. The policyholder later receives two different claim numbers in two different letters.
- **Call-backs spawn claims.** A policyholder calls back to add a detail ("I forgot the other driver's name"). The call-center agent, not finding the earlier claim quickly, opens a fresh one.
- **Agent-plus-policyholder double entry.** An independent agent files an FNOL on a client's behalf the same afternoon the client already reported it directly. Both become claims.
- **Adjusters reconcile by hand.** Adjusters spend their mornings comparing near-identical claims, deciding which is the "real" one, manually closing the others, and re-keying any details that only landed on the duplicate.
- **Early reports have no policy number.** About 28% of FNOLs arrive before anyone has looked up the policy — a bystander reports a commercial-vehicle accident, or a caller does not have their policy number handy. These reports cannot be matched on policy at all, which is exactly when a careless match is most dangerous.
- **The audit trail is muddied.** When a duplicate is closed by hand, the record of *why* it was closed is inconsistent. Harbor Mutual's Q4 2025 SOC 2 assessment logged two exceptions tied to duplicate/merged claim records lacking a clear, uniform decision trail.

## Stakeholder Personas

| Persona | Role | Specific Pain Points | Goals |
| --- | --- | --- | --- |
| **Priya Nadler** | Claims Operations Manager, Harbor Mutual (Sponsor / Client PO) | Owns the duplicate-rate metric that leadership sees; fields the SOC 2 auditor's questions about claim-record integrity; hears the escalations when a policyholder gets two claim numbers. | Cut the duplicate rate to industry norm, get a clean audit trail she can hand an auditor, stop the policyholder complaints. |
| **Dana Ruiz** | Senior Claims Adjuster, Harbor Mutual | Loses roughly the first 60–90 minutes of each day reconciling duplicate claims; re-keys detail that only exists on the duplicate; occasionally works a claim that turns out to be a duplicate of one a colleague already advanced. | Start the day on real adjusting work, trust that one accident is one claim, never lose a detail that came in on a "duplicate." |
| **Tomás Ellery** | Call-Center Intake Agent, Harbor Mutual | Cannot tell during a call whether this loss is already on file; opening a duplicate is faster than searching, so duplicates accumulate; blamed later for the double claim. | See instantly whether a loss is already reported and get back the existing claim number to read to the caller. |
| **A policyholder (e.g. "Sam Okafor")** | Insured party reporting a loss | Receives conflicting claim numbers; retells the whole story on a call-back because the second agent has no thread; unsure which number is "real" when following up. | Report the loss once, get one claim number, and have any later contact attach to it. |
| **Independent Agent (Harbor's agent channel)** | Files FNOLs on clients' behalf via the agent portal | Files in good faith not knowing the client already reported directly; later has to explain the duplicate to the client. | File on a client's behalf without risking a duplicate, and learn immediately if the loss is already open. |
| **Maya Chen** | Pod Lead / engagement owner (delivery pod) | Accountable for delivering a dedup rule that is provably safe — a wrong merge of two real losses is a far worse outcome than a missed duplicate. | Ship an intake service that is idempotent on true duplicates and mathematically incapable of merging two distinct losses. |
| **SOC 2 Auditor** | External assessor (Harbor Mutual's audit) | Found duplicate/merged claim records with inconsistent decision trails in the last cycle. | See a uniform, queryable record of every intake and every match decision. |

## Current State Analysis

### Current-state intake flow
```
                        A LOSS OCCURS
                             |
        +--------------------+--------------------+
        |                    |                    |
   [ PHONE ]            [ WEB PORTAL ]      [ AGENT PORTAL ]
   ~55% / 1,760        ~30% / 960          ~15% / 480   (FNOLs per month)
        |                    |                    |
        v                    v                    v
   Agent keys FNOL     Policyholder        Agent keys FNOL
   into desktop        self-service form   on client's behalf
        |                    |                    |
        +--------------------+--------------------+
                             |
                             v
                 +-----------------------+
                 |  CREATE NEW CLAIM     |   <-- every report creates a
                 |  (always)             |       claim; no "seen this loss?"
                 +-----------------------+       check exists
                             |
                             v
                 +-----------------------+
                 |  New claim number     |
                 |  issued & mailed      |
                 +-----------------------+
                             |
                             v
                 +-----------------------+        ~12% of claims (~384/mo)
                 |  ADJUSTER QUEUE       |        are duplicates of a loss
                 +-----------------------+        already in this queue
                             |
                             v
                 +-----------------------+
                 |  Adjuster spots the   |   <-- manual, inconsistent,
                 |  duplicate BY HAND,   |       ~22 min each, ~141 hrs/mo,
                 |  closes the extras,   |       decision trail varies by
                 |  re-keys lost detail  |       adjuster (SOC 2 finding)
                 +-----------------------+
```

### Current metrics vs. benchmarks

| Metric | Current state (Harbor Mutual) | Benchmark / context |
| --- | --- | --- |
| FNOL volume | ~3,200 / month | Steady; ~5% seasonal swing |
| Duplicate FNOL rate | ~12% (~384 / month) | Carrier benchmark for de-duplicated intake is 4–6%; Harbor runs ~2x |
| Reports with no policy number at intake | ~28% (~896 / month) | The population where policy-keyed matching is impossible |
| Adjuster reconciliation time | ~22 min / duplicate → ~141 hrs / month | Time not spent adjusting real claims |
| Fully-loaded reconciliation cost | ~$6,500 / month (~$78K / year) | At a ~$46/hr fully-loaded adjuster rate |
| Policyholders issued a conflicting claim number | ~210 / month | Direct driver of complaint volume |
| SOC 2 exceptions tied to claim-record integrity | 2 (Q4 2025 assessment) | Target for next cycle is zero |

## Root Cause Analysis (Five Whys)

1. **Why do adjusters lose ~141 hours a month reconciling claims?**
   Because roughly 384 duplicate claims land in the adjuster queue every month.

2. **Why are there ~384 duplicate claims a month?**
   Because every FNOL report creates a new claim — there is no check for whether the same loss is already on file before a claim is opened.

3. **Why is there no "same loss already on file?" check at intake?**
   Because intake is spread across three independent channels (phone, web, agent portal) that each write directly to the claim store, with no shared step that asks "have we seen this loss before?"

4. **Why can't the channels just match on policy number to catch duplicates?**
   Because about 28% of FNOLs arrive with no policy number yet, so a policy-keyed check would miss those entirely — and worse, a naive match on the thin data that *is* present (name, date, location) risks merging two genuinely different losses, which is a far more damaging error than a missed duplicate.

5. **Why does the organization tolerate opening a claim per report despite the cost?**
   Because the safe alternative — a matching rule that recognizes a repeat report of the same loss while provably never merging two distinct losses (including the hard no-policy-number case) — has never been built. In its absence, "always create, reconcile later" is the only option anyone trusts.

**Root cause:** Harbor Mutual has no shared, safe intake step that decides *before a claim is created* whether a report describes a loss already on file — and the decision is hard precisely because early reports often lack a policy number, making both silent over-merging and silent duplication unacceptable defaults.

## What Solved Looks Like (per stakeholder)
- **Priya Nadler:** The monthly duplicate rate sits at or below industry norm, the next SOC 2 cycle logs zero claim-integrity exceptions, and policyholder complaints about conflicting claim numbers fall off.
- **Dana Ruiz (adjuster):** One accident equals one claim in her queue. She no longer opens her day reconciling; when a repeat report comes in, its details attach to the existing claim rather than spawning a new one.
- **Tomás Ellery (intake agent):** When he takes a report that is already on file, the service hands back the original claim number so he can read it to the caller — no duplicate created, no blame later.
- **Policyholder / Independent Agent:** Reporting the same loss a second time — by any channel — returns the same claim number instead of a new one; two different accidents always get two different numbers.
- **Maya Chen / delivery pod:** The matching rule is demonstrably idempotent on true duplicates and provably incapable of merging two reports that both lack a policy number, verified by tests on the window boundary and the no-policy path.
- **SOC 2 Auditor:** Every intake and every match decision leaves a uniform, queryable trace of what was decided and on what evidence.
