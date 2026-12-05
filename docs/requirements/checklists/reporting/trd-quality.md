# Reporting TRD and module review

- Review date: 2026-12-05; reviewer: Codex.
- Scope: Reporting only, including its Business catalog services, shared group behavior used by Reports, Reporting contracts/operations/validation/DI, DAL projections and existing tests. Other modules are reviewed only as dependencies.
- Sources: [BRD](../../BRD.md), Draft 0.221; [TRD](../../TRD.md), Draft 0.253, especially Current Reporting UI handoff; code commit 0e71488.
- The user explicitly authorized both module review and necessary BRD/TRD updates for a new UI chat. That instruction overrides the review skill's default read-only document rule. No production code was changed. Existing whole-system October checklists remain historical and are not overwritten.
- Individual Reporting decisions and implementation requests are authorized in the conversation. Exact-version approval of these entire revised documents is not claimed.

## Summary

Verdict: Fail for complete acceptance. Mandatory coverage: 18/18 evaluated; 16/17 applicable passed; one not applicable. Findings: one formal Blocker (TRD-F-001, whole-document approval provenance), zero Important implementation defects (REP-REV-001 closed by user clarification), one Minor code-convention finding (REP-REV-002). No confirmed monetary-calculation defect was found in the reviewed paths. This is not a proof of absence of bugs.

Formal package handoff: Not ready under the exact-version Approved-artifacts gate. Practical UI handoff: the current contracts, call sequence and remaining minor convention finding are documented; the user's explicit authorization to work on UI is not revoked by a checklist status.

## Mandatory checks

| Check ID | Category | Expected condition | Status | Evidence location | Finding IDs |
| --- | --- | --- | --- | --- | --- |
| TRD-C-001 | BRD reference | Exact approved source version | Fail | TRD Document Control 0.253 references Draft BRD 0.220, not a fully Approved revision | TRD-F-001 |
| TRD-C-002 | Role/capability mapping | Preserve active roles and report flows | Pass | Current Reporting UI handoff / Authority, Public entry points, UI workflows | None |
| TRD-C-003 | Persistence | Identity, fields, lifecycle, tracking | Pass | PM-010; November 30 catalog revision; Current handoff responsibilities | None |
| TRD-C-004 | DTO separation | Distinct editor/result/persistent shapes | Pass | Current DTO schemas; opaque Json catalog; transient calculation | None |
| TRD-C-005 | Types | Canonical field types explicit | Pass | Current DTO schemas and enum assignments | None |
| TRD-C-006 | Nullability | Explicit nullable versus required | Pass | Current DTO schemas and result semantics | None |
| TRD-C-007 | Validation | Required input and empty-selection behavior | Pass | BR-023 in BRD 0.221 accepts generic warnings; Current handoff Error contract | None |
| TRD-C-008 | Operations | Input/output, location, transaction and retry semantics | Pass | Public entry points; UI workflows; independent reads | None |
| TRD-C-009 | Authorization | Role and existing access/recovery source | Pass | Current handoff ROLE-001/current Local dataset; Security and Authorization | None |
| TRD-C-010 | Errors | Triggers and observable outcomes | Pass | Current handoff Error and empty-state contract | None |
| TRD-C-011 | Side effects | Writes versus read-only behavior explicit | Pass | Public entry points; date save and partial move/update failure behavior | None |
| TRD-C-012 | Transactions/idempotency | Per-call boundaries and retry semantics explicit | Pass | Public entry points following paragraph; UI workflows 3–5 | None |
| TRD-C-013 | Cross-cutting | Performance/reliability limitations explicit | Pass | Verification and remaining scope; REP-FUT-001; BRD no invented SLA | None |
| TRD-C-014 | Questions | Remaining work identified without obsolete proposals | Pass | TQ-17 current status; handoff authority supersession; REP-REV-001 | None |
| TRD-C-015 | Traceability | Every applicable stable ID mapped | Pass | Current handoff Authority, public operation IDs and BRD-linked calculation sections; scoped traceability matrix | None |
| TRD-C-016 | Architecture leakage | Follow user's chosen technical documentation scope | Pass | User expressly requested concrete classes/contracts/DI and TRD recording; Current DTO schemas retain canonical types | None |
| TRD-C-017 | Readiness claim | Source does not overstate completeness | Pass | Current handoff Verification states the accepted generic warning and unimplemented UI | None |
| TRD-C-018 | Approval | Exact approval evidence if Approved claimed | Not applicable | TRD 0.253 is Draft, not Approved | None |

