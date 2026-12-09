# Reporting traceability review

> Disposition update — 2026-12-09: this checklist records the review of pre-correction TRD 0.275. The user subsequently authorized the specific corrections and approved Reporting scope: BRD 0.240 and revised TRD 0.276. TRD-F-001 is resolved by scoped approval; TRD-F-002 and dependent TRACE-F-004–008 are resolved at the requirements-mapping level by the explicit guarded Run/Enter contract; TRD-F-003 is resolved by updated delivery status and accepted UI refinements. Native acceptance is recorded as user-confirmed, not as a new agent-executed test. The runner Enter handler was subsequently implemented and the WinUI build passed; the user closed the Reporting UI scope on 2026-12-09. No new native keyboard test is claimed. The verdict/counts below are historical review results, not a new review or completion verdict for 0.276.

- Review date: 2026-12-09; reviewer: Codex.
- Feature location: existing Reporting slice of `docs/requirements/`; reuse `checklists/reporting/` rather than introduce a duplicate numbered feature.
- Sources: [BRD](../../BRD.md) Draft 0.240 and [TRD](../../TRD.md) Draft 0.275. Scope: active Reporting rules, BC-007/008, and their explicitly enumerated shared dependencies.
- Authorization: requirements review and read-only implementation-completeness inspection. No requirement, approval status, application code or tests changed.
- Approval provenance: historical BRD 0.32 and TRD 0.236 approvals do not approve these current versions. Current Document Control and BRD Q-01 explicitly retain Draft status.
- Later evidence: this chat's accepted UI adjustments (24 px result rows, left inset, Today buttons, compact checkbox positioning); these do not constitute exact-version approval.

## Summary

Verdict: **Fail**. Inventory: **30 applicable stable IDs**; **24 Covered, 1 Non-system, 5 Partial, 0 Missing, 0 Conflict**. Coverage: **25/30 = 83.333333…%**. No rounding to a passing result.

BRD uses BC-007/008 instead of active UC definitions. TRD UC IDs are technical mappings, not additional BRD rows. The scoped inventory retains both roles, all Reporting rules and explicitly inherited catalog/accounting/access rules, FR-003's ReportGroup slice, FR-007/008, NFR-001/002/004 and SC-002/003's Reporting contribution. Other features and NFR-003/005 and SC-001/004 are excluded because they concern setup/synchronization rather than the reviewed Reporting flow. BC-007/008 are Partial through the runner keyboard gap. The technical contract's explicit inherited BRD rule references do not replace the missing UI action mapping.

## Matrix

BRD ID | TRD ID(s) | Status | Notes
--- | --- | --- | ---
ROLE-001 | Current handoff Authority; existing access/recovery gates | Covered | Local bookkeeping owner, report scope only
ROLE-002 | Role and Use-Case Traceability; Current handoff Authority | Non-system | Requirements decision owner; no application endpoint
BR-002 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-005 | Current handoff Authority and access gates | Covered | Local Reporting requires no new sign-in; existing usable-Local gates apply
BR-006 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-007 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-008 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-009 | DTO-013 ReportParam/ReportInfo; UI workflow 2 | Covered | Required Name, visible optional Description; no Comment
BR-010 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-011 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-017 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-018 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-019 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-021 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-023 | DTO-012; OP-074/037; Current handoff Error contract | Covered | Current BR-023 and handoff error/warning contracts; empty selections remain valid, no unrestricted query
BR-024 | PM-010; Current Reporting UI handoff; OP-037–040/070/074 | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-025 | PM-010; Current Reporting UI handoff; OP-037–040/070/074 | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-026 | UC-007-01; OP-074/070/037; UI workflow 4 | Partial | Runner Enter is not mapped; TRD-F-002. Dependent aggregate coverage is also Partial.
BR-027 | PM-010; Current Reporting UI handoff; OP-037–040/070/074 | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-028 | UC-007-01; OP-074/070/037; UI workflow 4 | Partial | Runner Enter is not mapped; TRD-F-002. Dependent aggregate coverage is also Partial.
BR-039 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-044 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
FR-003 | PM-001/010; public catalog/group operations; UI workflow 1 | Covered | ReportGroup slice only; existing shared rules inherited
FR-007 | UC-007-01; OP-074/070/037; UI workflow 4 | Partial | Runner Enter is not mapped; TRD-F-002. Dependent aggregate coverage is also Partial.
FR-008 | UC-007-01; OP-074/070/037; UI workflow 4 | Partial | Runner Enter is not mapped; TRD-F-002. Dependent aggregate coverage is also Partial.
NFR-001 | Current handoff ordinary Local reads; public entry points | Covered | No network/sign-in introduced for local reporting
NFR-002 | Current handoff authority, read-only calculation and monetary rules | Covered | Existing ownership gates and accounting semantics
NFR-004 | Current handoff Authority and UI workflows 5 | Covered | Inherited recovery gates and blocked dataset mutation during calculation
SC-002 | Calculation invariants; Current handoff Verification | Covered | Reporting contribution only; no entire-system acceptance claim
SC-003 | UC-007-01; OP-074/070/037; UI workflow 4 | Partial | Runner Enter is not mapped; TRD-F-002. Dependent aggregate coverage is also Partial.

