# STATEMENT OF WORK / REQUEST FOR PROPOSAL

**Harbor Mutual Insurance Company**
**Claims Technology & Operations**

| | |
|---|---|
| **Document Title** | FNOL Duplicate Claim Detection & Auto-Merge Initiative |
| **Project Codename** | Harbor Claims |
| **SOW / RFP No.** | HM-CLM-2026-0417 |
| **Date Issued** | April 6, 2026 |
| **Prepared By** | Harbor Mutual Procurement, on behalf of Claims Operations |
| **Business Sponsor** | Priya Nadler, Manager, Claims Operations |
| **Classification** | Confidential — Vendor Distribution Only |
| **Response Requested By** | April 24, 2026 |

---

## 1. Background & Purpose

Harbor Mutual is a mid-size property & casualty insurer. Our Claims Operations division receives
approximately **3,200 First-Notice-of-Loss (FNOL) reports per month** across three intake channels
(telephone call center, web self-service portal, and independent agents).

A recurring and costly operational problem has been identified: **when a single policyholder reports
the same loss through more than one channel or on more than one occasion, our claims system opens a
new, separate claim file for each report.** A common example — a policyholder telephones the call
center on a Monday to report a loss, then logs into the web portal on Tuesday to upload photographs
of the damage. Rather than attaching to the existing claim, the second interaction generates a
brand-new claim. The result is two (or more) claim files describing one underlying loss event.

These duplicate files must currently be identified and reconciled **by hand** by our adjusting staff.
This is slow, error-prone, and does not scale. Harbor Mutual is seeking a delivery partner to design,
build, and deploy an automated capability to eliminate this problem.

## 2. Problem Statement (Business Framing)

- Duplicate claim files are being created at an operationally significant rate.
- Adjusters are spending measurable, recurring hours each month manually finding and reconciling
  these duplicates instead of adjusting claims.
- Duplicate files degrade our reporting accuracy, inflate open-claim counts, and create a poor
  policyholder experience (the customer believes they filed once; we show two claims).
- The manual reconciliation process is a control weakness. Our most recent SOC 2 audit cycle raised
  **two (2) exceptions** touching the claims-merge process (see Section 8).

## 3. Objectives

The engagement shall deliver a system that achieves the following objectives:

1. **Automatically detect duplicate FNOL reports** at or near the point of intake, across all three
   channels.
2. **Automatically detect and merge ALL duplicate claims so that no duplicate ever reaches an
   adjuster.** The target end-state is that duplicate reconciliation becomes a hands-off, automated
   function and the manual reconciliation workload is driven to zero. We want duplicates eliminated,
   not flagged for someone to look at later.
3. Preserve all policyholder-provided information from every report contributing to a merged claim
   (e.g., the photos uploaded on the second interaction must survive the merge).
4. Reduce adjuster time spent on reconciliation to a negligible level.
5. Improve the accuracy of open-claim reporting and management dashboards.

> **Primary success expectation, in our words:** *"A policyholder reports a loss once, twice, or five
> times, through any channel, and Harbor Mutual ends up with exactly one clean claim file — and no
> adjuster had to touch it to make that happen."*

## 4. Scope

**In scope:**
- All three FNOL intake channels: call center (phone), web self-service portal, independent agents.
- Detection logic for identifying that two or more reports describe the same underlying loss.
- Automated merge/consolidation of duplicate claim files.
- Retention and consolidation of attachments, notes, and policyholder-supplied data.
- Integration with the existing claims system of record.
- Operational dashboards/reporting on duplicates detected and merged.

**Out of scope (for v1):**
- Fraud detection (a different problem; do not conflate with duplicate detection).
- Changes to the underlying policy administration system.
- Re-platforming of the claims system.

## 5. Indicative Timeline

| Milestone | Target |
|---|---|
| Vendor selection & kickoff | Mid-April 2026 |
| Discovery / requirements | Late April – May 2026 |
| Design sign-off | June 2026 |
| **v1 production target** | **End of Q3 2026** |

We consider the v1 production target aggressive but achievable and would like a partner who shares
that urgency. The manual burden is real and ongoing.

## 6. Success Criteria (Client Expectations)

- Duplicate reconciliation is automated end-to-end.
- Adjuster hours spent on manual reconciliation approach zero.
- No duplicate claim reaches an adjuster's queue.
- The solution operates within Harbor Mutual's compliance and audit obligations (see Section 8).

## 7. Assumptions & Constraints

- Harbor Mutual will provide access to anonymized/representative claims data, subject-matter experts,
  and channel documentation during discovery.
- The solution must operate within our existing data-residency and regulatory obligations. Claims
  data is regulated.
- Harbor Mutual is a SOC 2 organization. Any system that modifies claim files (including merging
  them) is in scope for our controls and audit program.

## 8. Compliance Note

Harbor Mutual maintains SOC 2 compliance. Claims data is regulated data. The most recent audit cycle
produced **two (2) exceptions** relating to the claims-merge area. The delivery partner is expected to
be familiar with, and design around, the controls and audit-trail expectations these exceptions
imply. The compliance team will provide the finding memo under NDA to the selected vendor. We regard
audit-trail completeness on any claim modification as non-negotiable.

## 9. Budget & Resourcing

Budget is provisioned for a single v1 delivery engagement of one to two calendar quarters with a
small dedicated delivery pod. Harbor Mutual will assign a business sponsor (Priya Nadler), a senior
adjuster subject-matter expert (Dana Ruiz), and access to call-center intake staff for workshops.
Detailed commercial terms to be negotiated with the selected vendor. Respondents should include a
rough order-of-magnitude estimate and proposed team composition in their response.

## 10. Response Instructions

Interested vendors should respond by **April 24, 2026** with a proposed approach, indicative timeline,
team composition, and rough order-of-magnitude cost. Direct questions to Harbor Mutual Procurement
with a copy to the business sponsor.

---

*Harbor Mutual Insurance Company — Confidential. This document is provided for the purpose of
soliciting a delivery proposal and may not be redistributed.*
