# Reporting traceability review

- Review date: 2026-12-08; reviewer: Codex.
- Scope: consistency of active Reporting requirements and their inherited catalog/accounting/access rules, following the explicit BRD/TRD reconciliation request. Unrelated features and production code are not re-reviewed.
- Sources: [BRD](../../BRD.md), Draft 0.240; [TRD](../../TRD.md), Draft 0.275, especially Reporting UI handoff and its target-contract decisions.
- Authorization: the user explicitly requested requirements corrections and cross-document review in this turn; this overrides the review skill's read-only correction restriction. Corrections preceded this re-review. No code change or new document approval is inferred.
- Provenance: BRD 0.32 approval and TRD 0.236 Master/Synchronization approval retain only their historical scope. The current Reporting revisions remain Draft. December 5 code/test evidence does not validate the later UI/contract changes.
## Summary

Verdict: Pass for scoped traceability. Inventory: 30 applicable stable IDs; 29 Covered, 1 Non-system, 0 Partial, 0 Missing, 0 Conflict. Coverage: **30/30 = 100%**. REP-REV-001 and its dependent trace findings are closed by the user clarification accepting generic warnings on 2026-12-05. Formal whole-document approval is evaluated separately in TRD-F-001.

BRD uses BC-007/008 capabilities; it has no active UC definitions to enumerate. TRD UC-007-01/02 and UC-008-01–04 map those capabilities; they are not counted as duplicate BRD IDs. BC-007 and BC-008 are covered for the backend/UI contract scope. Other modules' rules and success criteria are excluded except the explicitly listed Reporting dependencies. The inventory includes BR-005 (local access), BR-009 (report Description) and the Reporting-only portion of FR-003 (ReportGroup management), omitted in the older inventory. Unrelated portions of these aggregate requirements are not claimed covered. NFR-003/005 concern synchronization, not these reports; SC-001/004 concern setup/synchronization and are excluded.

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
BR-026 | PM-010; Current Reporting UI handoff; OP-037–040/070/074 | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-027 | PM-010; Current Reporting UI handoff; OP-037–040/070/074 | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-028 | PM-010; Current Reporting UI handoff; OP-037–040/070/074 | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-039 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
BR-044 | PM-010; Current Reporting UI handoff; inherited shared catalog/accounting rules | Covered | Reviewed only as applicable to Reporting; unrelated module semantics excluded
FR-003 | PM-001/010; public catalog/group operations; UI workflow 1 | Covered | ReportGroup slice only; existing shared rules inherited
FR-007 | DTO-014/037; OP-037/074/070; UI workflows | Covered | Current BR-023 and handoff error/warning contracts; empty selections remain valid, no unrestricted query
FR-008 | PM-010; DTO-012/013; OP-038–040; shared group/catalog actions | Covered | Current catalog and editor contracts
NFR-001 | Current handoff ordinary Local reads; public entry points | Covered | No network/sign-in introduced for local reporting
NFR-002 | Current handoff authority, read-only calculation and monetary rules | Covered | Existing ownership gates and accounting semantics
NFR-004 | Current handoff Authority and UI workflows 5 | Covered | Inherited recovery gates and blocked dataset mutation during calculation
SC-002 | Calculation invariants; Current handoff Verification | Covered | Reporting contribution only; no entire-system acceptance claim
SC-003 | Current handoff selection/results/error contracts | Covered | Current BR-023 and handoff error/warning contracts; empty selections remain valid, no unrestricted query

## Findings

| Finding ID | Severity | Evidence location | Affected IDs | Expected condition | Observed condition | Required disposition |
| --- | --- | --- | --- | --- | --- | --- |
| TRACE-F-001 | Closed | BRD BR-023; Current handoff REP-REV-001 | BR-023 | Generic warning sufficient | Generic backend warnings | Closed with REP-REV-001; no code change |
| TRACE-F-002 | Closed | BRD FR-007; OP-074/037 | FR-007 | Complete report behavior | BR-023 clarified by user | Closed with REP-REV-001; no code change |
| TRACE-F-003 | Closed | BRD SC-003; Current handoff errors | SC-003 | Intended report selection feedback | Generic warning accepted | Closed with REP-REV-001; no code change |

## Handoff impact

Active requirements were reconciled using current user decisions: best-effort save, UI-only warning ownership, dates, selection mapping, metadata, report geometry and export behavior. No Conflict, Partial or Missing mapping remains in this scope. Current schemas and UI workflow are available in TRD 0.275 and replace historical Reporting proposals. No warning-related functional defect remains open. Formal handoff is Not ready solely under TRD-F-001 (current exact-version approval); historical code finding REP-REV-002 was not re-reviewed. Current package finding count: one unique formal gate issue, zero functional requirement conflicts. No implementation verification is implied.