## Findings

| Finding ID | Severity | Evidence location | Affected IDs | Expected condition | Observed condition | Required disposition |
| --- | --- | --- | --- | --- | --- | --- |
| TRACE-F-004 | Important | BRD BR-026, BR-026 line 265 / BC-008 line 792; TRD UC-007-01 and handoff workflow 4 | BR-026 | Complete technical coverage, including guarded runner Enter | Partial through TRD-F-002 | Resolve TRD-F-002 and re-evaluate this row; not a separate root defect |
| TRACE-F-005 | Important | BRD BR-028, BR-026 line 265 / BC-008 line 792; TRD UC-007-01 and handoff workflow 4 | BR-028 | Complete technical coverage, including guarded runner Enter | Partial through TRD-F-002 | Resolve TRD-F-002 and re-evaluate this row; not a separate root defect |
| TRACE-F-006 | Important | BRD FR-007, BR-026 line 265 / BC-008 line 792; TRD UC-007-01 and handoff workflow 4 | FR-007 | Complete technical coverage, including guarded runner Enter | Partial through TRD-F-002 | Resolve TRD-F-002 and re-evaluate this row; not a separate root defect |
| TRACE-F-007 | Important | BRD FR-008, BR-026 line 265 / BC-008 line 792; TRD UC-007-01 and handoff workflow 4 | FR-008 | Complete technical coverage, including guarded runner Enter | Partial through TRD-F-002 | Resolve TRD-F-002 and re-evaluate this row; not a separate root defect |
| TRACE-F-008 | Important | BRD SC-003, BR-026 line 265 / BC-008 line 792; TRD UC-007-01 and handoff workflow 4 | SC-003 | Complete technical coverage, including guarded runner Enter | Partial through TRD-F-002 | Resolve TRD-F-002 and re-evaluate this row; not a separate root defect |

Closed TRACE-F-001–003 remain closed: the accepted generic empty-filter warning resolved REP-REV-001. Their IDs are not reused. Formal approval remains TRD-F-001, not a reason to mark every otherwise complete behavioral mapping Partial.

## Handoff impact

Per-checklist findings: BRD 0; TRD 3 (1 Blocker, 1 Important, 1 Minor); traceability 5 Important dependent findings. Package total after deduplication: **3 unique defects**, not 8. Formal handoff remains **Not ready** because exact-version approval and full mapping are absent. Completion also cannot be asserted solely from the historical unit/service tests; the recorded native verification limits remain explicit in the TRD checklist.

No BRD/TRD source text, approval state or code was changed. This review does not itself authorize a changed business policy.