## Findings

| Finding ID | Severity | Evidence location | Affected IDs | Expected condition | Observed condition | Required disposition |
| --- | --- | --- | --- | --- | --- | --- |
| TRD-F-001 | Blocker (formal gate only) | BRD/TRD Document Control | Document approval | Exact-version Approved artifacts for formal full-package handoff | Targeted user decisions and implementation authorization exist; entire current revisions remain Draft | Do not assert full-document approval. This does not prevent the expressly authorized UI task. |
| REP-REV-001 | Closed | BRD 0.221 BR-023; TRD 0.253; explicit user clarification 2026-12-05 | BR-023, FR-007, SC-003 | Generic empty-filter warning is sufficient | Existing implementation meets the revised naming requirement | No code change or additional test required; finding closed by requirement change |
| REP-REV-002 | Minor / P3 | backend/Business.Impl/Services/ReportService.cs Update/SetOrder/SetFavoriteStatus/MoveToAnotherGroup/CombineElements signatures; ReportGroupService.cs base constructor call; Reporting.Contracts/Services/IReportHandlingService.cs ConvertFromDefinition declaration | docs/implementation/skills6.md | Three or more arguments/parameters each on its own line | Several existing report declarations/calls remain on one line | Correct in a scoped formatting change; no functional or UI contract impact. |

## Code review coverage and test evidence

- Catalog: Add/Update/GetById/Delete, opaque Json, live groups, duplicate report names, ordering/favorites/move, protected roots, generic group merge and unsupported element combine. Lightweight tree excludes Json at SQL projection; mutations retain full instructions.
- Definitions: numeric enums, required records, conflict validation, copying cleanup, current hierarchy, stale/redundant IDs, independent Unassigned; no cleanup on read/Run.
- Prepare/Calculate: nullable filter optimization, independent dates, preliminary estimate, confirmed history, UTC exclusive boundaries, accounting tie order, clipped calendar periods, inherited/current classifications, currency membership and inclusion rules.
- Monetary results: historical per-entry base rounding for Turnover; cumulative balances and dated rates for Balance; rounding combined values by summing classification results; empty versus net-zero rows; original-currency opening/closing and rates only where applicable.
- CSV: provided ordering, currency-ID alignment, blank versus zero, metadata order, decimal precision, escaping, BOM/CRLF, cancellation and stream ownership.
- DAL: filtered scalar projections, correlated opening query, SQL eligibility/order, rates bulk query, no N+1 client round trips. Correlated subquery execution cost remains unbenchmarked.
- Verification rerun: 87 Reporting service tests, 18 report catalog Business tests, 6 report SQLite tests passed; total 111. Existing CS4014 warnings in unrelated Template tests were observed. No full solution/UI run, production-data modification or benchmark was performed.
- Residual verification gaps: native UI flow and lifecycle, large-data query plans/memory, DST-specific transitions and full real-DAL calculation-to-export integration are not proven by these suites. They are limitations, not invented acceptance targets.

## Gate

Both entire artifacts Approved: no. All mandatory applicable checks pass: no (TRD-C-001). Contract/implementation traceability coverage: 27/27; the three dependent rows are covered after the explicit warning requirement change. Unique package remediation items: one formal provenance item and one minor convention item; no open functional defect. Do not double-count dependent trace findings. No additional user confirmation is requested.
