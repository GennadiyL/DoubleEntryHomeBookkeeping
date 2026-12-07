# Reporting TRD and module review

- Review date: 2026-12-08; reviewer: Codex.
- Scope: consistency of active Reporting requirements and their inherited catalog/accounting/access rules, following the explicit BRD/TRD reconciliation request. Unrelated features and production code are not re-reviewed.
- Sources: [BRD](../../BRD.md), Draft 0.240; [TRD](../../TRD.md), Draft 0.275, especially Reporting UI handoff and its target-contract decisions.
- Authorization: the user explicitly requested requirements corrections and cross-document review in this turn; this overrides the review skill's read-only correction restriction. Corrections preceded this re-review. No code change or new document approval is inferred.
- Provenance: BRD 0.32 approval and TRD 0.236 Master/Synchronization approval retain only their historical scope. The current Reporting revisions remain Draft. December 5 code/test evidence does not validate the later UI/contract changes.
## Summary

Verdict: Fail for the formal approval-gated handoff only. Mandatory coverage: 18/18 evaluated; 16/17 applicable passed; one not applicable. Current findings: one formal Blocker (TRD-F-001), zero Important, zero Minor. No active Reporting contract contradiction was found after reconciliation. Traceability coverage is 30/30 = 100% for the listed scope.

The formal development handoff remains Not ready because exact current versions are Draft. This is separate from task authorization. The current review covers documentation, not implementation or a rerun of historical tests.
## Mandatory checks

| Check ID | Category | Expected condition | Status | Evidence location | Finding IDs |
| --- | --- | --- | --- | --- | --- |
| TRD-C-001 | BRD reference | Exact approved source version | Fail | TRD Document Control 0.275 and handoff Authority reference BRD 0.240 Draft; neither current version is Approved | TRD-F-001 |
| TRD-C-002 | Role/capability mapping | Preserve active roles and report flows | Pass | Current Reporting UI handoff / Authority, Public entry points, UI workflows | None |
| TRD-C-003 | Persistence | Identity, fields, lifecycle, tracking | Pass | PM-010; November 30 catalog revision; Current handoff responsibilities | None |
| TRD-C-004 | DTO separation | Distinct editor/result/persistent shapes | Pass | Current DTO schemas; opaque Json catalog; transient calculation | None |
| TRD-C-005 | Types | Canonical field types explicit | Pass | Current DTO schemas, including DTO-014 Name, enum assignments and ReportSelectionInfo target mapping | None |
| TRD-C-006 | Nullability | Explicit nullable versus required | Pass | Current DTO schemas and result semantics | None |
| TRD-C-007 | Validation | Required input and empty-selection behavior | Pass | BRD BR-023–026; TRD target All validation and handoff Error and empty-state contract | None |
| TRD-C-008 | Operations | Input/output, location, transaction and retry semantics | Pass | Public entry points; UI workflows; independent reads | None |
| TRD-C-009 | Authorization | Role and existing access/recovery source | Pass | Current handoff ROLE-001/current Local dataset; Security and Authorization | None |
| TRD-C-010 | Errors | Triggers and observable outcomes | Pass | Current handoff Error and empty-state contract | None |
| TRD-C-011 | Side effects | Writes versus read-only behavior explicit | Pass | Public entry points; date save and partial move/update failure behavior | None |
| TRD-C-012 | Transactions/idempotency | Per-call boundaries and retry semantics explicit | Pass | Public entry points following paragraph; UI workflows 3–5 | None |
| TRD-C-013 | Cross-cutting | Performance/reliability limitations explicit | Pass | Verification and remaining scope; REP-FUT-001; BRD no invented SLA | None |
| TRD-C-014 | Questions | Remaining work identified without obsolete proposals | Pass | TQ-17 current status; handoff authority supersession; REP-REV-001 | None |
| TRD-C-015 | Traceability | Every applicable stable ID mapped | Pass | Current handoff Authority, public operation IDs and BRD-linked calculation sections; scoped traceability matrix | None |
| TRD-C-016 | Architecture leakage | Follow user's chosen technical documentation scope | Pass | Explicit user-selected UI/JSON/control decisions in TRD clarification log and target contract override solution-neutrality defaults for this scope; DTO schemas retain canonical types | None |
| TRD-C-017 | Readiness claim | Source does not overstate completeness | Pass | Current handoff Verification states the accepted generic warning and unimplemented UI | None |
| TRD-C-018 | Approval | Exact approval evidence if Approved claimed | Not applicable | TRD 0.275 is Draft, not Approved | None |

## Findings

| Finding ID | Severity | Evidence location | Affected IDs | Expected condition | Observed condition | Required disposition |
| --- | --- | --- | --- | --- | --- | --- |
| TRD-F-001 | Blocker | BRD Document Control 0.240; TRD Document Control 0.275 and Development Handoff Readiness | Exact-version approval | Approved artifacts for formal approval-gated handoff | Current artifacts are explicitly Draft; prior approvals have different versions/scopes | Do not claim approval or formal Ready status. No additional permission is required for the authorized reconciliation task. |

Resolved consistency issues: DTO-014 summary omitted Name; UC/OP mappings retained stale date-save semantics; handoff source references and earlier Reporting drafts could be mistaken for active contracts. These are corrected in TRD 0.275. REP-REV-001 remains historically closed by the user's generic-warning decision.

## Historical code finding (not re-reviewed)

REP-REV-002 was a Minor/P3 formatting finding on December 5 concerning report service argument/parameter layout. It is not a requirements contradiction, and this documentation-only review neither closes it nor counts it as a new/current code assessment. No production code was changed.
## Historical code review coverage and test evidence — 2026-12-05

- Catalog: Add/Update/GetById/Delete, opaque Json, live groups, duplicate report names, ordering/favorites/move, protected roots, generic group merge and unsupported element combine. Lightweight tree excludes Json at SQL projection; mutations retain full instructions.
- Definitions: numeric enums, required records, conflict validation, copying cleanup, current hierarchy, stale/redundant IDs, independent Unassigned; no cleanup on read/Run.
- Prepare/Calculate: nullable filter optimization, independent dates, preliminary estimate, confirmed history, UTC exclusive boundaries, accounting tie order, clipped calendar periods, inherited/current classifications, currency membership and inclusion rules.
- Monetary results: historical per-entry base rounding for Turnover; cumulative balances and dated rates for Balance; rounding combined values by summing classification results; empty versus net-zero rows; original-currency opening/closing and rates only where applicable.
- CSV: provided ordering, currency-ID alignment, blank versus zero, metadata order, decimal precision, escaping, BOM/CRLF, cancellation and stream ownership.
- DAL: filtered scalar projections, correlated opening query, SQL eligibility/order, rates bulk query, no N+1 client round trips. Correlated subquery execution cost remains unbenchmarked.
- Historical verification (not rerun on 2026-12-08): 87 Reporting service tests, 18 report catalog Business tests, 6 report SQLite tests passed; total 111. Existing CS4014 warnings in unrelated Template tests were observed. No full solution/UI run, production-data modification or benchmark was performed.
- Residual verification gaps: native UI flow and lifecycle, large-data query plans/memory, DST-specific transitions and full real-DAL calculation-to-export integration are not proven by these suites. They are limitations, not invented acceptance targets.

## Gate

Both current artifacts Approved: no. All applicable mandatory checks pass: no (TRD-C-001, formal provenance). Current requirement traceability: 30/30. Unique current package gate findings: one formal approval finding; zero functional contract conflicts. No tests were run for these documentation changes. The user-authorized work is complete without inferring approval or implementation readiness.