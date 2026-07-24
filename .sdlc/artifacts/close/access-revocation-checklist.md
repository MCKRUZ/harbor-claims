# Access Revocation Checklist — Harbor Claims (FNOL Intake Service)

**Phase:** Close & Transfer · **Date:** 2026-07-24
**Executed by:** Rob Feld (pod Setup Owner) · **Confirmed against the client audit trail by:** Renata Vance (Harbor Mutual Information Security)
**Transfer recipient (client):** Devin Okoro (Client Setup Owner) · **Reads with:** `../09-monitoring/close-handoff.md` §2, `final-handoff-report.md`

> The engagement ends with the pod **provably unable to touch the system** — the last deliverable of the
> security posture the engagement ran on, not an act of distrust. Every seat, token, repository
> permission, environment role, and vault access the pod ever held is transferred to the client or
> revoked, on this checklist, and each line is confirmed against the client's audit trail by their
> security. Production secrets the pod ever touched are rotated into values the pod cannot read, signed
> by client security. A line is **done** only when it is both removed/transferred **and** confirmed.
> Drafted in close week-one from the Phase 0/1 access checklist so this step was execution, not discovery.

---

## 1. Credential & access inventory — sourced from everything ever granted

Assembled from the Phase 0/1 access checklist, the CI secrets, the environment roles, and the vault
policies. Every item is either **Revoked** (removed) or **Transferred** (moved to a client identity and
pod access removed) — never left standing.

| # | Access / credential | Held by (pod) | Action | Recipient / new state | Removed on | Confirmed vs audit trail (Renata Vance) |
| --- | --- | --- | --- | --- | --- | --- |
| A1 | GitHub write seat on `harbor-mutual/harbor-claims` — Maya Chen | Pod | **Revoked** | Collaborator removed | 2026-07-24 | ✅ Org audit log entry `member_removed` verified |
| A2 | GitHub write seat — Rob Feld | Pod | **Revoked** | Collaborator removed (last, after executing this checklist) | 2026-07-24 | ✅ Verified |
| A3 | GitHub write seat — Wes Carter | Pod | **Revoked** | Collaborator removed | 2026-07-24 | ✅ Verified |
| A4 | CODEOWNERS owner handle `@MCKRUZ` (reference/placeholder) | Pod | **Transferred** | Swapped to `@harbor-mutual/claims-platform` (harness-audit F1) | 2026-07-24 | ✅ Commit + ruleset diff verified; code-owner rule resolves to client team |
| A5 | App Insights resource — dashboards + alert-rule read/edit | Pod | **Transferred** | Granted to Harbor Mutual Claims Platform (ops); pod role removed | 2026-07-24 | ✅ Azure activity log `RoleAssignment` add (client) + delete (pod) verified |
| A6 | Azure dev subscription — Contributor on the dev resource group (provisioned from `infra/`) | Pod | **Revoked** | Role assignment deleted | 2026-07-24 | ✅ Azure activity log `RoleAssignment delete` verified |
| A7 | `deploy-dev` pipeline / environment deploy authority (co-signed Rob Feld) | Pod | **Transferred** | Deploy authority to Devin Okoro; pod approver removed (harness-audit F4) | 2026-07-24 | ✅ Environment protection-rule change verified in repo settings audit |
| A8 | PagerDuty on-call / escalation (pointed at Maya Chen) | Pod | **Transferred** | Re-pointed to Harbor Mutual Claims Platform rotation; pod removed from schedule (harness-audit F2) | 2026-07-24 | ✅ PagerDuty schedule change log verified |
| A9 | GitHub org vault access — `HARBOR_DEV_CREDENTIAL` (client-owned vault, pod had read) | Pod | **Revoked** + rotated (see §2) | Vault policy for pod principals removed | 2026-07-24 | ✅ Vault access-policy delete verified |
| A10 | AI-gate token (grader / correctness gate token, held in the client vault) | Pod | **Revoked** + rotated (see §2) | Old token invalidated | 2026-07-24 | ✅ Vault secret-version change + old-version disable verified |
| A11 | GitHub Actions repo/environment secrets authored by the pod | Pod | Rotated by client | Re-issued by Devin Okoro; pod never held the new values | 2026-07-24 | ✅ Secret `updated_at` post-rotation verified |
| A12 | Claude Code harness seat / pod SSO into the engagement tooling | Pod | **Revoked** | Session access removed | 2026-07-24 | ✅ SSO de-provisioning entry verified |

**Every pod-held line is either Revoked or Transferred, and every line is confirmed.** No access remains
in a pod identity. A2 (Rob Feld's own seat) was revoked **last**, after every other line was executed
and confirmed, so the checklist could not orphan itself mid-run.

## 2. Secret rotation — pod-touched production secrets rotated to pod-unreadable values

Every secret the pod ever touched is rotated into a value the pod cannot read. Rotation is **rotate-first**
(the operator reflex confirmed in the close-handoff walkthrough): the new value is issued and wired
before the old one is disabled, so there is no outage window.

| Secret | Where it lives | Rotation | Pod can read the new value? | Signed by client security |
| --- | --- | --- | --- | --- |
| `HARBOR_DEV_CREDENTIAL` | Client-owned GitHub org vault | New value issued by Devin Okoro; old version disabled after the new one was live | **No** | Renata Vance — 2026-07-24 |
| AI-gate token (grader/correctness) | Client vault | Re-issued; consumed only by the CI gate identity; old token invalidated | **No** | Renata Vance — 2026-07-24 |
| Pod-authored GitHub Actions secrets (A11) | Repo/environment secrets | Re-issued by the client; pod never present for the new values | **No** | Renata Vance — 2026-07-24 |

Renata Vance confirmed the client can rotate `HARBOR_DEV_CREDENTIAL` independently — the rotate-first
procedure was walked live with the client on-call, not assumed from the document.

## 3. Knowledge-transfer confirmations (the long pole, per the close-handoff)

Access removal is fast; the close-handoff flagged **knowledge transfer as the long pole**. The two
operator reflexes were verified by live walkthrough, not assumed:

| Reflex / procedure | Verified how | Confirmed by |
| --- | --- | --- |
| **Matching/dedup defect → roll back first** | Client on-call executed a rollback-first drill against dev unaided | Devin Okoro / Rob Feld (observed) — 2026-07-24 |
| **Suspected secret exposure → rotate first** | Client rotated `HARBOR_DEV_CREDENTIAL` unaided (rotate-first) | Renata Vance — 2026-07-24 |
| **SOC 2 evidence pull** — operation id + `ruleVersion`/`specId` per claim | Client audit team dry-ran the reconstruction on a sampled claim (harness-audit F5) | Renata Vance — 2026-07-24 |
| Runbook + incident playbook execution | Live walkthrough with client on-call; rollback-first and rotate-first executed unaided | Devin Okoro — 2026-07-24 |

## 4. Sign-off — the pod is provably unable to touch the system

Every access line is Revoked or Transferred and confirmed against the client's audit trail; every
pod-touched secret is rotated to a value the pod cannot read and signed by client security; the two
operator reflexes and the SOC 2 evidence pull were verified by unaided walkthrough. There is no
standing pod credential, seat, token, role, or vault policy remaining.

**Executed and closed by:** Rob Feld, pod Setup Owner — 2026-07-24
**Confirmed against the Harbor Mutual audit trail:** Renata Vance, Information Security — 2026-07-24
**Accepted (client ownership of all transferred access):** Devin Okoro, Client Setup Owner — 2026-07-24
