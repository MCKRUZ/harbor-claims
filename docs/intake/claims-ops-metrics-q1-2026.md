# Claims Operations — FNOL & Reconciliation Metrics

**Reporting period:** Q1 2026 (Jan–Mar), monthly averages unless noted
**Source:** Claims system of record data pull + Ops timekeeping
**Pulled:** April 8, 2026
**Owner:** Claims Operations (data pull by Ops analyst)

> All figures are measured from the claims system and Ops timekeeping. Where a number is a monthly
> average across Q1 2026 it is labeled "avg/mo".

---

## 1. FNOL volume & duplicate rate

| Metric | Value | Notes |
|---|---|---|
| FNOL reports received | **~3,200 / mo** | avg/mo across Q1 2026 |
| Measured duplicate rate | **12%** | duplicates of a loss already on file, per claims system |
| Duplicate claim files (derived) | ~384 / mo | 12% of 3,200 |
| FNOLs with **no policy number** at intake | **28%** | ~896 / mo |

Note on the duplicate rate: 12% is the **measured** figure — claims the system or a reconcile pass
confirmed were duplicates of an existing loss. This is lower than the perception among some staff,
who feel it runs higher. Measured is measured; we report the 12%.

## 2. Channel breakdown

| Channel | Share of FNOL volume | Approx. volume/mo | Policy # missing at intake* |
|---|---|---|---|
| Phone (call center) | 48% | ~1,536 | High |
| Web self-service portal | 34% | ~1,088 | Low |
| Independent agents | 18% | ~576 | High |
| **Total** | **100%** | **~3,200** | **28% overall** |

\* Phone and agent intakes are where most of the missing-policy-number cases originate. The web
portal generally captures a policy number because the policyholder is logged in, but it is also the
channel most likely to generate a *second* report (photo uploads following a phone call).

## 3. Reconciliation effort

| Metric | Value | Notes |
|---|---|---|
| Adjuster time on manual reconciliation | **141 hours / mo** | across the adjusting team |
| Per-adjuster morning reconcile | **~90 min / day** | before adjusting work begins |
| Duplicates caught during reconcile | majority, not all | some surface later via customer contact |
| Duplicates missed until later | remainder | discovered downstream; costlier to clean up |

## 4. SOC 2 exceptions (last audit cycle)

Two (2) exceptions raised in the most recent SOC 2 cycle, both in the claims-merge area. Summarized
here for reference; full detail in the compliance finding memo.

| Finding ID | Short description | Severity |
|---|---|---|
| **HM-SOC2-2025-03** | Incorrect claim merge — two different policyholders' losses combined into one claim file | High |
| **HM-SOC2-2025-07** | Incomplete audit trail on claim merge/unmerge actions | Medium |

## 5. Data-quality observations (for the vendor)

- Loss date, policyholder name, and loss address are present on nearly all FNOLs, but **quality
  varies** — names entered as nicknames vs. legal names, addresses mis-keyed over the phone.
- Policy number, when present, is the single most reliable match key. It is absent 28% of the time.
- No standardized "duplicate flag" field exists today; duplicates are identified through the manual
  reconcile process, not a system field.

---

*Figures are Q1 2026 monthly averages from the claims system of record and Ops timekeeping. Prepared
by Claims Operations for the Harbor Claims engagement.*
