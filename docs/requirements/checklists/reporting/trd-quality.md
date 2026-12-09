# Reporting TRD quality and completion review

> Disposition update — 2026-12-09: this checklist records the review of pre-correction TRD 0.275. The user subsequently authorized the specific corrections and approved Reporting scope: BRD 0.240 and revised TRD 0.276. TRD-F-001 is resolved by scoped approval; TRD-F-002 and dependent TRACE-F-004–008 are resolved at the requirements-mapping level by the explicit guarded Run/Enter contract; TRD-F-003 is resolved by updated delivery status and accepted UI refinements. Native acceptance is recorded as user-confirmed, not as a new agent-executed test. The runner Enter handler was subsequently implemented and the WinUI build passed; the user closed the Reporting UI scope on 2026-12-09. No new native keyboard test is claimed. The verdict/counts below are historical review results, not a new review or completion verdict for 0.276.

- Review date: 2026-12-09; reviewer: Codex.
- Feature location: existing Reporting slice of `docs/requirements/`; reuse `checklists/reporting/` rather than introduce a duplicate numbered feature.
- Sources: [BRD](../../BRD.md) Draft 0.240 and [TRD](../../TRD.md) Draft 0.275. Scope: active Reporting rules, BC-007/008, and their explicitly enumerated shared dependencies.
- Authorization: requirements review and read-only implementation-completeness inspection. No requirement, approval status, application code or tests changed.
- Approval provenance: historical BRD 0.32 and TRD 0.236 approvals do not approve these current versions. Current Document Control and BRD Q-01 explicitly retain Draft status.
- Later evidence: this chat's accepted UI adjustments (24 px result rows, left inset, Today buttons, compact checkbox positioning); these do not constitute exact-version approval.

## Summary

Verdict: **Fail**. Mandatory checks evaluated: **18/18**; applicable passed: **14/17**; one Not applicable.
Findings: **3 total: 1 Blocker, 1 Important, 1 Minor**.
Traceability: **25/30 = 83.333333…%** (24 Covered, 1 Non-system, 5 Partial).
Formal development handoff: **Not ready**. Task authorization is unchanged.

## Mandatory checks

| Check ID | Category | Expected condition | Status | Evidence location | Finding IDs |
| --- | --- | --- | --- | --- | --- |
| TRD-C-001 | Exact BRD reference | Exact validly Approved BRD version and provenance | Fail | Document Control; handoff Authority explicitly references BRD 0.240 Draft | TRD-F-001 |
| TRD-C-002 | Role and use-case mapping | Every applicable role and flow maps with unchanged meaning | Fail | UC-007-01, UC-008-03; handoff UI workflow 4 omit the runner Enter action required by BRD BC-008 | TRD-F-002 |
| TRD-C-003 | Persistent schemas | Identity, fields, lifecycle, constraints and tracking explicit | Pass | PM-010; shared PM conventions; handoff Authority and catalog operations | None |
| TRD-C-004 | DTO separation | Persistent models do not cross operation boundaries | Pass | Current DTO schemas; ReportParam/Info, ReportRunInput, ReportCalculationInfo | None |
| TRD-C-005 | Canonical types | Canonical property types and enum values explicit | Pass | Current DTO schemas; persisted/result enum assignments | None |
| TRD-C-006 | Nullability | Required/Nullable properties explicit | Pass | Current DTO schemas; nullable dates and BaseAmount; required arrays | None |
| TRD-C-007 | Validation | Input, selection and date rules defined | Pass | Target All compatibility rules; handoff Error contract; UI workflows 2/4 | None |
| TRD-C-008 | Operations | Inputs, outputs, BRD links and operation semantics resolve | Pass | OP-037–040/070/074; handoff public entry points and following transaction paragraph | None |
| TRD-C-009 | Authorization | Local role and access source identified | Pass | Handoff Authority: ROLE-001 current usable Local dataset, existing recovery/access gates | None |
| TRD-C-010 | Errors | Triggers and observable outcomes defined | Pass | Error and empty-state contract; UI workflows 4–7 | None |
| TRD-C-011 | Side effects | Writes and read-only behavior explicit | Pass | Handoff public entry points; workflow 3 separate move/update commits; workflows 4/7 | None |
| TRD-C-012 | Transactions and idempotency | Boundaries and retry behavior explicit | Pass | Paragraph after public entry points; workflows 3/4/7; exclusive CSV create | None |
| TRD-C-013 | Cross-cutting requirements | Reliability and performance limits explicit | Pass | Verification and remaining scope; REP-FUT-001; BRD NFRs explicitly introduce no performance SLA | None |
| TRD-C-014 | Unresolved questions | Material questions and impact identified | Pass | TQ-17; REP-REV-001 closed; REP-FUT-001 deferred; handoff Authority | None |
| TRD-C-015 | Full traceability | All applicable BRD requirements mapped completely | Fail | BRD BR-026/028, BC-008, FR-007/008, SC-003 versus UC-007-01 and UI workflow 4 | TRD-F-002 |
| TRD-C-016 | Architecture leakage | Respect the explicitly requested technical UI scope | Pass | User-approved target decisions: ItemsRepeater, ordinary tables, JSON geometry and explicit host scopes; user choices override solution-neutral skill defaults | None |
| TRD-C-017 | Source readiness claim | Source status is explicit without false completion claims | Pass | Development Handoff Readiness (line 1819) explicitly says Not ready and disclaims implementation completion; stale baseline prose tracked separately | None |
| TRD-C-018 | Approval provenance | Approval supported when claimed | Not applicable | Document Control remains Draft; no current Approved claim | None |

