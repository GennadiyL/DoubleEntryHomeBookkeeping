# Reporting traceability review

- Review date: 2026-12-05; reviewer: Codex.
- Scope: Reporting only, including its Business catalog services, shared group behavior used by Reports, Reporting contracts/operations/validation/DI, DAL projections and existing tests. Other modules are reviewed only as dependencies.
- Sources: [BRD](../../BRD.md), Draft 0.221; [TRD](../../TRD.md), Draft 0.253, especially Current Reporting UI handoff; code commit 0e71488.
- The user explicitly authorized both module review and necessary BRD/TRD updates for a new UI chat. That instruction overrides the review skill's default read-only document rule. No production code was changed. Existing whole-system October checklists remain historical and are not overwritten.
- Individual Reporting decisions and implementation requests are authorized in the conversation. Exact-version approval of these entire revised documents is not claimed.

## Summary

Verdict: Pass for scoped traceability. Inventory: 27 applicable stable IDs; 26 Covered, 1 Non-system, 0 Partial, 0 Missing, 0 Conflict. Coverage: **27/27 = 100%**. REP-REV-001 and its dependent trace findings are closed by the user clarification accepting generic warnings on 2026-12-05. Formal whole-document approval is evaluated separately in TRD-F-001.

BRD uses BC-007/008 capabilities; it has no active UC definitions to enumerate. TRD UC-007-01/02 and UC-008-01–04 map those capabilities; they are not counted as duplicate BRD IDs. BC-007 and BC-008 are covered for the backend/UI contract scope. Other modules' rules and success criteria are excluded except the explicitly listed Reporting dependencies. NFR-003/005 concern synchronization, not these reports; SC-001/004 concern setup/synchronization and are excluded.

## Matrix

BRD ID | TRD ID(s) | Status | Notes
--- | --- | --- | ---
ROLE-001 | Current handoff Authority; existing access/recovery gates | Covered | Local bookkeeping owner, report scope only
ROLE-002 | Role and Use-Case Traceability; Current handoff Authority | Non-system | Requirements decision owner; no application endpoint
BR-002 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-006 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-007 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-008 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-010 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-011 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-017 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-018 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-019 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-021 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-023 | DTO-012; OP-074/037; Current handoff Error contract | Covered | Generic warning accepted in BRD 0.221; REP-REV-001 closed
BR-024 | PM-010; Current Reporting UI handoff; OP-037–040/070/074 | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-025 | PM-010; Current Reporting UI handoff; OP-037–040/070/074 | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-026 | PM-010; Current Reporting UI handoff; OP-037–040/070/074 | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-027 | PM-010; Current Reporting UI handoff; OP-037–040/070/074 | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-028 | PM-010; Current Reporting UI handoff; OP-037–040/070/074 | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-039 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-044 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
FR-007 | DTO-014/037; OP-037/074/070; UI workflows | Covered | Generic warning accepted in BRD 0.221; REP-REV-001 closed
FR-008 | PM-010; DTO-012/013; OP-038–040; shared group/catalog actions | Covered | Current catalog and editor contracts
NFR-001 | Current handoff ordinary Local reads; public entry points | Covered | No network/sign-in introduced for local reporting
NFR-002 | Current handoff authority, read-only calculation and monetary rules | Covered | Existing ownership gates and accounting semantics
NFR-004 | Current handoff Authority and UI workflows 5 | Covered | Inherited recovery gates and blocked dataset mutation during calculation
SC-002 | Calculation invariants; Current handoff Verification | Covered | Reporting contribution only; no entire-system acceptance claim
SC-003 | Current handoff selection/results/error contracts | Covered | Generic warning accepted in BRD 0.221; REP-REV-001 closed

## Findings

| Finding ID | Severity | Evidence location | Affected IDs | Expected condition | Observed condition | Required disposition |
| --- | --- | --- | --- | --- | --- | --- |
| TRACE-F-001 | Closed | BRD BR-023; Current handoff REP-REV-001 | BR-023 | Generic warning sufficient | Generic backend warnings | Closed with REP-REV-001; no code change |
| TRACE-F-002 | Closed | BRD FR-007; OP-074/037 | FR-007 | Complete report behavior | BR-023 clarified by user | Closed with REP-REV-001; no code change |
| TRACE-F-003 | Closed | BRD SC-003; Current handoff errors | SC-003 | Intended report selection feedback | Generic warning accepted | Closed with REP-REV-001; no code change |

## Handoff impact

Current schemas and UI workflow are available in the TRD and replace stale proposals. No warning-related functional defect remains open. Exact-version document approval and the minor code-convention finding remain separate; UI implementation may use these contracts under the user's explicit instruction.
