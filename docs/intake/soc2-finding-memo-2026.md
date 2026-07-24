## INTERNAL MEMORANDUM — COMPLIANCE & INTERNAL AUDIT

**HARBOR MUTUAL INSURANCE COMPANY**
**Confidential — Internal Distribution / Vendor under NDA**

| | |
|---|---|
| **To** | Priya Nadler, Manager, Claims Operations |
| **From** | Internal Audit & Compliance, Harbor Mutual |
| **Date** | April 3, 2026 |
| **Re** | SOC 2 exceptions carried from most recent audit cycle — claims-merge controls |
| **Cycle** | SOC 2 Type II, prior audit period |

---

### Purpose

This memo restates the two (2) exceptions from our most recent SOC 2 audit cycle that touch the
claims-merge process, so that they are available to the Claims Operations team and to any delivery
partner engaged on the Harbor Claims (FNOL de-duplication) initiative. Both exceptions remain open
pending remediation. Any new system that merges or consolidates claim files **inherits these control
expectations** and must be designed with them in mind.

---

### Finding HM-SOC2-2025-03 — Incorrect claim merge combined two policyholders' losses

**Control area:** Processing integrity / confidentiality of claims data
**Severity:** **HIGH**
**Status:** Open — remediation requested

**Description.** During the audit period, an incident was identified in which two claim files
belonging to **two different policyholders** were merged into a single claim file. The two losses
shared superficially similar attributes (loss date and a similar street name) but were **not** the
same customer and **not** the same loss. The merge was performed during manual reconciliation without
a positive policy-number match confirming the two files belonged to the same insured.

**Impact.** One policyholder's loss information became visible on another policyholder's claim file.
This is a confidentiality breach of regulated claims data and required manual unwind, customer
notification, and remediation. Auditors classified this as a high-severity processing-integrity and
confidentiality exception.

**Root observation (auditor).** No system control prevented a merge in the absence of a confirmed
identity match. The reconciliation process relied entirely on adjuster judgment, and under time
pressure a similar-but-not-identical pair was merged.

**Remediation requested.**
1. Enforce that no two claim files may be merged without a **positive, verifiable match** confirming
   they belong to the same policyholder and the same loss event.
2. Merges based on fuzzy/probable matches (name + address + date, absent a policy-number or
   equivalent hard identifier) must not proceed automatically and must not proceed at all without
   explicit human confirmation of identity.
3. Management directive already issued to adjusting staff: **never merge two losses that cannot be
   positively matched to the same policyholder.** Any automated system must uphold — not relax — this
   rule.

---

### Finding HM-SOC2-2025-07 — Incomplete audit trail on merge/unmerge actions

**Control area:** Change management / auditability of claim records
**Severity:** **MEDIUM**
**Status:** Open — remediation requested

**Description.** For claim files that were merged (or subsequently unmerged) during the audit period,
the system record did not consistently capture a complete, tamper-evident audit trail: *who*
performed the merge, *when*, *which source files* were combined, and *on what basis* the match was
determined. In several sampled cases the auditors could not reconstruct the pre-merge state or
determine the justification for the merge from the record alone.

**Impact.** Without a complete audit trail, incorrect merges (see HM-SOC2-2025-03) cannot be reliably
detected, investigated, or reversed, and the organization cannot demonstrate control effectiveness to
auditors.

**Remediation requested.**
1. Every merge and unmerge action must write a complete, immutable audit record: actor, timestamp,
   source claim identifiers, resulting claim identifier, and the match basis/evidence relied upon.
2. Pre-merge state must be reconstructable (i.e., a merge must be reversible with full fidelity).
3. Audit records must be retained per our claims-data retention policy and be queryable for audit
   sampling.

---

### Note to the delivery partner

These two findings are the reason two principles are **non-negotiable** for anything built under
Harbor Claims: (1) **zero incorrect merges** — a wrong merge is a worse outcome than a missed
duplicate; and (2) **a complete, immutable audit trail on every merge.** Please treat both as hard
constraints, not aspirations. Compliance will participate in design review.

*Internal Audit & Compliance — Harbor Mutual. Confidential.*