## Findings

| Finding ID | Severity | Evidence location | Affected IDs | Expected condition | Observed condition | Required disposition |
| --- | --- | --- | --- | --- | --- | --- |
| TRD-F-001 | Blocker | BRD Document Control 0.240/Q-01; TRD Document Control 0.275 and Development Handoff Readiness | Exact-version approval | Formal approval-gated Ready requires current approved versions | Both current versions remain Draft; historical approvals cover different versions/scopes | Preserve Not ready for the formal gate; record exact-version approval only when explicitly supplied. This is not a request for permission or a reason to undo authorized implementation. |
| TRD-F-002 | Important | BRD BR-026 line 265 and BC-008 line 792; TRD UC-007-01 line 719 and handoff UI workflow 4 | BR-026/028; FR-007/008; SC-003; UC-007-01; OP-074/070/037 | Runner Enter invokes the same guarded Run / Run anyway action, respects invalid dates and pending preparation, and does not interfere with an open date popup | The technical runner contract omits Enter. Source inspection corroborates the gap: UiSession.Reporting.cs RunReport registers run.Click but no Enter handler/accelerator; EditorWindow only supplies Escape automatically. A button can react when explicitly focused, but that is not a runner-wide shortcut | Carry the existing BRD behavior into the controlled TRD revision and demonstrate keyboard acceptance for ordinary Run, confirmation and disabled/pending states. No new business decision is needed. |
| TRD-F-003 | Minor | TRD current handoff Current DTO schemas, workflow 1 and Verification and remaining scope; target appearance decisions | DTO-014; SVC-008; Reporting UI status | Distinguish the dated baseline, current requirements and subsequent delivery evidence | Current prose still says Reporting is not wired and UI remains for the next chat. BusinessHost.cs registers AddReportingModule; UI implementation exists. The handoff has not recorded the later accepted Today/inset/24 px/compact-checkbox adjustments. Initial editable rowHeight=28 is not a prohibition on choosing 24 | Update dated delivery evidence and record already accepted UI refinements in a controlled documentation revision; retain historical baseline results and do not infer full native acceptance. |

## Implementation completeness evidence

Read-only inspection, not a full C# review or a new test execution:

| Area | Evidence | Assessment |
| --- | --- | --- |
| Host/catalog | BusinessHost.cs AddReportingModule and CallAsync with CreateAsyncScope; CatalogSource/CatalogView Reporting integration | Present; lightweight tree and independent scope orchestration implemented |
| Editor/filter | UiSession.Reporting.cs EditReport; ReportFilterField.cs; ReportSelectionModel.cs | Present; fixed JSON dimensions, three filters, Root/All/Unassigned and cleanup on Save |
| Runner/calculation | UiSession.Reporting.cs RunReport | Prepare, Run anyway, cancellation, changed-date best-effort save, calculation and UI warning ownership present; Enter gap above |
| Result rendering | ReportResultView.cs; ReportSectionFactory.cs | Three regions, section-level ItemsRepeater, actual row-count geometry, metadata, tables and Rates present |
| Export | ReportResultView.cs export handler | Native picker, asynchronous SaveCsv/write, CreateNew collision suffixes, retained partial files and close guard present |
| Recent UI acceptance | User messages and screenshots in this chat | User confirmed result inset/row height, Today and compact checkbox positioning; these are specific checks, not all-flow acceptance |
| Automated historical evidence | docs/reporting/reporting-tests.log; reporting-ui-tests.log; reporting-controls-tests.log | 93 Reporting, 18 WinUi and 66 controls tests passed in the recorded run; not rerun by this review |
| Native acceptance limits | docs/reporting/reporting-ui-implementation.md / Verification | No recorded completed end-to-end export/collision/partial-write, slow-Prepare cancellation or large-section scrolling run. Current source inspection cannot substitute for these observations |

The separate 84 Business tests rerun on 2026-12-09 cover element/template validation and asynchronous teardown, not Reporting UI completion.

No new performance threshold, benchmark requirement or snapshot-isolation obligation is introduced. REP-FUT-001 remains deferred. Historical REP-REV-002 formatting is not assessed in this requirements review.

## Development handoff gate and disposition

- Current exact artifacts Approved: **No** (TRD-F-001).
- Mandatory checks pass: **No** (TRD-C-001/002/015).
- Complete traceability: **No**, 25/30.
- Unique package remediation findings: **3** (1 formal Blocker, 1 functional Important, 1 documentation Minor). Five dependent trace findings below are not five additional defects.
- Formal handoff: **Not ready**. Reporting UI is substantially implemented, but an unqualified complete/accepted claim is not supported.
- Required disposition: carry forward existing Enter behavior, correct stale delivery documentation, and distinguish observed acceptance evidence from unverified paths. Requirements owner controls documentation revisions/approval; implementation owner resolves the functional gap.
- Re-review scope: TRD-F-001–003, TRD-C-001/002/015, the five Partial rows and completion evidence. BRD/TRD themselves were not modified.
