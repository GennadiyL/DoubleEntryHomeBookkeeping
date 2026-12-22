# Business Requirements Document: DoubleEntryHomeBookkeeping

**Current decision — 2026-10-22:** Local copies and registrations never expire because of inactivity. Users may merge pending changes at any time, subject to authorization, schema compatibility and normal merge validation. The former 90-day Local expiry, automatic disposal and replacement workflow are removed. Microsoft Entra External ID manages cloud token lifetimes under BR-005. Earlier expiry decisions in the clarification history are superseded.

## Document Control

- Revision 0.244, 2026-12-22 (Draft) — The requesting user confirmed cloud account selection per Local, recovery and disconnection in this discussion and requested documentation. See BR-001, BR-005 and BC-002. Current local Setup and prior approval scopes remain unchanged.

- Revision 0.243 (Draft) — User-confirmed cloud v1 decision for BR-005. Supersedes earlier cloud password and token policies only. Local Setup, billing and retention are unchanged.

- Revision 0.242, 2026-12-12 (Draft) — Clarify startup with an incompatible LocalDb and Master selection after partial Setup failure in BR-002 and BR-003.

- Revision 0.241, 2026-12-09 (Draft): consolidate current Setup rules, flows and acceptance scenarios under the user-requested cleanup and transition to TRD questions. This is not a new whole-document approval. Setup clarification: the requesting user reopened Setup BRD work and confirmed the scope recorded below. This authorizes requirements revision, not approval or implementation. Reporting approval remains limited to its previously recorded scope.

- Reporting approval — 2026-12-09: **BRD 0.240 Approved for the Reporting scope** (BR-023–028, BC-007/008, FR-007/008 and the shared dependencies enumerated in checklists/reporting/traceability.md). Approver: requesting user (ROLE-002), this chat. Source: explicit instruction to correct the Reporting TRD, record native acceptance as confirmed, and approve the current version. This approval does not extend to unrelated Draft product scope. No business-rule text changed.

- Revision 0.240, 2026-12-08 (Draft): reconcile Reporting business behavior with the user-confirmed TRD decisions through 0.274. Date persistence is best effort; capture the calculation date at calculation start; align cancellation, warnings, result layout/typography and CSV naming/partial-file rules. The user explicitly requested cross-document reconciliation. No approval or implementation completion is inferred.

- Revision 0.239, 2026-12-07 (Draft): configure two report-result background colors in the portable JSON appearance settings: one shared by the top/header and bottom/footer regions, and one for the middle content region. Users may choose equal or different colors.

- Revision 0.238, 2026-12-07 (Draft): CSV uses the revised Name/Range/Type/Period/Grouping/Empty rows metadata order. Omit Empty rows for Balance in both UI and CSV. Configure fixed result header/footer heights in the portable JSON appearance settings.

- Revision 0.237, 2026-12-07 (Draft): results use fixed-height top headers and footer, with scrollable metadata/tables in the middle. Footer overflow uses a tooltip. Metadata is a borderless two-column table including Name and Range. All data columns scroll horizontally together; Rates shares amount-column width. CSV metadata alignment remains unresolved.

- Revision 0.236, 2026-12-06 (Draft): CSV uses the same Open.Bal./Clos.Bal. labels as UI and places Turnover labels in End with Start blank when there are two date columns. The displayed total-turnover label is Total.

- Revision 0.235, 2026-12-06 (Draft): display opening/closing balance UI row labels as Open.Bal. and Clos.Bal. Keep result section titles on one line and expose overflow through horizontal scrolling. CSV label placement/abbreviation remains under clarification.

- Revision 0.234, 2026-12-06 (Draft): Turnover Day retains one Date column; other Turnover periods use Start/End. Supporting/total row labels occupy End with Start blank. Empty results show No matching data in the table area while metadata/header remain visible and warnings stay in the footer.

- Revision 0.233, 2026-12-06 (Draft): Run performs preparation on demand. Only an estimate above 60 periods requires acknowledgment: show the warning and replace Run with Run anyway; changing either date resets acknowledgment. Blank dates use automatic boundaries without extra confirmation. Retain Turnover Start/End columns and Balance Date; the earlier Day-specific Turnover exception awaits clarification.

- Revision 0.232, 2026-12-06 (Draft): Reporting errors/warnings appear at the bottom, not beside fields. Reversed explicit dates disable editor Save and runner Run. The size warning applies only to Run, not editor Save. Result date/period and amount widths come from portable JSON; every amount column, including All (Base), shares one width. Warning acknowledgment UX and the proposed single period-column layout remain under discussion.

- Revision 0.231, 2026-12-06 (Draft): disable user closing of the Calculating popup through its close button or Esc. It closes automatically after calculation completes or fails.

- Revision 0.230, 2026-12-06 (Draft): add optional single-line Description immediately after Name in the Report editor, and a clear button beside each From/To date control in the editor and Run popup. Clearing retains the existing automatic-date semantics. Calculating popup close-button/Esc behavior remains unanswered.

- Revision 0.229, 2026-12-06 (Draft): report-filter row-text clicks focus the row without changing its checkbox; Enter accepts and closes the popup like OK. Result warnings wrap and grow the bottom panel; Close/Export remain anchored to its bottom-right corner.

- Revision 0.228, 2026-12-06 (Draft): Root controls the classification tree only; All controls both the tree and Unassigned. Define report-filter checkbox/expansion interaction and group-only double-click expansion. Results have a fixed bottom panel with red warnings on the left and Close/Export on the right. These decisions supersede the earlier tree-only All and root-control replacement rules.

- Revision 0.227, 2026-12-05 (Draft): accept fixed metadata above one shared fixed column header for classification and combined result tables. Their section titles and rows scroll below it without repeated headers. Rates remains at the bottom with its own scrolling header. CSV retains per-table headers.

- Revision 0.226, 2026-12-05 (Draft): every report-result opening uses width/height from the portable JSON settings; manual resizing is not persisted. Filter summaries are single-line TextBoxes without tooltips; users inspect selections by opening the filter popup. A shared results header is under discussion, not yet accepted.

- Revision 0.225, 2026-12-05 (Draft): confirm Multiselection for group-based selection unless the whole tree is selected; individual-name summaries require individually selected elements. All is indeterminate for a partially selected tree and clicking it selects the whole tree. Report results are resizable with initial dimensions in the portable JSON settings.

- Revision 0.224, 2026-12-05 (Draft): accept Unassigned as the independent checkbox label, Selected none for no selection, and the + Unassigned summary suffix. Unassigned alone displays Unassigned. Group-selection summary details remain under clarification.

- Revision 0.223, 2026-12-05 (Draft): confirm transaction/template editor dimensions are fixed by the portable JSON settings, remove current-period date shortcuts, and replace verbose Reporting filter summaries with a TextBox/button and checkbox treegrid flow. All and an independent unassigned-account checkbox sit above the treegrid. Exact summary edge cases and the latter checkbox label remain under clarification.

- Revision 0.222, 2026-12-05 (Draft): the user confirms a fixed-size Report editor and a modal calculation indicator without Cancel. Remove Previous/Next date navigation: From/To are filter dates selected through date controls; Period independently selects time grouping. Other popup sizing rules and current-period shortcuts require separate clarification; no performance guarantee or full-document approval is inferred.

- Revision 0.221, 2026-12-05 (Draft): the user explicitly accepts a generic empty-filter warning, such as "One of the filters selects nothing." Naming Category, Correspondent or Project is not required. This supersedes the dimension-specific wording retained in revision 0.220; calculation and selection behavior are unchanged.

- Revision 0.220, 2026-12-05 (Draft): Reporting review and UI handoff consolidation, explicitly requested by the user. Apply the later catalog/handling split to the report tree: show catalog names/favorites without loading report definitions. Preserve the existing calculation rules and dimension-specific empty-filter warning requirement. No full-document approval is inferred. Current technical mapping and remaining implementation finding: [Reporting UI handoff](TRD.md#reporting-ui-handoff--current-contract-2026-12-05).

- Revision 0.219, 2026-11-19: consolidate the user-confirmed Reporting decisions from November 16–19 and remove superseded Reporting alternatives from the active text. The user explicitly requested BRD cleanup and progression to TRD in this conversation. This authorizes the targeted TRD draft; no full-document or implementation approval is inferred. Reporting source examples: [Examples.xlsx](../sources/Reports/Examples.xlsx), especially Example, Balances, Turnovers0 and Turnovers2. [Reporting decision history](history/reporting-decisions.md) is non-authoritative provenance.

- Revision 0.218, 2026-10-08: prioritize the complete Business-only Windows flow against an existing Local database; preserve other subdomains as deferred work. Confirm open-editor account deletion protection. Draft status retained.

- Revision 0.217, 2026-10-08: user accepted report failure handling for invalid saved JSON, calculation failure after date save, and CSV export failure. Existing report data is preserved as specified; Draft status retained.

- Revision 0.216, 2026-10-08: user reaffirmed Reports as the sixth catalog with the same shared group/element conventions and clarified that current development databases are initialized from scratch; no migration of old development reports is required. Draft status retained.

- Revision 0.215, 2026-10-08: user selected LocalConfig names AccountNameOrder, AccountNameSeparator and AccountNameAddCurrency, and confirmed currency is optional for name generation when the flag is off and required when on. Draft status retained.

- Revision 0.214, 2026-10-08: user corrected account-name generation to read LocalConfig.AddCurrencyToAccountName rather than a bool method argument; existing flat Settings read object retained and editable-only save input confirmed in TRD. Draft status retained.

- Controlled revision 0.213, 2026-10-08: requesting user explicitly authorized cleanup of Local default conflict priority, no Currency.Description (CurrencyRate.Description remains), AmountPrecision/RatePrecision for calculation and display, and unrestricted Draft entry count with individually valid entries and mandatory Account. Existing automatic Draft/Confirmed state derivation remains unchanged. Existing ordering and same-Local conflict exceptions are aligned from the previously recorded decisions. This is a draft revision, not full-document approval.

- Artifact: `docs/requirements/BRD.md`; consolidated BRD for core bookkeeping, synchronization and first use.
- Status: **Draft**; version **0.241**, dated **2026-12-09**. Replaces legacy Draft 0.1 and its accumulated brainstorming updates.
- Business owner/approver: requesting user in this conversation (personal name not supplied).
- Drafting authorization: requesting user, this conversation, 2026-09-27: **“Cool. Work with BRD”**, following the proposal to consolidate core bookkeeping, synchronization and first use with unresolved Administration details marked open.
- Source status: discovery documents remain Draft. Individual user-confirmed decisions are evidence, not formal document approval. The current instruction authorizes this consolidated draft; no discovery approval is inferred. The requested consolidated scope/location takes precedence over the skill's default per-feature layout and preliminary approval workflow.
- Revision 0.39: extend favorites/filtering to currencies under the same ordinary content synchronization rules.
- Revision 0.38: retain favorite flags/filtering for groups and elements in the first release; synchronize favorites as content under configured conflict priority.
- Revision 0.37: mandatory Name and visible optional Description; remove Comment throughout, and remove hidden template Description and name-copy behavior. Template/transaction copying uses Description.
- Revision 0.36: Description is the required long name for groups/elements; Comment is optional. CurrencyRate retains its own optional Comment distinct from Currency.Comment.
- Revision 0.35: template retains Description and Comment; version 1 hides Description and copies final Name into it on every save. Comment continues to populate transaction Comment.
- Revision 0.34: user confirmed account currency becomes immutable at the first successful save; canceling creation creates nothing. Supersedes the first-use trigger. Prior 0.32 approval does not cover this revision.
- Revision 0.33: controlled revision requested 2026-09-28 for device-local calendar rate lookup and DateOnly rate dates; transaction timestamps remain UTC. Prior approval covers 0.32 only, not this revision.
- Revision 0.32: user requested Business Capability identifiers (BC) in the BRD and detailed Use Case identifiers (UC) in the TRD. Renamed the twelve headings and all internal references without changing their behavior. The previous BRD UC identifiers map one-to-one to BC identifiers with the same three-digit number.
- Revision 0.31: pre-approval consolidation against recorded answers. Closed stale Q-09; classified Q-11 as technical analysis under settled conflict policy. Q-01 now asks for exact-version acceptance, not another discovery round. No new business policy or approval inferred. Historical revision notes below describe earlier states; current rules and decision register take precedence.
- Revision 0.30: user reaffirmed that Open retries the initial download after successful master creation; Create stays disabled. Q-13 closed; this settled behavior must not be re-asked.
- Revision 0.29: user confirmed rejecting numeric-limit/overflow failures with an error and unchanged existing data; exact numeric limits belong in the TRD. Q-05 closed at business level.
- Revision 0.28: user confirmed first-returned Name/Symbol for each deduplicated ISO code; Q-04 closed.
- Revision 0.27: user confirmed one available currency entry per ISO code. No choice among differing regional Name/Symbol values was confirmed.
- Revision 0.26: user reaffirmed the previously supplied CultureInfo/RegionInfo currency catalog with its exact example. Currency source is settled and must not be re-asked as a new predefined-list choice. Duplicate-code/default selection remains unresolved.
- Revision 0.25: user specified a log folder for diagnostic logs; seven-day automatic cleanup retained. No separate Share/Export action selected. Q-12 closed at business level.
- Revision 0.24: user selected automatic diagnostic-log cleanup after a 7-day retention period. Latest sync report remains session-only.
- Revision 0.23: user established a general manual/automatic connection rule: manual actions use any connection, automatic actions require Wi-Fi. Initial setup is manual. Q-16 closed; existing Wi-Fi-start/continuation behavior is retained.
- Revision 0.22: user selected a new local copy after reinstallation; old registration remains registered without inactivity expiry. Q-15 closed for the business behavior.
- Revision 0.21: user confirmed manual retries only after initial setup failure; show the error and do not retry automatically. This does not alter the separately agreed automatic pending-sync recovery rules.
- Revision 0.20: user selected required-fields-only validation for login/password in version one; no additional length/character/complexity rules. Q-14 closed.
- Revision 0.19: user confirmed remembering authorization after successful Create/Open, avoiding repeated credential entry during normal synchronization. No token, password-storage or authorization-expiry mechanism is selected by this decision.
- Revision 0.18: user deferred login/password changes and recovery to version two. Initial credentials and authenticated cloud access remain first-version requirements.
- Revision 0.17: user deferred backup/restore to version two and proposed Azure-side-only operation; Q-10 closed for version-one scope. Existing first-version synchronization recovery remains in scope.
- Revision 0.16: user confirmed default decimal display places = 2 in System configuration; calculation precision remains four places.
- Revision 0.15: user specified two configuration tables, System and Local. System synchronizes with master; Local does not. Decimal display precision belongs to System. This supersedes the earlier blanket rule that all configuration is local; previously agreed per-LocalDb settings remain Local. The two-table storage instruction is retained as technical input for later TRD.
- Revision 0.14: user confirmed applying saved report JSON as-is to the actual tree, ignoring missing identities and reapplying their saved choices when they return; Q-06 closed.
- Revision 0.13: user confirmed preserving all saved explicit report inclusions/exclusions after hierarchy moves, even redundant ones; only explicit user save recalculates included/excluded IDs.
- Revision 0.12: user confirmed a partial-selection mark (−) for report groups with only some descendants selected.
- Revision 0.11: user agreed default report-name format `yyyy-MM-dd HH:mm:ss`, rejection of empty/whitespace-only names, and duplicate-name allowance; Q-07 closed.
- Revision 0.10: user confirmed saved-report rename/edit/delete and on-demand calculation. Deletion removes only the JSON calculation instructions, never bookkeeping data; JSON is retained as technical input, not an additional business storage rule.
- Revision 0.9: user confirmed empty/single-entry template editing, disabled Save until the minimum account-bearing entries exist, and Cancel without saving. User expects single-entry templates to be the most frequent case; no measured frequency supplied.
- Revision 0.8: user agreed that a non-root group may merge into its parent, another ancestor or the root; Q-08 closed.
- Revision 0.7: user confirmed rejection of empty/whitespace-only mandatory Description after trimming; Q-02 closed.
- Revision 0.6: user confirmed initial order Correspondent, Category, Project and separator `/`; Q-03 closed.
- Revision 0.5: user refined format selection into all six classification orders plus a separately chosen single non-whitespace separator. Initial defaults are not yet confirmed.
- Revision 0.4: user selected predefined formats for `DefaultAccountName`; exact options and initial selection remain open.
- Revision 0.3: user confirmed per-LocalDb `DefaultAccountName` and no automatic renaming of existing accounts after classification renames. This supersedes the older whole-database-format wording in C.
- Source precedence: later explicit corrections supersede historical proposals. Synchronization is first-release scope. Multi-user administration is planned for version two.
- Approval: requesting user, 2026-09-27, current conversation: “I approve BRD. Lets start with TRD”. Applies to BRD 0.32, including its acceptance criteria and consolidated scope. Authorizes TRD drafting, not development.

| Key | Source/version | Decisions |
| --- | --- | --- |
| C | [Core discovery](001-personal-bookkeeping/discovery.md), Draft 0.1 | User decisions 2026-09-25–26: organization, transactions, currencies, templates, reports |
| S | [Synchronization discovery](002-synchronization/discovery.md), Draft 0.21 | User decisions 2026-09-26–27: ownership, offline work, conflicts, recovery, expiry |
| F | [First-use discovery](003-first-using/discovery.md), Draft 0.10 | User decisions 2026-09-27: startup, creation, additional devices, initial content |
| U | Current conversation, 2026-09-27 | First-use conclusion, consolidated drafting authorization and all subsequent BRD decisions through version 0.32 |

Table source references identify confirmed conversational decisions unless marked assumption, proposal or unresolved. Draft wording still requires review. Original BRD identifiers remain mapped below; discovery retains historical wording and corrections.

### Portable UI customization — confirmed 2026-10-10

Source: requesting user explicitly accepted portable settings beside the executable, one appearance-settings source, and version-one error-only recovery, then requested BRD/TRD updates and typed JSON loading. This targeted decision supersedes earlier Columns-popup, profile-based column storage and invalid-file fallback rules; it does not approve unrelated draft requirements.

- Users edit appearance settings in a text editor and restart the application to apply them. No per-grid Columns editor or competing saved column-width file is part of the target behavior.
- Appearance preferences include font size, row height, colors and named column widths. Dimensions use logical pixels and follow Windows display scaling.
- The editable settings travel with the portable application folder and remain separate from bookkeeping configuration and data. They do not synchronize.
- The distribution includes an original settings copy for manual restoration. Normal startup uses only the active file; updates preserve user edits.
- Missing, unreadable or invalid active settings show a clear error identifying the file and problem, and stop startup. Version one has no automatic fallback, repair, reset, or recovery buttons.
- Open settings file, Use defaults this time and Restore defaults are deferred to version two.
- Automatically saved window position and size remain separate runtime state; they must not override appearance or column settings.
- Acceptance: a valid edited file is loaded on the next startup; an invalid file prevents the normal workspace opening without modifying either settings file; a manually restored original file permits startup again.


## Executive Summary

The owner records personal finances using strict double-entry bookkeeping, works offline on registered devices and synchronizes through a cloud master. Version one serves the requesting user on Android and Windows desktop, with complete local copies. Current Setup covers Windows UI and local Master testing; separate installations may create or join different Master datasets. Azure Setup is next-iteration scope.

Current local Setup requires no internet or Login/Password. Remote Setup belongs to the next iteration. Ordinary local use requires neither internet nor sign-in. Pending synchronization recovery is an explicit access exception. Active transactions balance exactly after per-entry APr rounding; unbalanced drafts do not affect calculations.

Version-one business decisions are consolidated below. Backup/restore and credential changes/recovery are version-two scope. This review version presents acceptance criteria for approval; technical mechanisms remain for the TRD.

## Business Problem or Opportunity

The stated need is personal accounting with consistent double-entry records, multiple currencies, reusable transactions, classification-based reports and offline work across devices. The existing manual process, baseline effort and quantified benefits were not supplied; this draft does not invent them.

## Objectives and Success Measures

The measures below are proposed acceptance criteria for this personal prototype, derived from the confirmed rules. Approval of this version accepts these criteria. No productivity baseline or new performance/uptime target is asserted; the recorded functional outcomes, 30-second inactivity timeout and 7-day log retention remain measurable requirements. ROLE-002 accepts the results; test evidence is produced during later verification.

| ID | Objective | Measure/calculation | Baseline/source | Target/timeframe | Evidence owner/status |
| --- | --- | --- | --- | --- | --- |
| SC-001 | Start/reconnect bookkeeping | Observe successful setup, initial content and local access | F; baseline unknown | Proposed: every acceptance scenario in BC-001/BC-002 passes for first release | Requesting user; proposed |
| SC-002 | Preserve accounting correctness | Check exact-zero rounded active totals and exclusion of drafts | C; baseline unknown | Proposed: every accounting scenario in BC-003–BC-005/BC-007 passes; no active transaction violates exact-zero rule | Requesting user; proposed |
| SC-003 | Reuse data and obtain intended reports | Compare template results and report totals/selections with agreed examples | C; baseline unknown | Proposed: every acceptance scenario in BC-006–BC-008 passes for first release | Requesting user; proposed |
| SC-004 | Work offline and reconcile safely | Observe offline work, conflict results, recovery | S/F; baseline unknown | Proposed: every acceptance scenario in BC-009–BC-012 passes for first release | Requesting user; proposed |

## Stakeholders and Roles

| ID | Role | Responsibility | Source/status |
| --- | --- | --- | --- |
| ROLE-001 | Personal bookkeeping owner | Own data, use registered devices, manage transactions/reports and sync | C/S/F; sole application user in version one |
| ROLE-002 | Requirements decision owner | Resolve business questions and approve exact document versions | Requesting user; formal approval identity open; not another application role |

## Scope

### Module ownership and deferred functionality — confirmed through 2026-12-12

- Business owns Settings. Deliver Settings in a separate iteration after Setup. Administration remains reserved for future user and dataset management.

- Setup is part of the Synchronization client module (confirmed 2026-12-12). Setup owns the future Update functionality, including the deferred application/schema upgrade flow described below. Updates remain outside the current fixed-schema version.
- Synchronization owns the future Diagnostics functionality. Diagnostics implementation is deferred to a future version; its earlier requirements remain future scope rather than current-delivery commitments.
- Implementation-status input from the requesting user: `IDiagnosticsService` already exists as a contract, but has no implementation. This is recorded as user-reported status, not independently verified code-review evidence. This documentation change does not authorize implementation.

### Earlier delivery increment: Business UI — confirmed 2026-10-08

Historical delivery scope: the November 2026 request explicitly resumes Reporting requirements and TRD drafting. The deferral below describes the earlier Business-only increment, not a restriction on the current Reporting work. No new implementation authorization is inferred.

Prerequisite confirmed 2026-10-08: first align the existing persistent models, Business behavior, DAL and initial SQL/seed scripts with the accepted requirements, including ReportGroup and LocalConfig naming changes. Complete this backend alignment before starting the WinUI flow.

This increment completes the Windows Business flow using an existing, initialized, usable Local database. The user reports that the Business service layer is implemented. The current work connects that layer to the agreed WinUI interface; it does not restart discovery of already confirmed UI behavior.

1. Start the WinUI application and open the existing Local database without local-work authentication. Show Ledger with the newest 300 transactions, initially without an account filter.
2. Browse/filter the Ledger and add, edit, duplicate, delete or create transactions from templates using the established modal editor, validation and balancing rules. Account-filtered rows expose the account balance under the existing cumulative-amount rules.
3. Manage Accounts, Correspondents, Categories, Projects and Templates, including their groups, through the agreed trees, editors and pickers. Manage Currencies and exchange rates. Apply the existing selection, favorites, search, move, reorder and main-window-only merge rules.
4. Save through Business services, refresh affected views and preserve selection as already specified. Canceling a calling editor does not undo separately saved catalog changes. Close editors and exit using the agreed unsaved-change behavior.

Administration, Synchronization, Reporting and Setup are deferred from this increment and its discussion. Their existing decisions remain requirements for later increments. Reports, Synchronization, Settings and Help commands are unavailable in this increment. Database creation/registration, migration workflows and configuration editing are outside this flow; the supplied database already satisfies the required schema and initialization preconditions. Business still reads existing configuration for precision, account naming and balancing behavior.

Further discussion is limited to concrete Business integration gaps or contradictions encountered during implementation. Do not reopen settled UI choices or continue question batches for deferred domains. This scope decision is not approval of the entire BRD/TRD and does not remove future product requirements.


### In Scope

- Current local test Setup only: create a Master or connect an independent client installation to a selected Master; one associated LocalDb per installation, with multiple Masters allowed in the testing root (user decisions 2026-12-09).
- Android and Windows desktop, ordinary offline use without sign-in (S/F).
- Six hierarchies, including ReportGroup for saved reports, accounts, classifications, currencies and rates (C/U).
- Manual transactions, incomplete or unbalanced drafts, duplication, transaction templates, group merging (C).
- On-demand balances and configurable saved reports, pre-run date selection with shortcuts, and saving generated results (C/U).
- First-release synchronization of all business data, conflict priority subordinate to validity, deletion propagation, recovery and latest-attempt reporting (S).

### Out of Scope

- Collaborative ownership of a master dataset; standalone offline-created books linked to cloud later (S, rejected).
- Unrequested automatic balancing adjustments, tolerance-based balance acceptance, field-level conflict merging, interactive per-conflict decisions (C/S, rejected).
- Account/Account Group report filters, drill-through and separate positive/negative subtotals (C, excluded).
- Future work is listed under Deferred Requirements. Backup/restore is deferred to version two; Azure-side-only backup/restore is the proposed direction.

## Current and Target Business Process

- Current process: not documented; product is defined from the owner's stated needs.
- Target: open existing local bookkeeping offline or complete Setup against the selected Master; organize data; record balanced activity or save incomplete or unbalanced drafts; reuse templates; calculate reports; synchronize when requested/configured; complete required recovery/replacement before accessing affected data.
- **Open/editing mode** uses a readable existing LocalDb offline. **Setup mode** applies when LocalDb is missing or critically corrupted. Local Setup lists Master Ids and offers Create / Connect / Exit without authentication; access errors use Retry / Exit instead. Schema upgrades are future scope.
- Current Setup behavior is defined by BR-001–004 and BC-001/002. Q-13–Q-16 distinguish current local behavior from future remote authentication/network behavior. Registration retry mechanics remain TRD work.

## Business Rules

### Ownership and first use

| ID | Rule | Source | Related IDs |
| --- | --- | --- | --- |
| BR-001 | One owner per Master dataset; multiple Masters may exist. Current local test Setup associates one LocalDb with each installation. Cloud Setup allows multiple Local databases and Owners per installation, with one database open at a time. An Owner can use several installations and own several Masters. Each linked Local has one Owner, one Master and its own registration. Independent installations on the same computer may run simultaneously and create a Master or connect to a selected existing Master. Reinstallation and Setup after corruption register a new Local copy; old registrations do not expire through inactivity. No direct device-to-device synchronization. | User Setup decisions 2026-12-09; S Ownership | BC-001, BC-002; FR-001, FR-002 |
| BR-002 | At startup, check that LocalDb exists, opens and exposes required configuration including MasterId; do not scan all bookkeeping data. Missing or critically corrupted LocalDb opens Setup. A valid existing LocalDb opens ordinary offline use, subject to synchronization recovery restrictions. File-lock/permission errors show Retry / Exit without Setup. An incompatible schema blocks startup. Show a message, preserve LocalDb and do not enter Setup. Update is deferred. Single-instance activation is scoped to the installation folder. | User Setup decisions 2026-12-12 | BC-001, BC-002; FR-001, FR-002 |
| BR-003 | Current local Setup lists Master Ids and offers Create / Connect / Exit without credentials. Connect requires selection and checks Master usability. If the selected Master has an incompatible schema, ask the user to update the application and return to the Master list. Create is allowed even when other Masters exist; it opens a separate creation popup requiring base currency and precisions under BR-017. Back/X/Esc reopen the list; creation fields reset on reopening. Root-access failures show Retry / Exit and disable Create/Connect; no Refresh command. Failure before LocalDb installation returns to Setup for a user-selected Create or Connect, without automatic retry. Acknowledgement failure after installation preserves LocalDb and uses synchronization recovery without Setup or new registration. Failed creation removes only its incomplete Master folder; cleanup failure also reports its path. If registration or download fails after successful Master creation, preserve that Master and reopen Setup without preselecting a Master. The user chooses manually. Complete setup only after obtaining a usable registered LocalDb. After corruption, replace/delete the damaged file only after successfully obtaining its replacement, without backup. Progress/cancellation and initial content follow the Setup section and BR-004. | User Setup decisions 2026-12-13 | BC-001, BC-002; FR-001, FR-002 |
| BR-004 | Initial content: six required roots, selected base currency at rate 1, and one account initially named Rebalancing in the Account root group using base currency; no transactions. The permanent fixed-identity account is used for balancing and cannot be deleted. Other currencies added later. Base currency is immutable. | F Initial content; C Currency; U ReportGroup clarification 2026-10-05 | BC-001; FR-001 |
| BR-005 | Local work requires no account. Cloud v1 selects the account by the Local being synchronized. Several Locals can share an account. No Sign Out action or local database password is planned for v1. Cloud v1 uses Microsoft Entra External ID with verified email and Email OTP only. Microsoft controls session and token lifetimes. DEHB imposes no fixed 90-day sign-in schedule and issues no synchronization token or per-Local secret. For every protected cloud operation identify the authenticated Owner and check the applicable entitlement. Only that Owner may access an existing Master. For registered copies require an active Local registration belonging to that Master. Reject cross-Owner access even when a modified client supplies valid identifiers. A Local key identifies a registration and does not prove which device sent a request. The Owner accepts the risk that impersonating another registration within the same Master can affect shared data. On authentication failure or cancellation, preserve Local data, registration and pending work. Require the original Owner before resuming synchronization. A network failure alone does not revoke access. Configure the Master URL in a local configuration file; version one has no UI editor for that address. Read this URL at startup; configuration-file changes require an application restart. If the URL is missing or invalid, show a configuration error when synchronization is requested; existing local work remains available subject to the normal recovery rules. Require HTTPS for remote Master connections, allowing HTTP only for localhost development. Never send a cached access token to a different Master address. Changing the Master address requires login again while preserving the local database and pending changes. After reauthorization to a different server address, verify that the server MasterDatasetKey matches the existing Local copy. A matching email alone does not permit merging into another dataset. Each local copy contains complete business data. Configuration has two scopes: System settings synchronize with master; Local settings do not synchronize and survive local-copy replacement. AmountPrecision and RatePrecision belong to System and govern calculation and display; no separate display-precision setting exists. `DefaultAccountName`, the Add currency naming option, sync trigger and conflict priority belong to Local. | User-confirmed cloud v1 and existing configuration rules | BC-002, BC-009–BC-011; FR-002, FR-009–FR-011 |

### Organization, accounts, currency and accounting

| ID | Rule | Source | Related IDs |
| --- | --- | --- | --- |
| BR-006 | Accounts, Categories, Projects, Correspondents, Templates and Reports each have exactly one root hierarchy; ReportGroup is the report hierarchy group type. Every element belongs to a group of its own type. Roots may directly contain elements; cannot be edited, renamed, moved or deleted. | C Legacy/Groups; U ReportGroup clarification 2026-10-05 | BC-003, BC-008; FR-003, FR-008 |
| BR-007 | Rearrange non-root groups/elements within type, even if used. Reject cycles including merge into descendant. A non-root group may merge into its parent, another ancestor or the root; the root remains forbidden as merge source. Delete only groups without children/elements. Merge moves source children/elements to destination, resolves collisions and deletes empty source. | C Groups; U clarifications | BC-003, BC-008; FR-003, FR-008 |
| BR-008 | Trim names; reject empty; compare case-insensitively. Group names unique among siblings; element names unique in their group except Account and Report duplicates allowed. Group/element scopes are separate. Reject individual forbidden collisions; bulk collisions repeatedly append `_1` to incoming name, retaining destination names. | C Names/Groups; U ReportGroup clarification 2026-10-05 | BC-003, BC-004, BC-006, BC-008; FR-003, FR-004, FR-006, FR-008 |
| BR-009 | Name is mandatory on named catalogs, groups and elements; existing uniqueness rules remain. Description is optional, visible and independently editable wherever descriptive text is supported. No Comment field remains. Currency has no Description; rates, templates and transactions retain optional Description. No hidden Template.Description and no automatic Name-to-Description copying on save. Omitting or leaving Description empty must not block saving. This does not add Name to transactions, rates or entries. | U clarification 2026-09-28 | BC-003–BC-006; FR-003–FR-006 |
| BR-010 | Account currency mandatory; Category, Project, Correspondent independently optional. Category is an activity; Project an investment/income purpose; Correspondent a person/legal entity. Historical reports use current account classifications. | C Legacy/Account lifecycle | BC-004, BC-007; FR-004, FR-007 |
| BR-011 | Account currency is selectable only during unsaved creation and becomes permanently immutable on the first successful account save, even before any transaction/template use. Canceling unsaved creation creates no account. Any transaction/template reference prevents account deletion, even at zero balance. Classifications used by accounts cannot be deleted. | C Account lifecycle; S Priority | BC-003–BC-006, BC-009; FR-003–FR-006, FR-009 |
| BR-012 | Each LocalDb has its own Local configuration value `DefaultAccountName`, e.g. `{Correspondent}/{Category}/{Project}`. User selects one of all six orders of Correspondent, Category and Project, and separately chooses a separator consisting of exactly one non-whitespace character. The separator textbox accepts at most one character. When focus leaves it or Save is clicked, replace empty or whitespace-only input with the default /. These choices determine the classification part of the format; arbitrary free-text format entry is not supported. Add an Add currency checkbox to the Local account-name preferences. When unchecked, generate the classification name alone, for example Store/Food/Life. When checked, append the account currency code in parentheses with no preceding space, for example Store/Food/Life(UAH) for an account in UAH. Apply this to every account currency, including the base currency. Add currency is initially unchecked. For the initial order and slash separator, the checked format is {Correspondent}/{Category}/{Project}({Account.CurrencyName}), using the account currency identifier shown in the user examples UAH/USD/EUR. Missing classifications keep their existing positions and separators; with all three empty, the checked slash format produces //(UAH) for a UAH account. It generates a default using classification short names; the naming preferences do not synchronize. Missing values retain positions/separators; all absent in slash format yields the valid classification part `//`. Account names are stored business values and synchronize normally. Allow manual override/Restore Default Name. Later classification renames or reassignment do not automatically change existing account names. Initial order is Correspondent, Category, Project; initial separator is `/`, producing `{Correspondent}/{Category}/{Project}`. Q-03 is resolved. | C Names; S Configuration; U clarification 2026-09-27 | BC-004; FR-004 |
| BR-013 | Currency ISO code unique among active currencies dataset-wide and immutable; a deleted currency does not block adding the same ISO code as a new currency with its own initial rate; Code, Symbol and EnglishName are read-only. Only Name is editable, with 1–6 characters after trimming; creation initializes Name to Code; Currency has no Description. Delete only non-base currency unused by accounts. Populate available currency choices from system culture/region information, using ISO currency symbol as Code, currency symbol as Symbol and English currency name as EnglishName, as in the user-provided example. Invalid region conversions are skipped. Available choices contain exactly one entry per ISO currency code. For repeated codes, retain the first returned EnglishName and Symbol; copy both into the saved currency as read-only metadata. Q-04 is resolved. | C Currency; U clarifications | BC-004; FR-004 |
| BR-014 | Currency requires positive initial rate. Base rate always 1, never overridden. Initial rate has hidden system-controlled old date; value editable subject to base rule; cannot be deleted. One ordinary rate per currency per calendar date (DateOnly, without timezone conversion); ordinary rates editable/deletable. Each rate, including the initial rate, may have its own optional Description. Currency itself has no Description. | C Currency/Precision | BC-004, BC-005; FR-004, FR-005 |
| BR-015 | Entry currency comes from account. Default rate is latest on/before the transaction calendar date in the current device/UI timezone with initial fallback. Stored entry rate independent of later rate changes. Non-base rate override allowed; Restore Rate reloads applicable current rate. Date changes do not alter stored rates automatically. | C Currency | BC-005, BC-006; FR-005, FR-006 |
| BR-016 | Confirmed transactions require at least two entries, each with an account. Drafts may contain any number of entries, including zero, and can be saved for later repair; there is no separate Draft entry-count limit. Every entry present in either state must be valid: it must have an existing account, a valid positive rate under BR-015/017 (base currency rate 1), and a numeric amount, including zero. An entry without an account or valid rate cannot be saved as Draft. Empty amount becomes zero; zero amounts and repeated accounts are allowed. Positive increases account balance and negative decreases it only when the transaction is Confirmed. Optional Description is transaction-level only. | U clarification 2026-10-01; C Transactions | BC-005; FR-005 |
| BR-017 | Base currency, Amount Precision (APr) and Rate Precision (RPr) are selected during dataset creation, stored in synchronized System configuration, and immutable afterwards. AmountPrecision (APr) governs amount and BaseAmount calculation and display; RatePrecision (RPr) governs rate precision for calculation and display. Input controls enforce these precisions; excess input received outside them rounds to the applicable precision using midpoint-to-even. Rates must remain positive after rounding. Numeric overflow rejects the operation with an error and unchanged data. APr and RPr each allow integer values 0 through 4 inclusive; defaults are APr = 2 and RPr = 4. Display amounts and BaseAmount using APr and rates using RPr. No separate DisplayDecimalPlaces setting remains. SQLite storage uses fixed four-decimal scaling as specified in TRD. | U clarification 2026-09-28 | BC-001/004/005/009; FR-001/004/005/009 |
| BR-018 | Calculate each BaseAmount = Amount × Rate rounded to APr using midpoint-to-even; sum those rounded values. Confirmed transactions require exact zero, with no tolerance. For any nonzero difference, offer Add balancing entry. Only on user click, append an entry using the permanent base-currency balancing account, Amount = negative current total, Rate = 1; recalculate and require zero. User may instead add an entry manually. The button has no small-rounding threshold and does not silently add entries or bypass other save validation. Initialization creates the permanent rebalancing account in the Account root group with the fixed BalancingAccountId and base currency. Users may edit its ordinary properties and move it, but cannot delete it or combine it into another account. There is no balancing-account selection in Settings. System configuration is read-only on Local after initialization. Manual balancing remains available. | U clarification 2026-09-28 | BC-005; FR-005 |
| BR-019 | Users select Draft, Planned or Confirmed. A complete, valid, exactly balanced save retains the selection; Confirmed is the default for new transactions. Planned and Draft contribute to no accounting balances, totals or reports. Any new or existing transaction may be saved as Draft when it has fewer than two entries or is unbalanced, including an edit of a previously Confirmed transaction. Every present entry must satisfy BR-016 and other date/numeric validation still applies. UI shows a persistent visible Draft warning until the transaction is fixed; fewer than two entries or imbalance alone does not disable Save; invalid entries still prevent saving. Drafts are unfinished work retained for future repair and contribute to no accounting balances, totals or reports. Saving a formerly Confirmed transaction as Draft removes its previous accounting contribution. Transactions may be deleted. Calculate balances/reports on demand using only Confirmed, non-deleted transactions. Draft synchronization remains governed by BR-029. | U clarification 2026-10-01 | BC-005, BC-007; FR-005, FR-007 |
| BR-020 | New occurrence defaults to now, editable. Duplicate copies accounts/amounts/rates/Description with time reset to now for review/save. Opening balances are ordinary balanced transactions; no opening-balance preset account created; the initialization rebalancing account is separate. | C Transactions | BC-005; FR-005 |
| BR-021 | Transaction time represents UTC, displays in device timezone; no separate timezone setting. Minimum 2001-01-01 00:00:00 UTC inclusive after local-input conversion. Ordinary DateOnly rate dates cannot precede 2001-01-01; initial date excepted. Rate lookup uses the transaction date in the current device/UI timezone. Report boundaries and calendar grouping use that same timezone, converted to UTC instants for timestamp filtering. | C Dates | BC-004, BC-005, BC-007; FR-004, FR-005, FR-007 |
| BR-022 | Template has group-unique Name, accounts/amounts and visible optional Description; each template entry needs an account. Empty, single-entry and unbalanced templates allowed. Applying opens a transaction for review with applicable rates and copied Description; persists only on Save. An incomplete or unbalanced applied transaction may be saved as Draft, including an empty or single-entry transaction, with the BR-019 warning. User may fix it now, save for later repair, or Cancel without saving. Creating a template from a Draft copies its valid account/amount entries; zero-entry and single-entry Drafts produce corresponding allowed templates. | C Templates; U clarifications 2026-10-01 | BC-006; FR-006 |

#### Account-name order choices (BR-012)

1. Correspondent, Category, Project
2. Correspondent, Project, Category
3. Category, Correspondent, Project
4. Category, Project, Correspondent
5. Project, Correspondent, Category
6. Project, Category, Correspondent

Initial order is **Correspondent, Category, Project** and initial separator is **`/`**. The selected single non-whitespace separator goes between positions, including empty positions. For example, Correspondent/Category/Project with separator `-` produces `{Correspondent}-{Category}-{Project}`. This is a generated default only; existing stored account names do not change automatically.

### Reports

Consolidated user decisions through 2026-12-07, reconciled on 2026-12-08 against TRD 0.275. BR-023–028 govern both Turnover and Balance reports. Historical alternatives are retained only in [Reporting decision history](history/reporting-decisions.md).

| ID | Rule | Source | Related IDs |
| --- | --- | --- | --- |
| BR-023 | Match Accounts using Category, Project and Correspondent selections: OR within each dimension, AND between dimensions. Include Unassigned only when selected. New filters start unchecked; an empty dimension produces No matching data with a generic warning such as "One of the filters selects nothing", not an unrestricted query. The warning need not identify the dimension. Save with empty selections is allowed. Only Confirmed, non-deleted transactions contribute. Historical reports use current Account classifications. | C; user confirmations through 2026-11-19 | BC-007; FR-007 |
| BR-024 | Selection inherits the nearest explicit ancestor state, default unchecked; explicit elements/subgroups override it. Checking/unchecking a group resets its subtree choices. Show partial selection with a minus mark. Each filter popup has All and Unassigned checkboxes above the treegrid and retains a Root checkbox in the tree. Root selects or clears all tree groups/elements without changing Unassigned. All selects or clears both the entire tree and Unassigned. Unassigned can also be toggled separately. All is indeterminate when the combined tree/Unassigned selection is partial; clicking indeterminate All selects everything. No separate Select all/Clear all buttons. | C; user confirmations | BC-007/008; FR-007/008 |
| BR-025 | Re-evaluate saved identities against the current hierarchy without rewriting them on read, Run or hierarchy changes. Ignore missing identities until editor Save; a returning identity resumes its stored choice. Every editor Save, including rename-only edits, rebuilds all three selections, removes missing IDs and redundant overrides, and preserves valid selected empty groups. Cleanup retains group inheritance, not a snapshot of members. Removing an override means future moves follow inherited selection. Report references do not prevent otherwise valid deletion. | User confirmations 2026-11-16/19 | BC-008; FR-008 |
| BR-026 | Type is Turnover or Balance; Grouping is Category, Correspondent or Project; Period is Day, Week, Month or Year. Defaults: Turnover, Category, Month, current calendar month dates. Optional saved From/To resolve as specified below. Calendar dates use device-local timezone; weeks are Monday–Sunday. Clip first/last periods to the effective range. Estimate large reports using date difference divided by 1/7/30/365, and warn above 60 during Run before attempting to save changed dates or calculating results; editor Save never requires this confirmation. This is not a hard limit and ignores actual rows and hiding. | User confirmations 2026-11-18/19 | BC-007; FR-007 |
| BR-027 | Classification elements form separate tables; there are no classification group subtotals. Use the same currency columns everywhere, from matching Accounts plus base currency, in catalog order. Signed net movements only. Turnover sums historical entry Amount/BaseAmount; Balance values currency balances at each reporting date. Detailed calculation and empty-row rules below are binding. No transaction drill-through or automatic FX revaluation entries. | User confirmations 2026-11-18/19 | BC-007; FR-007 |
| BR-028 | Organize saved definitions in ReportGroup using shared catalog/group/favorite/order rules. Save settings, not calculated results. Name defaults to yyyy-MM-dd HH:mm:ss, is nonblank after trimming and may duplicate. Editor Save/Cancel and date-only Run are distinct. New reports must be saved before Run. Remembering Run dates is best effort and must not prevent an otherwise valid calculation. Show read-only results and export CSV; deleting a definition after confirmation never deletes bookkeeping data. | C; user confirmations through 2026-11-19 | BC-007/008; FR-007/008 |

#### Effective dates and period limits (BR-026)

- Saved dates remain optional and inclusive. Resolve blank From to the first device-local date containing an eligible entry for any matching Account, shared across all tables; opening balances are then zero. Resolve blank To to today in device-local time. Do not persist these automatic dates: resolve them for each calculation. Capture device-local today once at calculation start. A day change after preparation does not trigger a new confirmation or force the calculation to use the preparation date.
- If no matching eligible history exists, return No matching data without generating periods. An unresolved automatic From is shown as — in UI results and as - in CSV Range, for example from - to 2026-12-31. If automatic From exceeds To, return No matching data without a size warning. Explicit From > To is a validation error disabling Run/Enter.
- Opening balances precede effective From. Closing/end-date balances include the entire date: use the next local midnight as an exclusive boundary. Earlier history remains relevant to balances even when it is outside the report range.
- For July 15–December 15 monthly reports: opening valuation date is July 14; period ends are July 31, August 31, September 30, October 31, November 30 and December 15. Rates use those actual valuation dates, not an unclipped future period end.
- Estimated periods = (effective To − effective From).Days / divisor, with Day=1, Week=7, Month=30, Year=365. During Run only, above ReportMaxPeriods=60, require explicit acknowledgment before continuing. Editor Save does not request this confirmation. The first Run performs preparation; if the estimate exceeds the threshold, keep the popup open, show the warning at the bottom and replace Run with Run anyway. That button explicitly authorizes proceeding. Changing either entered date resets the button to Run and invalidates the previous acknowledgment state; do not prepare automatically after each date change. Until acknowledgment, saved dates remain unchanged. Cancel closes without saving. This approximation never replaces calendar grouping.

#### Currency balances and table inclusion (BR-027)

- Obtain one last eligible entry per matching Account before each exclusive balance boundary, including the last occurrence of a repeated Account within a transaction, under the existing accounting order. Its CumulativeAmount is the Account balance; absent predecessor means zero. Sum these balances by classification and currency.
- Currency membership comes from matching Accounts, not only in-range entries. Always include base currency. Keep zero cells for unused currencies in a classification. Distinct identities with identical names remain separate; show names without ancestor paths. Classification tables follow catalog order, Unassigned first when included; dates are chronological.
- Omit a classification with no eligible history, or zero opening balances in every currency and no in-range entries. Keep a classification with nonzero opening balance even without in-range entries, and keep periods with entries whose signed net sum is zero. Opposite-currency values must not disappear merely because their base valuations cancel.
- The combined table sums corresponding classifications by date/period and currency, including balances without in-range movement. If no classification tables remain, show No matching data without a combined table or Rates table.

#### Turnover report (BR-027)

- Each period/currency cell sums eligible entry Amounts for that classification and clipped period. All (Base) sums the same entries' historical rounded BaseAmounts; no Currency rates lookup or period-end revaluation is used.
- Layout: Opening Balance; period rows; Total Turnover; Closing Balance. Opening/Closing use original-currency balances only, with blank All (Base) cells. Total Turnover sums period movements in each currency and All (Base), excluding supporting balances. Per currency, Closing Balance = Opening Balance + Total Turnover.
- Turnover Week/Month/Year uses separate Start and End columns, not a combined Period range column. Turnover Day uses one Date column. Show actual clipped boundaries for partial periods. In the two-column UI and CSV layouts, Open.Bal., Total and Clos.Bal. labels appear in End on their respective rows; Start remains blank and the cells are not merged. In the single-column layout, labels occupy Date. Balance uses one Date column under its rules below.
- Hide empty periods defaults off and is saved in the definition. Off shows all periods. On omits rows with no matching entries in that classification; net zero with entries is not empty. A classification with an opening balance and no movement retains Opening Balance, zero Total Turnover and Closing Balance. The combined table omits a period only when no included classification has matching entries for it.
- Follow individual tables with All Categories, All Correspondents or All Projects. There is no Rates table.

#### Balance report (BR-027)

- Layout: Opening Balance, then a row for every requested period end, including periods without movement. Date shows the actual end date only, not month/week names. Day gives one row per day. The Opening Balance label has no appended date.
- Sum Account balances by currency for each classification/date. Multiply each currency total by its rate, round each converted total to AmountPrecision using midpoint-to-even, then sum into All (Base). Apply the same rule to opening valuation. The combined All (Base) sums already-rounded classification All (Base) values; do not independently reconvert the combined currency totals.
- Rates are the latest available on or before the valuation date, with initial-rate fallback and base rate 1. Opening uses the day before effective From. Balances in original currencies can remain unchanged while All (Base) changes because rates changed. Do not derive base closing valuation by adding historical base turnover to base opening valuation.
- The combined table adds balances across classifications at each date, not across dates. After it, show Rates with Date and non-base currencies in report order, covering opening and every balance date. Omit Rates when only base currency is included. Hide empty periods does not apply to Balance.

#### Results and export (BR-028)

- Results have exactly three regions. Configure the fixed heights of the top header and bottom footer in the portable JSON appearance settings. The same JSON settings provide two editable background colors: one shared by the top and bottom regions, and a separate color for the middle region. Users may set them equal for a uniform background or different to visually distinguish the fixed regions from the scrolling content. Apply them through the existing appearance-settings load-on-startup behavior. The fixed-height top contains one shared column header for classification and combined tables. The middle scrolls and contains metadata followed by classification tables, the combined table and applicable Rates. The fixed-height bottom remains visible, with errors/warnings in red on the left and Close/Export anchored at the bottom right. Long messages do not increase its height; full text is available in a tooltip.
- At the start of the middle region, show metadata as a two-column table without a header or visible borders: label left, value right, one item per row. Order: Name, Range, Type, Period, Grouping, Empty rows. Name is the saved report name captured with the calculated result; subsequent UI/CSV display uses that captured name. Range contains effective From and To together (from ... to ...), with unresolved From shown as an em dash. Show Empty rows only for Turnover: visible when Hide empty periods is off, hidden when it is on. Omit this metadata row for Balance in both UI and CSV; Balance never hides periods. Do not add filter summaries. Metadata scrolls with the middle region.
- Classification and combined sections have a single-line title followed by rows without repeated column headers. Rates remains last with its own header, scrolling vertically with the table. All tables are sequential; no tabs or expand/collapse. Long section titles use horizontal scrolling without wrapping. All data columns, including dates, scroll horizontally together; there are no frozen data columns. Keep the top header horizontally aligned with table columns; top/footer regions stay visible during vertical scrolling. Use signed amounts, configured precision and bold totals. Results are read-only; Export performs CSV export.
- In UI and CSV, display opening balance, total turnover and closing balance row labels as Open.Bal., Total and Clos.Bal., respectively. This changes presentation only, not row meaning or calculations. In two-date-column Turnover CSV tables, put these labels in End and leave Start empty; in single-date-column tables put labels in Date.
- For an empty result, display No matching data in the table area. Retain metadata in the scrollable middle region and the shared column header at the top; show warnings separately in the bottom panel.
- Report tables always align left and retain configured column widths; do not center or stretch them to fill a larger window. Metadata stays within table width; a clipped single-line metadata value has its full text in a tooltip. Data tables have thin horizontal/vertical cell borders in a JSON-configured color; metadata has no borders. Dates/text align left, numbers right, and headers follow their data type; text is vertically centered. Numeric overflow uses ellipsis and a full-value tooltip without changing width or font size.
- Configure report rowHeight and fontSize in portable JSON. Use a hardcoded sans-serif font; titles/column headers and totals are bold at the same font size. Honor rowHeight exactly, including internal borders/padding, without automatic fitting. A section title and each inter-section gap use one rowHeight; Rates headers use rowHeight. Metadata labels use the date-column width and values use the remaining table width. Detailed keys, initial values and section virtualization are defined in TRD; these affect presentation, never calculations or exports.
- Reporting errors and warnings use bottom areas throughout its editor, runner and results. Configure date/period column width and one common width for all amount and rate columns, including All (Base), in the portable JSON appearance settings. Use horizontal scrolling when needed. Turnover Week/Month/Year retains separate Start and End columns; Turnover Day and Balance have one Date column. Do not combine Start/End into a Period range column.
- CSV uses the same metadata labels and order as UI: Name, Range, Type, Period, Grouping, Empty rows (visible/hidden, Turnover only). Each metadata item is a two-column label/value row without a header. Range is from yyyy-MM-dd to yyyy-MM-dd, with a literal - for unresolved From. Neither calculation warnings nor UI save/export warnings are CSV data. CSV retains the classification/combined/Rates sequence. Each table has a title and its own column headers; separate tables by an empty row. Empty export retains metadata and column headers, without data or a No matching data row. Technical text is English; stored business text is not translated.
- Default filename is {Type}_{Grouping}_{Period}_{yyyyMMdd_HHmmss}.csv using device-local export time. A standard Save dialog allows filename/location changes. Existing files are never overwritten: append _1, _2, etc. before .csv on a collision. Write directly to the chosen permanent file. If writing fails, retain the partial file and show the error with its actual full filepath; no automatic deletion or retry. Keep results available for manual retry without recalculation. While export runs, disable repeat Export and closing through Close, × or Esc. CSV encoding and escaping remain technical requirements in TRD.
- Invalid saved instructions show an error and leave the definition unchanged. If calculation fails after successful date saving, preserve those dates and return to the list with an error. Export failure keeps results available and allows retry without recalculation.

### Synchronization, recovery

| ID | Rule | Source | Related IDs |
| --- | --- | --- | --- |
| BR-029 | Synchronize all business data including drafts/saved reports and System configuration bidirectionally; exclude Local configuration. Whole entity content is selected; transactions/templates include all entries, with no field/entry merge. Catalog ordering is synchronized separately: locally flagged Order changes win independently of content priority. One-sided content changes propagate regardless of priority. Both-sided content changes use Local/Master priority even if values match, except that an incoming change from the Local that produced the current accepted entity revision wins over that Local's earlier change. Business validity still overrides priority. Default Local; preference is local. | S Scope/Priority; U clarifications | BC-009; FR-009 |
| BR-030 | Business validity overrides priority. Restore required accounts/currencies/groups/ancestor chains. Preserve account currency immutability, references, accounting and hierarchy rules. Resolve silently where valid; report corrections. If no valid resolution exists, explain issue/remedy and record diagnostics. Combined-case mechanics are TRD analysis under these rules (Q-11). | S Priority/Dependencies | BC-009, BC-012; FR-009, FR-012 |
| BR-031 | Same-ISO currencies merge into one, remapping account use; differing values follow priority. Same currency/date rates resolve by priority. Distinct conflicting unique names remain separate: retain preferred name, repeatedly suffix other `_1`. Correct hierarchy cycles preserving preferred valid hierarchy; report. | S Uniqueness | BC-009; FR-009 |
| BR-032 | For deletion cleanup, exclude registrations until their first acknowledgement (user decision 2026-12-12). Every copy that has completed its first acknowledgement must acknowledge the deletion before permanent removal. Skip deletion cleanup if no Local has completed its first acknowledgement. Inactive copies that have previously acknowledged remain included, and inactivity alone never permits registration removal or deletion-marker cleanup. Local deletion permanent after successful confirming sync. Failed/cancelled attempts retain pending deletions, subject to recovery. | S Deletion | BC-009–BC-011; FR-009–FR-011 |
| BR-033 | Delete-versus-edit follows priority only if business rules allow. Restore protected dependencies regardless of priority. If master merged/deleted a group but offline copy added an item there, restore group and keep new item there; report restoration. | S Deletion | BC-009; FR-009 |
| BR-034 | Exactly one trigger: manual only (default), on start, on exit. Saving a changed trigger does not start synchronization immediately; on start applies at the next launch and on exit at the next actual exit. Sync button always available. The manual action is labeled Sync now when Ready and Retry recovery when Recovery required. Both open the same modal progress popup showing the current stage, including waiting for the server, with Cancel. Cancel, Esc or the popup X requests cancellation; keep the popup open until the service finishes handling cancellation, then close it. No editing during sync or waiting. One sync per master at a time; inform waiting user, allow Cancel, no queue-wait limit. | S Triggers; U UI clarification 2026-10-05 | BC-009; FR-009 |
| BR-035 | General connectivity rule: user-initiated network actions may start on any available internet connection; automatic network actions require Wi-Fi to start. Remote initial setup is manual, so Wi-Fi or mobile data is allowed; current local Setup needs no network; the same applies to manual sync, recovery and Download. Retain the previously agreed behavior that automatic sync/recovery started on Wi-Fi may continue over mobile after Wi-Fi loss. After automatic startup synchronization, proceed to Ledger only when business access is allowed, after closing any required result popup under BR-043. Startup failure/cancellation permits ordinary offline work except pending recovery. Failed/cancelled automatic exit sync shows the latest-result summary with Retry / Exit / Cancel exit. Retry starts synchronization or required recovery again; Exit closes the app; Cancel exit cancels the exit request and keeps the app open. Pending recovery continues to block business access. Closure retains unsynced work without an inactivity deadline. No later-Wi-Fi automatic retry agreed. | S Triggers; U general rule 2026-09-27 and UI clarification 2026-10-05 | BC-001, BC-002, BC-009–BC-011; FR-001, FR-002, FR-009–FR-011 |
| BR-036 | Stop after 30 seconds communication inactivity, not total duration. Incoming data/still-working responses reset timer. Healthy queue wait unlimited. Cancel/timeout obey pre/post-publication rules. | S Timeout | BC-009, BC-010; FR-009, FR-010 |
| BR-037 | Skip business transfer only when neither side changed since last completed sync. Changed master data downloads even with no local changes. Successful no-change sync records acknowledgement without starting or renewing an expiry period. | S No changes | BC-009; FR-009 |
| BR-038 | Before master publication, failed attempts preserve original business data and outgoing local changes. After publication, local failure does not undo master results. Resolve uncertain outcome before replay/discard of outgoing changes; never apply same batch twice. If unreachable, preserve pending state without claiming success/rollback. | S Recovery | BC-010; FR-010 |
| BR-039 | Recovery obtains latest published master including later device changes, not original interrupted result. Block all local business access/viewing/reports while pending. Attempt on startup regardless of trigger, subject to Android Wi-Fi rule; manual recovery available. Failure/cancellation leaves access blocked. | S Recovery | BC-010; FR-010 |
| BR-040 | Confirm receipt of revision actually installed; repeat lost confirmation without duplicate business application. Interrupted downloads restart from beginning. Do not discard possibly unreceived outgoing changes while outcome uncertain. | S Recovery | BC-010; FR-010 |
| BR-041 | Local copies and registrations have no inactivity expiration. Users may merge at any time after authorization and schema validation; preserve pending changes regardless of elapsed time. | User decision 2026-10-22 | BC-009, BC-010; FR-009, FR-010 |
| BR-042 | Retired 2026-10-22: expiry-triggered disposal and replacement are removed. Inactivity must not delete Local data or force a new registration/download. | User decision 2026-10-22 | Former BC-011 / FR-011 retired |
| BR-043 | Latest result opens a read-only modal popup for the latest sync report, with a Save to file button exporting the displayed summary to a TXT file. After a manual synchronization attempt ends, close progress and automatically open this summary for success, failure or cancellation. For automatic startup synchronization, show the summary after failure or cancellation, or if conflicts or corrections occurred; routine success proceeds to Ledger under BR-035. After successful automatic exit synchronization, routine success closes the app; if conflicts or corrections occurred, show the summary with Save to file available, and closing the summary completes exit. After failed or cancelled automatic exit synchronization, show this summary with Retry / Exit / Cancel exit under BR-035. Keep only latest attempt until app closes, including recovery. Show conflicts/corrections/errors and received local changes by type and created/updated/deleted counts; omit zeros/uploads. Write detailed diagnostic logs for critical unresolved failures to a log folder. Retain logs for 7 days, then automatically clean them up. Exact platform-specific folder paths belong to technical design. No Share/Export diagnostic logs action has been selected. Q-12 is resolved at business level. | S Report; U clarifications | BC-012; FR-012 |
| BR-044 | First release supports favorite flags on currencies, groups and grouped elements (accounts, categories, correspondents, projects, templates, reports), with user filtering by favorites. IsFavorite defaults to false for newly created items. Favorite changes synchronize as ordinary entity content and use configured conflict priority. All six root groups always have IsFavorite = false and cannot be marked as favorites. Favorites filtering retains non-favorite ancestor groups, including the root when needed, only as navigation paths to favorite descendants. Ancestors remain non-favorites; showing a navigation path does not change any favorite flags. Opening a favorite group with the filter active still shows only favorite descendants and necessary ancestor navigation paths; it does not reveal all children. Favorite status does not cascade to descendants. | U clarification 2026-09-28 | BC-003/004/006/008/009; FR-003/004/006/008/009 |

## Main Navigation

Confirmed by the requesting user in this chat, 2026-10-04. The left navigation panel is docked on Windows and opens as a popup panel on Android.

| Group | Commands, in display order |
| --- | --- |
| Daily work | Ledger, Reports |
| Catalogs | Accounts, Correspondents, Categories, Projects, Templates, Currencies |
| Application | Synchronization, Settings, Help, Exit |

Accounts and Templates belong to Catalogs. Selecting a currency shows its exchange rates within the Currencies screen. These navigation choices organize existing capabilities; they do not change bookkeeping rules. Related capabilities: BC-003–BC-009 and BC-012. Help uses a PDF with pictures, to be written later, with modal Help/About dialogs and offline guide access under Help and About.

### First-start setup — dialog

Consolidated user decisions through 2026-12-09; related capabilities BC-001/002 and requirements FR-001/002, under BR-002/003/017.

Current Setup decisions — 2026-12-09. These override conflicting earlier Setup assumptions; unresolved choices remain unapproved:

- Define shared business behavior, with UI scope limited to Windows. Technical delivery input: Business layer; support local and remote Master, delivering local operation first and Azure in the next iteration. The earlier unconditional internet requirement applies to remote access, not local Master operation.
- Setup offers creation and attachment when LocalDb is absent from this installation folder or is critically corrupted. Latest user correction, 2026-12-09: critical corruption can prevent reading MasterId, so launch Setup rather than the application in that case. This supersedes the earlier existence-only rule and the same-day requirement to expose Download from an application opened with critical corruption (BR-002, BC-002/FR-002). Startup checks that LocalDb can be opened and its required configuration, including MasterId, can be read; it does not perform a full validation of all bookkeeping data. An existing LocalDb passing this check opens the application; Download remains in the Synchronization menu under its existing rules. File locks and permission failures are not corruption: show the error with Retry / Exit and do not enter Setup. Retry repeats the startup check.
- Independent application copies may run simultaneously on the same computer. Each copy without LocalDb can create a new Master or attach to an existing Master. Single-instance behavior is scoped to the installation folder: another launch from that folder activates its existing window. This supersedes machine-wide single-instance behavior. It does not establish support for switching multiple datasets inside one initialized copy.
- Refresh already has a business rule: Download without pending Local changes, confirmed on 2026-10-22. The user's suggestion that implementation is missing is unverified.
- Master selection uses its dynamically generated Guid for both local and Azure variants. Multiple Master datasets may coexist in the configured location; a fresh installation may create another Master even when others exist. This supersedes the earlier single-Master-per-deployment restriction and automatic attachment based only on Master existence (BR-001/003, BC-001/002, FR-001/002).
- The folder variant is for testing only; production uses Azure. Local access requires no Login/Password and immediately lists the Master databases in the configured test root. Technical input supplied by the user: the root is hardcoded as `C:\Server`, with Master folders named `Master_<MasterDatasetKey>`.
- The current iteration delivers local Setup and Master listing only. Azure, its Email OTP authentication and available-Master listing follow together in the next iteration. Local access remains without credentials. The current list displays Id only. A future release will also display each Master’s creation date.
- Independent copies mean fresh client installations or unpacked installation ZIPs, not duplicated initialized LocalDb files or registrations. For example, `C:\WinUI` has its own associated LocalDb after creating a Master; a fresh `C:\WinUI2` may attach to that Master or create a different one. Each installation keeps its own associated LocalDb in its installation folder. Example Guids are illustrative, never fixed values.
- Local Setup presents available Masters without authentication and permits creation or attachment. Creation settings, failure handling and the requirement for a usable LocalDb remain applicable. Unknown creation outcomes concern the attempted new Master, not whether any Master exists in the root.
- If `C:\Server` does not exist, automatically create it and display an empty Master list. If the root cannot be created or read, show the error with Retry / Exit and disable Create / Connect. Failure is not confirmed absence of Master databases; Retry repeats root access and list loading.
- Initial local Setup shows the Id list and Create / Connect / Exit buttons. Connect is enabled only after selecting a Master and successful root access. Create remains available when other Masters already exist, subject to successful root access. The user withdrew Refresh as unnecessary for this iteration; reopening Setup reloads the list. This supersedes its earlier same-day acceptance. Retry after a root-access failure remains available.
- Build the local Master list from folders matching `Master_<MasterDatasetKey>` that contain `master.db` (clarified 2026-12-10); check whether the actual MasterDb is usable only during Connect. If the selected MasterDb is corrupted or has been deleted, show the error and return to Setup without creating LocalDb.
- If Master creation fails, automatically delete the incomplete Master folder created by that attempt. This does not authorize deleting an existing Master or a successfully created Master whose subsequent LocalDb download failed. If cleanup also fails, show the cleanup error with the affected path in addition to the creation error, then return to Setup.
- Current-version boundary, explicitly confirmed 2026-12-09: database schema is fixed and application/schema updates are not part of this version. All upgrade-flow, cross-version conversion, factory/plugin and application-to-schema mapping ideas are deferred to the next version in the section below. They do not change the current synchronization implementation or require implementing upgrades now. Schema incompatibility is distinct from corruption and does not itself authorize Setup or data deletion.
- If registration succeeds but obtaining LocalDb fails, return to Setup. The user chooses whether to connect to an available Master or create a new one; do not force automatic continuation with the previous selection. Preserve any successfully created Master. A same-session retry for the same Master after a failed or cancelled Download reuses the registration identity as specified in the TRD.
- When critical LocalDb corruption triggers Setup, show only a message that the local database is corrupted and continuing is impossible, together with the existing-Master list and the option to create a new Master. The proposed additional warning about replacement and lost unsynchronized changes was not selected. This wording does not change the confirmed replacement/deletion behavior below.
- After successful acquisition of the replacement LocalDb, delete the damaged LocalDb rather than retaining a backup. This records the user's selection of deletion from the previously offered replace-after-success option; no earlier deletion is authorized. Unsynchronized content from the damaged file is not preserved by this replacement.
- Setup after corruption registers a new Local copy, including when the same Master is selected. It does not reuse the damaged copy's Local registration. The existing no-inactivity-expiry rule for old registrations remains unchanged.
- LocalDb access-error handling and Master-root errors were confirmed by the user on 2026-12-09. Manual list Refresh was subsequently rejected. The earlier unanswered proposal to allow ordinary Download to discard potentially unsynchronized changes was not accepted; corruption recovery is the separate Setup flow above.

- Selecting Create in the local Master list closes that Setup popup and opens a separate creation popup with the currency/precision fields and Create / Back buttons (user correction, 2026-12-09). Creation starts only when Create is submitted with valid required input. Before an operation starts, Back, X and Esc close the creation popup and reopen the Master list without exiting the application. Reopening creation resets its fields to initial defaults; do not retain previously entered creation settings. This replaces the earlier same-dialog creation step and input-retention behavior for this navigation. Running-operation cancellation remains governed separately.
- New-Master creation requires a base-currency picker and amount/rate precision combos. Base currency is initially unselected and must be explicitly chosen. Each precision combo offers 0 through 4 inclusive; defaults are amount precision 2 and rate precision 4 under BR-017. Existing-Master attachment uses downloaded System configuration.
- If the result of a creation attempt is unknown, resolve that specific attempt before retrying it to avoid duplicate creation. Do not equate the existence of another Master with success of the attempted creation; retry identity and resolution belong to TRD.
- Creation/attachment uses a modal progress popup showing the current stage and Cancel. Setup stays blocked while the operation runs; cancellation keeps progress open until the service handles the request.
- If a setup attempt fails or ends cancelled before LocalDb installation, return to the Master-list Setup. After successful installation, acknowledgement failure preserves LocalDb and uses existing synchronization recovery; do not reopen Setup or register another Local. Show an error for failure; retries remain manual. Preserve a successfully created Master, while allowing the user to select Connect or Create. Reopening creation uses initial field defaults.
- When no operation is running, Exit or the setup dialog X closes the application. Successful setup closes the setup dialog and opens Ledger.

### Deferred to next version — application and schema upgrades

Source: requesting user, Setup discussion, 2026-12-09. These are retained future requirements and design ideas, explicitly outside the current fixed-schema version. They are not implementation authorization or an approved TRD.

Update is future functionality within Setup in the Synchronization client module. Synchronization participates in transferring changes and obtaining the candidate database.

- Before synchronization, obtain Master schema-version information. Matching versions follow ordinary synchronization. If the Master schema requires a newer application, explain the update requirement and request consent.
- After consent, send all pending Local changes to Master, obtain the new-schema database as a separate candidate without replacing the active LocalDb, update the application, and only then activate the candidate with a compatible application. Preserve the original LocalDb and recoverable synchronization state until safe activation; retries must not apply changes twice.
- Acknowledge only after successful candidate activation, explicitly confirmed by the user. Downloading/staging the candidate is not installation and is not acknowledged as such.
- Block user editing/actions at the UI level during the upgrade flow, as during synchronization, through update and activation. No additional Business-layer locking requirement is inferred from this UI decision.
- If the user declines updating, cancel synchronization and permit continued offline use of the existing LocalDb, subject to existing recovery restrictions.
- Deployment order: Master is updated first. An older Master relative to its clients is a delivery defect, not an intended supported upgrade sequence. No automatic downgrade is selected.
- User design input: Master supports historical JSON versions using version-specific converters; a factory accepts the database schema version and selects the required converter. The earlier plugin-system idea remains technical input, not a requirement for dynamic plugin loading. Scope of historical support, converter interfaces, unknown-version handling and the relation between SchemaVersion and JSON FormatVersion remain for future TRD. Master cannot be presumed to interpret unknown future JSON semantics.
- User design input: maintain an explicit mapping from application major/minor to database schema version. Illustrative mapping: 1.3 -> 4; 1.4 -> 5; 1.5 -> 6; 2.0 -> 7; 2.1 -> 8; 3.0 -> 9. These are examples, not current production version assignments. Earlier numbering idea: the next application component identifies features without schema changes and the last identifies the build.
- Future open design: exact metadata operation, update delivery, supported historical converters, restart/resume after failure, durable activation/recovery checkpoints and validation of the staged candidate. Reconcile this future flow with the TRD's currently recorded matching-schema/migration rules before implementation; do not silently apply it to the current version.

### Windows application and window state

Confirmed by the requesting user in this chat, 2026-10-06; applies to the Windows application shell and Main Navigation.

- The Windows application runs as a single instance per installation folder (confirmed 2026-12-09). Launching it again from that folder brings the existing main window and its active modal popup to the front, preserving the existing modal interaction chain. Different installation folders may run simultaneously with independent LocalDb files.
- Remember the main window's size, position and maximized state between launches. This is device-specific window state; main-screen selection/scroll/search/filter retention remains governed by the separate session-state rule below.
- Open each popup centered over its immediate parent. Do not add automatic popup resizing or repositioning to accommodate a smaller monitor; the user closes popups before maximizing or adjusting the main window.
- Only the main window has a minimize button; popups have none. The user must close all modal popups before operating the main window, including minimizing, maximizing or resizing it. Do not introduce a minimize/restore-whole-stack command.
- The main window has one normal Windows taskbar icon, allowing the user to return after minimizing it. Popups have no separate taskbar icons. The previously confirmed main-window-only minimize button and modal parent-blocking rules remain unchanged.
- Transaction/template editors have fixed dimensions supplied by the portable JSON appearance settings, as reaffirmed by the user on 2026-12-05 and verified in the current implementation. Report editors are also fixed-size. The earlier resizable transaction/template editor requirement is superseded. Tree-selection popups also use fixed dimensions from the portable JSON settings, verified in UiSession.cs. Report-result popups are resizable; their initial width and height are supplied by the portable JSON appearance settings. Simple forms, such as group-name editors, have a fixed size.
- Fixed-size editors and tree-selection popups use configured dimensions rather than persisted user-resized dimensions. Every report-result popup opening uses width/height from the portable JSON settings. Manual resizing applies only to the current opening and is not persisted. Popup positioning follows the shared placement rule.
- Appearance and column preferences use the portable user-edited settings file described in the 2026-10-10 decision below. Window geometry remains separate local runtime state. Business Local/System configuration is unchanged.
- Appearance and column changes are made in the settings file and loaded at startup. Do not persist manually resized report-result dimensions. Persist main-window geometry on exit separately.
- Missing or invalid appearance settings show a clear startup error and prevent opening the workspace; no automatic fallback or file changes.
- No application theme feature is required. The proposed automatic Windows light/dark switching is not an approved application requirement. This answer does not specify a fixed light/dark appearance or custom palette.

### Main-window screen state

Confirmed by the requesting user in this chat, 2026-10-04; related capabilities BC-003–BC-009 and requirements FR-003–FR-009.

- When switching between main-window screens, preserve each screen selection, scroll position, search text and filters for the current application session. Returning to a screen restores that state.
- Modal pickers follow their separately confirmed opening rules, including opening with Favorites only off and selecting/revealing the current field item. Main-window state retention does not change picker initialization.

### Help and About

Confirmed by the requesting user in this chat, 2026-10-05; supporting UI under Main Navigation.

- The user guide is a PDF with pictures. Writing the PDF is deferred to a later task; this does not assign it to a later product release.
- An About button opens a modal popup showing the application name and version, with Close.
- The Help command opens a small modal dialog with User guide / About / Close. User guide is disabled until the PDF is available.
- User guide opens the PDF in the default Windows PDF viewer. Once written, the PDF is bundled with the application so the guide works offline.
- Guide contents and topic structure remain deferred until the PDF is written.

### Settings — main screen

Confirmed by the requesting user in this chat, 2026-10-05; related capabilities BC-001/004/005/009 and requirements FR-001/004/005/009, under BR-005/012/017/018/029/034.

- The Settings screen has two sections: This device and Shared settings.
- This device contains default account naming, the synchronization trigger and conflict priority. These are Local settings and do not synchronize under BR-005/012/029/034.
- Account naming uses a combo with all six classification orders, a single-character separator textbox and a live example of the resulting name. Include the Add currency checkbox under BR-012, initially unchecked. When checked, the live example appends the account currency identifier in parentheses for any currency, including the base currency, while retaining classification positions/separators even if all classifications are empty.
- Limit the separator textbox to one character. When focus leaves it or Save is clicked, replace empty or whitespace-only input with /. This normalization is not a validation error; the saved separator remains exactly one non-whitespace character under BR-012.
- The synchronization trigger uses three radio buttons: Manual only / On startup / On exit, with exactly one selected under BR-034. Saving a trigger change does not immediately start synchronization; On startup applies at the next launch and On exit at the next actual exit.
- Conflict priority uses two radio buttons: Prefer Master / Prefer this device, with the explanation Used when the same item changed on both sides. The existing priority and validity rules under BR-029/030 still apply.
- User-specified technical correction, 2026-10-08: store the checkbox in LocalConfig.AccountNameAddCurrency (bool, default false). IAccountService.GetDefaultName reads this saved Local setting instead of receiving a boolean parameter. The naming preference remains local and existing account names are unchanged.
- Shared settings contains the editable balancing-account selection under BR-018, and read-only base currency, amount precision and rate precision. The read-only values were fixed during bookkeeping creation under BR-017; no separate display-precision setting is introduced.
- Choosing the balancing account opens the usual account-tree picker. Only base-currency accounts may be chosen; other accounts remain visible. Disable Select when a group, a non-base-currency account or no item is selected. Other selection gestures must enforce the same eligibility rule.
- If the configured balancing account is missing/deleted, show an empty field and allow saving other Settings. Adding a balancing entry still requires choosing a replacement account under BR-018.
- Settings changes apply only after clicking Save. Cancel restores the saved values and keeps the Settings screen open. Changing a control alone does not persist its value.
- Navigating away or exiting with unsaved Settings changes opens a modal Save / Discard / Cancel choice. Save persists the changes and then continues the requested navigation or exit; Discard restores the saved values and continues; Cancel leaves Settings open with the pending values.
- If saving Settings fails, keep Settings open with the entered values and an error message. Previously saved settings remain unchanged. If Save was requested while navigating away or exiting, do not continue that action after the failure.

### Synchronization — screen and dialogs

Confirmed by the requesting user in this chat, 2026-10-05; related capabilities BC-009–BC-012 and requirements FR-009–FR-012, under BR-034 and BR-038–BR-043.

- The Synchronization screen shows Current status, the last successful synchronization date/time, a synchronization/recovery action and Latest result. Current status uses Ready for ordinary local use or Recovery required for pending recovery under BR-038–BR-040. Label the action Sync now when Ready and Retry recovery when Recovery required.
- Sync now and Retry recovery use the same modal progress popup showing the current stage, including waiting for the server, with Cancel. Cancel, Esc or the popup X requests cancellation; the popup stays open until the service finishes handling cancellation, then closes. Editing remains blocked during waiting, synchronization and cancellation handling under BR-034; existing cancellation/recovery rules remain applicable.
- Latest result opens a read-only modal summary of received additions/updates/deletions by entity type, plus conflicts, corrections and errors. Omit zero counts under BR-043. Include a Save to file button that saves the displayed synchronization summary to a TXT file.
- After a manual synchronization attempt ends, close the progress popup and automatically open the latest-result summary for success, failure or cancellation.
- After automatic startup synchronization, routine success opens Ledger. Failure, cancellation, conflicts or corrections show the latest-result summary first; after its closure, open Ledger only when business access is allowed under BR-039/041.
- After successful automatic exit synchronization, routine success closes the app. If conflicts or corrections occurred, show the latest-result summary first with Save to file available; closing this summary completes exit.
- After failed or cancelled automatic exit synchronization, show the latest-result summary with Retry / Exit / Cancel exit and Save to file. Retry starts synchronization or required recovery again; Exit closes the app; Cancel exit keeps the app open. Pending recovery still blocks business access; retained unsynced work has no inactivity deadline.
- Inactivity never removes the Local copy, discards pending changes or requires a replacement download.

### Reports — main screen

Confirmed source: Reporting decisions through 2026-11-19, amended by the later user-approved lightweight catalog/handling split; BR-023–028, BC-007/008, FR-007/008.

- Reports form a ReportGroup tree. Show report/group Name and the shared favorite indicator, as in the other catalogs. Definition settings (Type, Grouping, Period, From, To) belong to the editor/Run/results, not the lightweight tree. The later user-approved catalog/handling split supersedes the earlier extra tree columns. Retain shared group actions, root protection, favorites, movement, merge and drag/drop. Double-click a group edits it; double-click a report runs it. Commands: New, Edit, Delete, Run.
- The Report editor is a fixed-size modal popup. Header: Name, optional single-line Description immediately after Name, Group picker, Favorite. Below: Type, Grouping, Period, dates, Hide empty periods for Turnover and three classification filters. Each From/To date control has a × button that clears that date to null; blank From resolves to the first eligible history date for matching Accounts and blank To resolves to device-local today under BR-026. Period uses a combo and determines time grouping independently of those dates. Defaults follow BR-026. Save/Cancel only; save new reports before Run. Show validation errors and warnings in a bottom area, not beside fields. If both explicit dates are entered and From > To, show the error there and disable Save. Changing Type retains all settings; hide and ignore Hide empty periods for Balance but preserve its value for switching back.
- Each Category, Correspondent and Project filter has a read-only TextBox and a button opening a treegrid popup, following the existing Account classification-selection flow. Every group and element has a checkbox. Above the treegrid, show All and Unassigned checkboxes. Keep Root with a checkbox in the tree. Root selects or clears all tree groups/elements without changing Unassigned. All selects or clears every tree group/element and Unassigned together. Unassigned includes Accounts without a value in that classification and can also be toggled separately. When the combined tree/Unassigned selection is partial, All is indeterminate (minus mark); clicking it selects both the whole tree and Unassigned. Preserve BR-024 inheritance and partial states.
- After accepting the popup selection, show a compact single-line read-only TextBox summary without a tooltip instead of the former multiline group/member listing. Users open the filter popup to inspect the selection. The confirmed summary categories are Selected all when all groups/elements are selected, Selected Cat1, Cat2, Cat3 for up to three explicitly selected elements, and Multiselection otherwise. When neither tree items nor Unassigned are selected, display Selected none. When only Unassigned is selected, display Unassigned. Otherwise append + Unassigned to the tree summary when that checkbox is selected: Selected all + Unassigned, Selected Cat1, Cat2 + Unassigned, or Multiselection + Unassigned. Unless Selected all applies, any group-based selection displays Multiselection, even when the group contains only one to three elements. The Selected name list is reserved for one to three individually selected elements without group-based selection. Rebuild the summary from current selections; do not persist until editor Save.
- Filter popups retain Search/Next/Previous without changing selections. No Favorites-only toggle or catalog mutation. OK updates editor choices; Cancel keeps previous choices. Every editor Save performs BR-025 cleanup across all filters, including rename-only saves. Root retains its tree-only checkbox; All and Unassigned are above the treegrid. In these report-filter popups, clicking a checkbox or pressing Space toggles its selection. Clicking the group triangle or using Left/Right Arrow controls expansion under the shared tree-navigation rules. Double-clicking a group expands/collapses it without accepting the popup or changing checkbox selection; an element double-click has no assigned action. These rules override the ordinary picker double-click-to-select-and-close behavior. Clicking row text only focuses the row and does not change its checkbox. Enter accepts the current selection and closes the popup, exactly like OK; this overrides the shared Enter-matches-double-click rule for report-filter popups.
- Run opens a small modal popup containing From/To date controls and Cancel/Run buttons, initialized with saved nullable dates. Show all runner errors and warnings in a bottom area. Explicit From > To disables Run. On Run, prepare the entered range. If no size confirmation is required, proceed through a best-effort attempt to remember changed dates and then calculate results even if that attempt fails. Preparation is asynchronous. While it runs, date controls and Run are disabled; Cancel, × and Esc request cancellation and close only after that operation stops. On preparation failure, keep dates and runner open, show the error below and allow manual retry; do not save or calculate. Only the estimate above 60 periods requires confirmation through Run anyway as defined in BR-026. Blank From/To are valid automatic boundaries, not errors or reasons for confirmation. Empty classification filters remain governed by BR-023 and do not become unrestricted selections. Each control has a × button that clears its value to null, retaining the existing automatic-date semantics under BR-026. There are no Previous/Next date-shift commands or Current week/month/year shortcut buttons. Type, Grouping, Period and Hide empty periods are changed only in the editor.
- After Run/Run anyway is accepted, close the runner and show one responsive modal Calculating indicator for the asynchronous date-save attempt and calculation. It has no Cancel button; × and Esc do not close it. Close it automatically when the flow finishes, then show results or the existing error flow. Block input-changing actions, synchronization and dataset replacement at UI level from the open runner through completion; no new Business-layer lock is required. No calculation-duration guarantee is implied.
- Validate/prepare and obtain any required size confirmation before writes. Attempt to remember only changed entered nullable From/To; unchanged dates skip that write. This is best effort: failure does not stop calculation with the entered dates. If calculation succeeds, display Report dates could not be saved in the result footer. Keep this UI warning separate from calculation warnings; results show calculation warnings plus that message, not duplicate preparation warnings. Run never cleans selection IDs or saves other editor fields. Cancellation/declined confirmation before writes changes nothing. A date change resets Run anyway to Run; a day change alone does not.
- Delete asks for confirmation and removes only the definition. Result/export presentation and errors are governed by BR-028 above.

### Report failure handling

Confirmed by the requesting user, 2026-10-08; BR-028, BC-007/008 and FR-007/008.

- If a saved report definition contains invalid JSON, show an error and leave the saved definition unchanged. Never silently substitute empty settings.
- If calculation fails after the selected date range was successfully saved, keep those saved dates, show an error and return to the report list. If both saving dates and calculation fail, show the calculation error together with the date-save failure message, then return to Reports without opening results. Calculation failure does not roll back the completed date-range save.
- If CSV export fails, keep the report-results popup open, show the error with the actual filepath and allow manual retry of the same calculated result. Retain any partial file; do not overwrite existing files on retry.

### Currencies — layout

Confirmed by the requesting user in this chat, 2026-10-04; related capability BC-004 and requirement FR-004.

- In the main workspace, place the currency list on the left and the selected currency exchange-rate table on the right. Selecting a currency shows its exchange rates within this screen.
- Currency-list columns appear in this order: Code, Name, Symbol, Favorite. Display the favorite control as an empty star when false and a filled star when true; for example USD | USD | $ | ★. Clicking the star follows the shared inline-favorite rule below. Existing currency favorite rules apply (BR-044).
- Editing a currency opens a modal dialog containing only editable Name (1–6 characters). Code, Symbol and EnglishName cannot be edited. Favorite remains an inline list action under BR-013. Shared editor Save/Cancel and error-presentation rules apply.
- Add currency opens a modal editor with a picker for the existing system currency list. Choosing a currency copies Code, Symbol and EnglishName from the catalog and initializes Name to Code; the user must enter a valid initial rate before Save under BR-013/014/017. Existing currency creation, favorite-default and shared editor rules remain applicable.
- The Add currency system-list picker hides currency codes already present in the books, showing only currencies available to add. Existing dataset-wide code uniqueness validation still applies at Save under BR-013.
- Currency picker dialogs have no search textbox or Next/Previous search buttons. This includes the system-currency selection dialog used by Add currency. The tree-search rules apply to catalog tree pickers, not these currency lists.
- Exchange-rate table columns appear in this order: Date, Rate, Description. For the special initial rate, display Initial in the Date column instead of its internal system-controlled date; existing initial-rate and base-currency rules remain binding (BR-014).
- Display ordinary exchange rates newest first by date, with the special Initial rate fixed at the bottom of the rate list.
- Double-clicking an exchange-rate row or clicking Edit for the selected rate opens a modal rate editor. Add opens the same editor for a new rate. Apply the existing rate-date, precision, initial-rate and base-currency restrictions; shared editor Save/Cancel and error-presentation rules also apply.
- When adding an ordinary exchange rate, default Date to the current device-local calendar date (today). The user can choose another valid date before Save. The special Initial rate retains its separate system-controlled date rule.
- Delete rates opens a modal date-range dialog with From and To dates and shows the selected currency. Use the existing range-deletion operation. Silently skip the special Initial rate when applying the deletion; do not show a warning about skipping it. The Initial rate remains undeleted under BR-014.

### Accounts catalog — tree interaction

Confirmed by the requesting user in this chat, 2026-10-04; related capabilities BC-003/004 and requirements FR-003/004.

- The Accounts screen is for account/group management only. Do not show account-currency or base-currency balance columns or a balance-date selector there. Users view account balances in the Ledger filtered by account, under its existing cumulative-amount rules.
- Account rows have a separate read-only Currency column showing the account currency code in both the main Accounts tree and account-selection pickers that display elements, for example Cash | USD and Cash | EUR. Group rows have no currency value. The column helps users distinguish accounts when names repeat; account-name uniqueness and other restrictions remain unchanged.
- Double-clicking an editable group opens a modal group editor containing Name, Parent group with a picker button, and a Favorite checkbox. Add group uses the same editor. The Parent group picker is Select only groups. Root groups remain uneditable under existing protection.
- When adding a group or account, default its Parent group or Group to the group where the user made the selection in the originating tree; if no group context is available, use the catalog root group. The user may choose another valid group in the unsaved editor. After a successful Save, select the newly created item and reveal it in the tree, expanding its ancestor path and scrolling as needed.
- Before deleting a catalog group or element, ask for confirmation showing its name. This applies in both the main-window catalog and Edit-select popups; deletion proceeds only after confirmation and remains subject to existing saved-reference, open-editor and group-content restrictions.
- After successfully deleting a group or account, select its parent group in the Accounts tree. Existing deletion restrictions remain unchanged.
- Double-clicking an account opens its account editor in a modal dialog; it does not open the account-filtered Ledger.
- When saved AccountNameAddCurrency is false, name generation allows an empty currency. When true, require a valid selected currency and disable Restore default name until one is chosen. Account Save still requires a valid currency regardless of this naming preference.
- Place a Restore default name button beside Name in the account editor. On explicit click, generate the default name from the current Correspondent/Category/Project selections and existing Local naming settings under BR-012, and put it in the unsaved Name field. Persist the resulting name only through the ordinary account Save.
- For a new account, preserve a manually entered Name. If Name is empty after the existing trimming rule when the user saves the dialog, fill it with the default generated from the current Correspondent/Category/Project selections and Local naming settings before ordinary save validation. This is the default-name fill when saving a new account, not an implicit save on Cancel; existing shared Cancel behavior still applies.
- Changing classifications does not automatically update Name, including after an explicit Restore default name click. Restore uses the classifications current at the time of that click. A filled or restored name remains until the user edits it, clicks Restore again, or clears it and saves the new account under the empty-name rule. This new-account default rule does not change required-name validation for existing accounts.
- The Accounts tree uses single-selection mode. A single click selects one group or one account, replacing the previous selection; it does not open a dialog or navigate to another screen.
- Right-clicking a tree item selects it and opens a context menu with the same actions and enabled/disabled rules as the toolbar. Apply the current window mode, selected item type and existing business restrictions consistently to both command surfaces; Select-only pickers still expose no modification actions.
- Buttons and menu items update to match the selected item type. With a group selected, actions on existing accounts are disabled; Add account remains available to create an account inside that group. With an account selected, group-specific actions are disabled. Applicable actions remain subject to existing business restrictions, including root-group protection.
- Merge 2 groups is available only in the docked main-window catalog with an eligible group selected and is disabled when an account is selected. It is unavailable in every popup. The selected group is the source; the user chooses the destination group in a modal tree dialog.
- After destination selection, show a confirmation warning identifying both groups and explaining that the source group will be removed by the merge, for example: Merge 'Source' into 'Destination'? 'Source' will be removed. Perform the merge only after confirmation, under the existing group-merge rules.
- After a successful merge and closing the popup, select the destination group in the catalog tree and scroll it into the visible area, expanding its ancestor path as needed to make it visible.
- These rules describe the docked Accounts catalog and are shared by the other grouped catalogs as specified under Catalog windows and selection modes. Modal pickers use double-click-to-choose behavior rather than double-click-to-edit.

### Templates — entry editing

Confirmed by the requesting user in this chat, 2026-10-04; related capability BC-006 and requirement FR-006, under BR-022.

- Above the template entries table, place Name, Group with a picker button, optional single-line Description and a Favorite checkbox, in that order. Existing name, group, description and favorite rules remain applicable (BR-006/008/009/022/044).
- In the template editing dialog, entry-table columns appear in this order: Account, Amount, Currency. Amount is editable; Currency is read-only and comes from the entry account.
- Each Account field has a selection button on the right that opens the account-tree popup under the existing catalog-picker routing rules. Double-clicking an eligible account or selecting it and clicking OK assigns the account to the template entry and closes the picker.
- Add entry appends an empty row to the template entries. Remove entry removes the selected template-entry row. These changes stay unsaved until the template is saved, under the existing entry-validity and editor Save/Cancel rules.

### Catalog trees — move and drag-and-drop

Confirmed by the requesting user in this chat, 2026-10-04; related capabilities BC-003/004/006 and requirements FR-003/004/006.

- Move acts on the selected group or element. It opens a modal tree dialog for choosing the destination group. After a successful move, keep the moved item selected and visible, expanding its destination/ancestor path and scrolling as needed.
- Drag a group onto another group to move the dragged group into the target group.
- Drag an element onto a group to move the element into the target group.
- In the docked main-window catalog only, Shift-drag a group onto another group to merge the dragged source group into the target destination group. This gesture is unavailable in every popup. Show the same source/destination confirmation warning as the Merge action before making changes. After a successful merge, select the destination group and scroll it into view.
- Ordinary drag-and-drop moves use the same post-success selection/visibility behavior as Move. All these interactions obey the existing same-type hierarchy, root protection, cycle, merge and naming rules (BR-006/007/008); drag-and-drop does not bypass validation.
- While dragging an item, holding it over a collapsed group expands that group so nested destinations can be reached. Hover expansion alone does not move or merge the item.
- Dropping between sibling rows reorders the dragged item within that sibling sequence: groups among groups, elements among elements. Show an insertion line for reorder placement. Dropping onto a group retains the existing move-into-group behavior and main-window Shift-merge exception. Existing catalog/mode permissions remain binding.
- Favorites only does not disable sibling reordering or permitted moves into another group. Dropping between two visible siblings places the dragged item immediately after the preceding visible sibling in the complete sibling sequence, including hidden items; the user example is insertion after Order 5 and before visible Order 9 at Order 6. Dropping at the start places the item first in the complete sibling sequence. First position retains the existing zero-based stored Order = 0; the numbering convention does not change. Keep the established separate group/element sequences and mode permissions.
- Show a not-allowed cursor for invalid drop destinations and make no change, including when a group is dragged into its own descendant. Existing domain validation remains authoritative.
- While dragging near the top or bottom edge of the tree viewport, automatically scroll so destinations outside the visible area can be reached.
- Escape during an active drag cancels only that drag, without closing the current popup or changing stored data. Groups expanded by hover during the drag remain open after a drop or cancellation.
- Drag-and-drop gestures beyond the explicitly confirmed rules are not yet specified.

### Catalog windows and selection modes

Source: requesting user, this chat, 2026-10-04. The user explicitly requested recording these decisions in BRD/TRD. This records the confirmed scope without approving either complete document. Related capabilities BC-003–BC-006 and requirements FR-003–FR-006.

The tree interactions above also apply to Correspondents, Categories, Projects and Templates: single selection, type-dependent actions, modal editing, move/merge, drag-and-drop and selection/visibility after changes. Each catalog retains its own element editor and business restrictions. Creation actions remain available for the selected parent group.

Use the following five catalog window/popup types. Edit-select refers to either of the first two tree types, replacing the earlier regular/selection-big terminology. Transaction editing is a separate dialog. There is no Select only groups-and-elements mode in the first version.

| Type | Presentation and purpose | Modification actions |
| --- | --- | --- |
| Edit-select groups+elements | Docked catalog for management, or modal groups-and-elements picker for an element choice | Group/element Add, edit, delete, move and permitted drag-and-drop actions, subject to catalog rules; merge/combination only in the docked main-window catalog |
| Edit-select groups | Modal groups-only picker for a group choice | Group Add, edit, delete, move and permitted ordinary drag-and-drop; no element commands, group Merge or element combination |
| Select only groups | Modal tree showing groups only, for choosing a group; favorite stars are read-only indicators | None, including no favorite-status changes |
| Edit element | Modal add/edit form for the catalog's element, including a Favorite checkbox | Edit the element's fields; reference fields may open pickers; favorite changes take effect only on successful Save |
| Edit group | Modal add/edit group form containing Name, Parent group with a picker button, and a Favorite checkbox | Edit Name, choose Parent group and edit Favorite; apply changes only on successful Save, subject to root/hierarchy protection |

- In a docked Edit-select catalog, double-click edits a group or element, except that double-clicking a report invokes its Run flow. In a picker, double-clicking an eligible item selects it and closes the popup; selecting an eligible item and clicking OK also completes selection. Editing inside an Edit-select picker uses its editing action rather than the selection double-click.
- Single click changes the single selected row. Buttons and menus reflect the selected type, caller's allowed selection and existing business restrictions.
- Click the group's expand/collapse arrow to toggle expansion. Clicking the rest of the row selects it without toggling expansion; existing double-click edit/select behavior remains applicable.
- When the tree row area has keyboard focus, Up/Down selects the previous/next visible row. Right Arrow expands a closed group; on an expanded group it selects the first visible child, if any. Left Arrow collapses an expanded group; otherwise it selects the parent, if any. At the root, the parent-navigation action does nothing. Navigation uses the actual hierarchy even beyond the visual indentation cap and preserves existing picker eligibility rules.
- With a tree row focused, Enter invokes the same action as double-click: edit in management views, select an eligible item in selection pickers, or run a saved report. Existing mode-specific eligibility and disabled-action rules apply. Home/End selects the first/last visible row. In report checkbox trees, Space toggles the selected row checkbox; a partially checked group becomes fully checked, following the existing report checkbox propagation rules. These row shortcuts do not override text-entry or other focused controls.
- After saved catalog changes, refresh affected open screens and pickers when they become active again. This includes returning from a nested picker canceled after independently saving catalog changes.
- During tree refresh, preserve expanded groups, selection and scroll position where possible. Previously confirmed rules for revealing added/moved items and other explicit selection/visibility outcomes take priority.
- If refresh fails, keep the previous rows visible, show an error with Retry, and disable editing and selection confirmation until refresh succeeds. Cancel/Close remains available.
- Ordinary local SQLite loading and editor saving use synchronous execution from the UI action, as requested by the user. Do not add progress indicators, progress popups or temporary busy-state input/Save/close guards for these short operations. Existing validation, error reporting, transaction rollback and explicit refresh-failure rules remain applicable. This decision does not change synchronization or first-use creation/attachment progress and cancellation flows. Expected short duration is a design assumption, not a measured performance guarantee.
- Collapsing a group hides all descendants while retaining each nested group's own open/closed state. Reopening reveals only rows whose entire ancestor path is open, subject to the current mode and filter. Expanding/collapsing does not change report checkbox choices.
- If collapsing a group hides the selected descendant, select the collapsed group instead. A selection outside that subtree remains unchanged. Picker eligibility rules still apply; selecting a group does not make it an eligible element choice.
- Combined tree/table views show column headers that remain visible during vertical scrolling; clicking a header does not sort. Rows remain single-line, with overflowing text shortened by an ellipsis and full text available in a tooltip. Do not provide horizontal scrolling. Configure column widths only through the portable UI settings file, loaded on restart. Do not expose a Columns popup or maintain a competing per-view width store. Prevent widths that hide essential row controls, including expanders, checkboxes and favorite stars. In version one all columns remain visible in their fixed order. Enforce a minimum window/popup width so it cannot be resized below the width needed for usable columns. Exact minimum dimensions remain a layout detail. Names and descriptions are left-aligned; amounts and rates are right-aligned; stars and checkboxes are centered within their allotted space. The currency-name text in the Account tree is centered. Cap visual indentation at eight steps, using a fixed constant of 8. Rows deeper than level 8 use the same visual indentation as level 8. Preserve actual hierarchy depth, parent relationships and expand/collapse behavior; this is a display limit only.
- Tree contents and caller eligibility are distinct. An Edit-select groups+elements account picker displays groups for navigation but accepts accounts only. Edit-select groups and Select only groups accept eligible groups only.
- For a group selection, open that catalog's groups-only Edit-select popup when no Edit-select tree or Edit group editor for that same catalog is already active. An Edit element editor alone does not trigger the fallback: it may open the groups-only Edit-select popup, which has no element commands that could request a second element editor. If either presentation of that catalog's Edit-select tree or its Edit group editor is already active, open Select only groups. The docked main-window catalog counts as active even while blocked by a modal editor. Nested parent/destination group choices from a groups-only Edit-select popup therefore use Select only groups. This rule applies to Accounts, Categories, Correspondents, Projects, Templates and Reports; instances for another catalog do not trigger the fallback.
- Element selection uses Edit-select groups+elements, accepting eligible elements only. Nested group choices use the group-selection routing above; no groups-and-elements select-only fallback is provided.
- In a new group editor, default Parent group to the group where the user made the selection in the originating tree, or the catalog root if there is no group context. In an existing group editor, initialize Parent group to its current parent. The picker uses Select only groups and accepts only valid same-catalog parents; self/descendant choices and forbidden root operations remain rejected under BR-006/007. Choosing another parent changes only the unsaved editor. For an existing group, apply the move only on successful Save with the edited Name and ordinary naming/hierarchy validation; Cancel leaves the persisted group name and parent unchanged under the shared discard rules.
- The active interaction chain may contain only one instance of each catalog/window-type pair. Accounts and Categories may each have their own Edit-select or Edit element instance simultaneously. The docked catalog counts as an existing instance.
- Select only groups cannot add, edit, delete, move, merge, change favorite status or modify by drag-and-drop, and cannot open further editors or pickers. Its favorite stars are read-only; the Favorites only view toggle still follows the shared filtering rules. Modal parents are blocked while their child is open. Therefore the approved flows cannot reopen an already active Select only groups dialog; no additional duplicate-dialog interaction is required.
- A nested choice returns to its immediate caller. Existing post-action tree rules still apply: after Move select/reveal the moved item, after Merge select/reveal the destination, after Add select/reveal the new item, and after Delete select the parent group.
- Every Add/Edit group and element editor in Accounts, Categories, Correspondents, Projects, Templates and Reports includes a Favorite checkbox. Initialize it to the current value for an existing item and false for a new item under BR-044. Checkbox changes stay in the unsaved editor and take effect only on successful Save; Cancel discards them under the shared editor rules. Existing root protection and the fixed false root favorite flag remain unchanged. After Save, the agreed favorites-filter and selection rules apply.
- All Edit element and Edit group dialogs use the transaction editor Save/Cancel rules: Save closes only after a successful save; a failed save leaves the dialog open with entered data. Cancel or closing the dialog asks for confirmation if unsaved changes exist. Confirming discards those unsaved changes and closes the editor; declining keeps it open. With no unsaved changes, it closes without discard confirmation. Independently completed catalog operations from nested pickers remain saved under the separate catalog-activity rule.
- Catalog management inside an Edit-select popup is an independent activity provided for user convenience. Successfully saved additions/edits and completed delete/move actions remain saved even if the user later cancels the picker or its calling editor. Canceling the calling transaction discards only unsaved changes in that transaction editor; it does not undo catalog changes. Example: add and save an account from the transaction account picker, then cancel the transaction; the new account remains.

Confirmed flow 1:

1. Transaction editor requests an account: open Accounts Edit-select groups+elements popup.
2. Move an account: Accounts Edit-select is already active, so open Accounts Select only groups. Choose the destination, complete Move and close that picker, returning to Accounts Edit-select.
3. Add an account: open Accounts Edit element. Choosing its group opens Accounts Select only groups because Accounts Edit-select remains active; close the group picker after choosing.
4. Choose the account's category: no Categories Edit-select is active, so open Categories Edit-select groups+elements.
5. Add a category: open Categories Edit element. Choosing its group opens Categories Select only groups because Categories Edit-select remains active.

Confirmed flow 2:

1. Accounts Edit-select groups+elements is docked in the main window.
2. Add an account: open Accounts Edit element.
3. Choose its group: open Accounts Select only groups because the docked Accounts Edit-select already counts as active. After selection, return to the account editor.

Confirmed flow 3:

1. Ledger Create template opens Templates Edit element directly, without a Templates Edit-select ancestor.
2. Choosing its group opens Templates Edit-select showing groups only, because no Templates Edit-select tree or Edit group editor is active.
3. This group picker allows group Add/Edit/Delete/Move under ordinary restrictions; it has no template-element commands or Merge. Nested group choices open Templates Select only groups. Accepting a group returns it to the template editor.

These rules supersede proposals that every picker opened beneath another picker must be select-only, that Move/Merge alone determines picker mode, or that an Edit element editor always forces its own group picker to be select-only. The group-selection decision now depends on an active same-catalog Edit-select tree or Edit group editor. The earlier routing model in TRD, Catalog window routing and modal nesting, requires alignment with the revised groups-only presentation and fallback before implementation.

### Catalog changes affecting an open editor

Source: requesting user, this chat, 2026-10-04; related capabilities BC-004/005/006 and requirements FR-004/005/006. Existing saved-reference deletion restrictions remain binding.

- When a picker is canceled after its currently referenced item was renamed or moved, retain that item identity in the calling field if it still exists and refresh its displayed name/path. Cancel dismisses the selection request without choosing a replacement; it does not undo saved catalog changes. Deleted references follow the separate optional/mandatory rules below.
- If an optional reference selected in an open editor is deleted through independent catalog activity, clear the field without a warning. This does not permit deletion of an entity protected by saved references.
- While editing an existing transaction or template, accounts used by entries in that editor cannot be deleted through nested catalog activity. This also protects current unsaved account selections; persisted-reference restrictions still apply independently.
- For a new unsaved transaction or template, if an account selected in its entries is otherwise eligible for deletion and is deleted through catalog activity, remove the entries using that deleted account from the transaction/template editor. Canceling the account picker does not restore the deleted account or those entries. Other entries remain unchanged.
- If the selected currency of a new unsaved account is deleted through independent catalog activity, clear Currency in the account editor. A valid currency is required before Save; the user must choose another currency or cancel the account dialog. No replacement currency is chosen automatically. Existing accounts retain their immutable currency and existing currency-deletion protection.
- All popups are modal. Only the top popup in the active stack can be used or closed; lower popups and the main window remain blocked until it closes.
- A catalog element editor's group picker follows the revised routing above. Select only groups cannot delete or merge groups; groups-only Edit-select can delete otherwise eligible groups. If the selected Group of any new unsaved catalog element (Account, Category, Correspondent, Project, Template or Report) is deleted through this independent catalog activity, clear Group without a warning and require another valid group before Save. Canceling the picker does not restore the deleted group or its reference. No automatic reassignment to root is made. Cancel can discard the new unsaved element under the shared editor Cancel/discard rules; a missing Group blocks Save, not Cancel. Existing group-content restrictions still protect groups containing saved elements.
- Combining catalog elements (accounts, categories and other element types that support combination) is available only from the docked catalog in the main window. Combination commands are unavailable in every popup, including Edit-select popups. The main window is blocked while any modal editor/picker is open, so an open transaction/template editor cannot initiate element combination through nested catalog activity. No source-to-destination replacement of unsaved editor entries is required for that interaction.
- Group Merge, like element combination, is available only in the docked main-window catalog. It is unavailable in every popup through buttons, context menus or Shift-drag. Ordinary permitted group/element moves remain available in Edit-select popups; Select-only popups still permit no modifications. Existing confirmation, hierarchy and post-merge selection rules remain applicable to main-window Group Merge.

### Windows display and input formats

Confirmed by the requesting user in this chat, 2026-10-04.

- Application-generated technical text in reports, logs and similar outputs is English, including column headings, status labels and diagnostic messages. Business text, such as account/category names and user-entered descriptions, remains in the user's language exactly as stored; do not translate it. This language rule does not change the separately confirmed numeric/date formats.
- Date format and formatted numeric display use Windows regional settings. Amount/rate editing uses the separate plain-text rule below.
- While editing amount/rate text, allow unfinished values such as a minus sign or a number ending with the decimal separator without immediately reporting an error. Validate on focus loss and on Save. Apply configured precision and the existing rounding rule at those boundaries, not after every keystroke. If validation fails, preserve the entered text, show an error beside that field and prevent saving until corrected. Existing empty-value and caller-specific amount/rate rules remain binding.
- On entering an amount/rate field, select its entire value for replacement and use plain, unformatted editing text without thousands grouping or regional formatting. Apply display formatting after focus leaves a valid field. Use a dot as the decimal separator while editing, regardless of Windows regional settings; for example, edit 1234.56 and format it regionally only after focus loss. Pasted input uses the same plain dot-decimal format: ignore surrounding whitespace, but reject currency symbols and thousands separators under the existing field-validation rules. The numeric keypad decimal key inserts a dot regardless of Windows settings. Accept simple decimal numbers only; calculator expressions and scientific notation are unsupported. If Save encounters invalid input, focus the first invalid field and preserve the other entered values.
- Transaction time is displayed and edited in 24-hour HH:mm, without seconds, regardless of the regional clock format. This user-confirmed change supersedes the earlier HH:mm:ss UI requirement. For new transactions or when the user changes an existing transaction time, save seconds as 00. If an existing transaction time stays unchanged, preserve its stored seconds; opening the minute-only editor or editing other fields must not clear them.
- Amount/base-amount fractional precision follows AmountPrecision, and rate fractional precision follows RatePrecision under the existing configuration rules (BR-017). Regional separators do not change these precision rules or the established date/time storage semantics.

### Editor error presentation

Confirmed by the requesting user in this chat, 2026-10-04; related capabilities BC-003–BC-006 and requirements FR-003–FR-006.

- Show field validation errors beside the affected field in the catalog editors covered by this section. Reporting editor/runner are an explicit exception: all their errors/warnings appear in the bottom area under Reports — main screen.
- Show general save errors in a banner inside the editor dialog.
- Preserve entered data and keep the dialog open after a failed save so the user can correct or retry it. Existing validation and transaction rollback rules remain binding.

### Selection controls

Confirmed by the requesting user in this chat, 2026-10-04.

- Use modal selection dialogs for complex structures such as account trees. Account, template and other catalog pickers follow the Edit-select/select-only routing rules above.
- Use combo boxes only for simple, small, flat lists. No numeric item-count threshold is established by this decision.
- In a groups-only tree, show the hidden-element count beside each group name, for example Store (4). Count elements directly assigned to that group only; do not count child groups or elements in subgroups. Each subgroup shows its own direct-element count. Group deletion still checks actual child groups and elements under BR-007; hiding elements does not make a nonempty group deletable.
- Catalog trees and tree pickers provide a search textbox with Next and Previous buttons. Match search text anywhere within group and element names, case-insensitively, across the whole applicable catalog tree, including collapsed branches; Select only groups still contains groups only. For example, bank matches both Bank account and My bank savings.
- Search navigates to matching rows in the tree instead of filtering the tree to matching items. Next and Previous navigate forward/backward between matches, revealing the matching row by expanding its ancestor path and scrolling as needed. Navigating to a match does not complete a picker selection or change catalog data or favorite flags; caller eligibility still applies.
- Search navigation wraps: Next from the last matching row selects and reveals the first matching row; Previous from the first matching row selects and reveals the last matching row.
- If search finds no matches, keep the current tree selection and show No matches beside the search textbox.
- Search always covers the whole applicable tree. Favorites only does not disable the search textbox or Next/Previous buttons. Entering nonblank search text or requesting Next/Previous turns Favorites only off before searching. The existing whole-tree selection-restoration rule applies when removing the filter, followed by navigation to the match. Searching never filters rows. This user-confirmed simplification supersedes the earlier rule disabling search while Favorites only is active.
- When a picker opens for a populated field, select its current item and scroll it into view, expanding its ancestor groups as needed.
- Optional reference fields have a Clear (×) button beside the picker button. Clear empties the field without opening the picker. Mandatory reference fields have no Clear button. Clearing a reference does not delete the referenced catalog item.
- Every catalog tree picker opens with Favorites only off and the whole applicable tree visible, regardless of the toggle state in a previous opening. For a populated field, select and reveal its current item under the rule above.
- Catalog grids/tree rows show an empty star for IsFavorite = false and a filled star for IsFavorite = true. Where catalog modification is allowed, clicking the star toggles and saves that item's favorite status directly, without opening its editor. This applies to favorite-capable groups, elements and currencies under BR-044. Within catalog tree popups, stars are clickable only in Edit-select groups+elements and Edit-select groups; Select only groups shows read-only stars. Existing root protection still applies. A star click does not accept a picker choice or close the picker; a completed favorite change is independent catalog activity and is not undone by canceling the picker or its calling editor.
- When Favorites only is active and a star click switches an element or currency to non-favorite, remove its row from the filtered grid and keep Favorites only on. For groups, apply BR-044: a non-favorite group remains visible only when still required as an ancestor navigation path to favorite descendants. This inline action does not use the Add/Edit-dialog rule that turns the filter off to reveal the saved item. Selection after this inline change follows the rule below.
- If saving an inline star change fails, keep or restore the original favorite status, row and selection, keep the filter state unchanged, and show an error banner in the current catalog screen or Edit-select picker. The successful-change selection fallback does not apply to a failed change; the picker remains open under the existing modal rules.
- After a successful inline favorite change, if the selected row disappears from the active filtered set or is no longer selectable for the caller, select the first selectable item in the remaining filtered tree/list and reveal it, expanding its ancestor path and scrolling as needed. If no selectable item remains, clear selection and disable the picker's OK button. If the current selection remains visible and selectable, keep it. The Favorites only filter remains on; moving the selection does not accept a picker choice.
- Every catalog tree picker has a Favorites only toggle, applying the existing BR-044 filtering rule: show favorites and retain necessary ancestor groups as navigation paths. Ancestors do not become favorites, and filtering does not relax the picker eligibility or modification restrictions.
- In a groups-only tree picker, Favorites only uses group favorite flags only. Retain non-favorite ancestor groups when needed as navigation paths to favorite groups under BR-044. Favorite elements that are hidden from this groups-only tree do not make their groups appear in this filter.
- When Favorites only is turned on, remember the current whole-tree selection. If that item is hidden by filtering, select the first visible item eligible for the caller. If it remains visible and eligible, keep it selected. If there is no eligible visible item, there is no accepted selection.
- When the user turns Favorites only off, restore the whole applicable tree and the remembered selection, revealing it under the existing selection-visibility rule. If the remembered item has been deleted during catalog activity, the existing deleted-reference rules apply; restoration does not recreate it. Changing the filter or highlighted row alone does not complete the selection request.
- After successfully saving a newly added catalog group or element through its Add editor, if Favorites only would hide that new item, automatically turn the filter off, restore the whole applicable tree, and select/reveal the new item under the existing post-Add rule. This applies to docked catalog trees and Edit-select pickers. In this automatic filter-off case, selection of the newly created item takes precedence over restoring the earlier remembered selection. If the new item is already visible, keep the filter state and follow the ordinary post-Add selection rule. Saving the item does not itself complete a picker selection request.
- When Favorites only is on and an existing catalog group or element is edited with Favorite cleared in its Edit dialog, after successful Save automatically turn the filter off, restore the whole applicable tree, and keep the edited item selected and visible, expanding its ancestor path and scrolling as needed. This applies to docked catalog trees and Edit-select pickers. In this automatic filter-off case, retaining the edited item takes precedence over restoring the earlier remembered selection. Saving the edit does not itself complete a picker selection request; ordinary shared Save/Cancel rules still apply.

### Ledger — account selector

Confirmed by the requesting user in this chat, 2026-10-04; related capabilities BC-004/005 and requirements FR-004/005.

- Place an account selector above the Ledger list, initially showing All accounts.
- Its picker button opens a modal account-tree selection dialog. Choosing an account switches the Ledger to transactions for that account.
- Clear removes the account selection and returns the Ledger to All accounts.
- Account-filtered Ledger columns appear in this order: Date/time, Description, Amount, Cumulative amount, Currency. Currency is a separate final column showing the selected account's currency.
- Amount is the signed sum of the selected account's entry amounts within that transaction, expressed in the account currency. This is a display total only; the underlying entries remain separate. This account-filtered Amount rule differs from the nonnegative base-currency amount used in the all-transactions view. Cumulative amount remains the last matching entry's cumulative amount under the rule below.
- In the account-filtered Ledger, show one row per transaction even when the selected account occurs in multiple entries. Preserve the separate entries, including their individual amounts and rates; do not combine them.
- The displayed cumulative amount is the cumulative amount of the last entry for the selected account in that transaction. The accounting order is transaction date/time, then transaction GUID, then entry order within the transaction. Use the last matching entry in that order, not the final entry belonging to a different account and not a sum of cumulative amounts. This shows the selected account's cumulative amount after its final entry in the transaction.
- User example: the same account may have two USD 500 entries at rates 40.00 and 40.05 within one USD 1,000 exchange transaction. The entries remain separate; the Ledger row uses the latter matching entry's cumulative amount.

### Ledger — date navigation controls

Confirmed by the requesting user in this chat, 2026-10-04; related capability BC-005 and requirement FR-005.

- Above the Ledger list, provide a date picker, Today button, Previous/Next buttons and a navigation-step combo with Week, Month, Quarter and Year options.
- Previous/Next move the selected date backward/forward by the chosen step. Today selects the current device-local date. Use the existing selected-date transaction-read rules and transaction-list limit; this control layout does not redefine the query boundaries.
- These are Ledger date-navigation controls, separate from the Next/Previous name-search controls in catalog trees and pickers.
- Changing the selected Ledger date or account filter immediately reloads the transaction list using the existing capped selected-date query rules. No Apply button is required. Clearing the account filter and the Today/Previous/Next date actions follow the same reload behavior when they change the selection; existing post-edit refresh rules remain separate.
- When the transaction query indicates that more than the existing 300-item limit match, show a notice above the Ledger list: Showing the newest 300 transactions. Choose an earlier date to view older transactions. Apply this in both all-transactions and account-filtered modes, using the existing exceeded-limit indication rather than assuming that a result of exactly 300 proves truncation. Existing navigation-metadata retention after editor refresh remains unchanged.

### Ledger — all-transactions view

Confirmed by the requesting user in this chat, 2026-10-04; related capability BC-005 and requirement FR-005.

- After opening the books, Ledger is the initial main-window screen. It shows the newest transactions across all accounts, newest first, up to the existing transaction-list limit of 300. No account filter is selected.
- All-transactions Ledger columns appear in this order: Date/time, Description, Amount, Currency. Description is shown when present; Amount is nonnegative and expressed in base currency. The final Currency column shows the base currency in every row. This view has no account cumulative-amount column. In account-filtered mode, every row instead shows the selected account currency under the account-selector rules above.
- Calculate the displayed amount from the entries' rounded base-currency amounts (BaseAmount), using the following rule. Select a whole sign-side total; do not remove balancing-account entries from that total.

| Balancing-account entries in the transaction | Displayed amount |
| --- | --- |
| Positive side only | Absolute value of the sum of all negative entry BaseAmounts |
| Negative side only | Sum of all positive entry BaseAmounts |
| Both sides, or no balancing-account entries | Sum of all positive entry BaseAmounts |

- Confirmed example, expressed in base currency: Ac1 +50, Ac2 +45, balancing account +5, Ac3 -70, Ac4 -30. Display 100, from abs(-70 -30), not 95.
- This is a display calculation only; it does not change entries, transaction validity or accounting balances.

### Ledger — Draft visibility

Confirmed by the requesting user in this chat, 2026-10-04; related capability BC-005 and requirement FR-005.

- Show a Draft badge beside date/time for Draft transactions in the Ledger.
- In the transaction dialog, show a persistent warning explaining why the transaction is Draft, for example: Entries are not balanced, or At least two entries are required.
- Do not provide a manual status selector. Existing transaction validity and Draft/Confirmed rules determine the status; this presentation does not relax individual entry validation.

### Ledger — delete a transaction

Confirmed by the requesting user in this chat, 2026-10-04; related capability BC-005 and requirement FR-005.

- In the first version, the Ledger Delete action applies to one selected transaction and asks for confirmation before deletion.
- The Ledger does not offer selection and deletion of multiple transactions in the first version. This UI decision does not remove existing service operations for filtered deletion.

### Ledger — transaction dialog

- The transaction dialog places date/time and Description at the top, followed by an entries table with columns in this order: Account, Amount, Rate, Base amount. Base amount is calculated and read-only, using the existing base-amount calculation and precision rules (BR-017/018).
- In the transaction editor, use separate date and time fields beside each other: a calendar date picker and a 24-hour time picker with editable hours and minutes (HH:mm). Transaction time presentation omits seconds. New transactions still default to now; existing device-local display and UTC storage rules remain applicable. Ledger date navigation remains date-only under its existing query rules.
- Transaction Description uses a single-line textbox in the edit dialog and is displayed on a single line in the Ledger. It remains optional. No maximum character count is established by this presentation decision.
- When Description exceeds the Ledger column width, truncate its display with an ellipsis and show the full Description on hover. This does not truncate the stored Description.
- Amount and Rate are edited directly in the entries table, subject to existing currency, rate and precision rules. Each Account cell has a button on its right. Clicking the button opens an account-tree selection dialog for that entry.
- Place a Restore rate button beside each Rate field. On explicit click, reload the applicable catalog rate for the entry currency and transaction date under BR-015. Existing base-currency and rate-validation rules remain unchanged.
- When an entry account changes, retain Amount. If the old and new accounts use the same currency, retain the existing Rate, including a manually overridden rate. If their currencies differ, load the default rate for the new currency at the transaction date under BR-015 (base currency rate is 1). Recalculate Base amount using the retained Amount and resulting Rate; update Difference under the existing display rule.
- The Amount cell contains a numeric editing field and a separate read-only currency-code label beside it, for example [50.00] USD. The currency code stays visible during editing, is not part of the editable value, and introduces no additional tab stop. The label updates when the entry account changes.
- In the account-tree dialog, double-clicking an account or selecting it and clicking OK assigns that account to the entry and closes the picker. Groups can be expanded/collapsed but cannot be chosen as an entry account.
- Add entry appends a blank row to the entries table. Remove entry removes the selected row. These changes remain unsaved until the transaction is saved; the existing entry-validity rules still apply at Save.
- Below the entries table, show Difference (the sum of entry BaseAmounts) and the existing Add balancing entry button. Difference updates as entries change. The balancing action retains the existing explicit-click behavior and validation rules (BR-018).

Confirmed by the requesting user in this chat, 2026-10-04; related capability BC-005 and requirement FR-005.

- Double-clicking a transaction row or clicking Edit for the selected transaction opens that transaction in a separate editing dialog.
- Add opens the same dialog for a new unsaved transaction with date/time set to now. From the all-transactions Ledger, it starts with no entries. When the Ledger is filtered by account, it starts with one entry whose account is the selected filter account.
- The Ledger has a Duplicate button. It opens the selected transaction as a new unsaved copy in the transaction dialog, with date/time set to now, under the existing duplication rules (BR-020).
- The Ledger has a Create template action for the selected transaction. It opens a new unsaved template editor with the transaction accounts, amounts and Description copied under BR-022, preserving separate entries. The user chooses the template Name and Group before saving. Opening this editor does not save the template or modify the source transaction; shared template validation and Save/Cancel rules apply.
- The Ledger also has a From template button for creating a transaction from a template under the existing template rules (BR-022; BC-006; FR-006). It opens a template-selection tree dialog. Selecting a template and confirming the selection opens the populated transaction dialog as a new unsaved transaction for review and saving; selecting a template does not itself save the transaction.
- Save closes the dialog after a successful save. A failed save leaves the dialog open with its entered data.
- Cancel discards unsaved changes and closes the dialog. If unsaved changes exist, Cancel or closing the dialog window asks for confirmation before discarding them. Confirming discards the changes and closes the dialog; declining keeps the dialog open with the changes. No discard confirmation is needed when there are no unsaved changes.
- Existing transaction validation and Draft rules remain unchanged.

## Business Capabilities

`BC-###` identifies a high-level Business Capability in this BRD. Detailed Use Cases belong in the TRD as `UC-###-##`, linked to their parent capability; for example, `BC-003` maps to `UC-003-01` for merging category groups. Each detailed use case describes the specific action, alternative flows and expected results, and links to API/BFF operations. Traceability is **Business Capability → Detailed Use Case → API/BFF operations → test scenarios**. The detailed use cases themselves are not created by this BRD revision.

Delivery scope follows the current Scope section: local Setup is current; Azure Setup, Update and Diagnostics are deferred. Relative priority is not separately ranked. All use **ROLE-001**. Given/When/Then statements are **proposed acceptance formulations of cited decisions**, pending draft review; no new business policy is implied.

### BC-001 — Create a Master and start bookkeeping

- Source: current Setup decisions, 2026-12-09; BR-004/017 initial content and precision rules. Role: ROLE-001.
- Trigger: user selects Create from Setup after LocalDb is missing or critically corrupted.
- Preconditions: accessible local Master root; no credentials or internet required. Existing Masters do not prevent creation.
- Main flow: (1) Close the Master-list popup and open creation. (2) Select base currency and amount/rate precisions. (3) Submit Create. (4) Generate a new Master identity and initialize the Master with BR-004 content. (5) Register a new Local copy and obtain its usable database. (6) Install LocalDb and open Ledger.
- Alternate/error flows: Back/X/Esc before execution reopen the list; creation fields reset on reopening. Show operation progress with cooperative cancellation. Creation failure removes its incomplete folder; report cleanup failures with path. Successful Master creation followed by Local download failure preserves Master and returns to Setup. Root access failure shows Retry / Exit. Replace a damaged LocalDb only after acquiring its replacement; no backup. No automatic retries.
- Outcome: usable registered LocalDb associated with the newly created Master, immutable base currency/precisions, and ordinary bookkeeping access.
- Linked requirements: BR-001–BR-004, BR-017; FR-001; NFR-001; SC-001.
- Acceptance scenarios: Given an accessible root with existing Masters, Create produces a different generated Master identity. Given explicit PLN and valid precisions, successful creation provides six roots, PLN rate 1, the permanent PLN rebalancing account and no transactions. Given a failed Local download after Master creation, Master remains and Setup permits a new user choice. Given a missing root, Setup creates it; access failure blocks Create/Connect. Given Back then Create again, creation fields use initial defaults.

### BC-002 — Open LocalDb or connect an installation to a Master

**Cloud Setup target (2026-12-22, BR-001, BR-005, FR-002).** The following scenarios supplement the current local test flow below.

- ROLE-001 can create or open a standalone Local offline. Cloud discovery lists only the selected Owner's Masters. The user can attach to an existing Master or create one from a standalone Local. Neither opening a Local nor switching between Locals requires cloud sign-in.
- With Personal linked to Owner A and Family linked to Owner C in the same installation, synchronizing Personal uses A and synchronizing Family uses C. Never use the last signed-in account merely because it is available.
- After loss of saved credentials, keep existing links and pending work. Successful sign-in as the original Owner resumes the existing registration. Signing in as another Owner must neither transfer the link nor disclose or modify the original Master's data.
- Disconnect requires the authenticated Owner to deactivate only the selected Local registration. Keep the Local data, Master and all other registrations. Inactivity never substitutes for Disconnect. Delete Master is a separate Owner action affecting all linked copies while preserving local data.
- Separate accounts within one Windows user do not isolate different people. Anyone using that Windows session may be able to access local files and cached accounts. A local database password remains a possible later enhancement.

**Current local test Setup**

- Source: current Setup decisions, 2026-12-09. Role: ROLE-001.
- Trigger: application startup or Connect in the Master-list Setup.
- Preconditions: existing readable LocalDb for ordinary use; missing/critically corrupted LocalDb and a selected Master for attachment.
- Main flow: (1) Perform BR-002 startup checks. (2) Open ordinary offline use if checks pass. (3) Otherwise, for missing/corrupted LocalDb, show Setup and list Ids from Master folders containing master.db. (4) User selects a Master and Connect. (5) Check Master usability, register a new Local copy and obtain its database. (6) Install the usable LocalDb and open Ledger.
- Alternate/error flows: file-lock/permission failures show Retry / Exit without Setup. Critical corruption shows a short cannot-continue message with Setup choices. Missing/corrupted selected Master causes an error and return to Setup without a new LocalDb. Download failure before installation returns to Setup for the user's choice. Acknowledgement failure after installation preserves LocalDb and enters synchronization recovery without a new registration. Reinstallation or recovery after corruption registers a new Local copy even for the same Master. Exit closes the application. Existing pending-recovery restrictions remain applicable. Ordinary Download is in Synchronization, not Setup.
- Outcome: ordinary offline work or a newly registered Local copy attached to the selected Master.
- Linked requirements: BR-001–BR-003, BR-005 (local configuration only); FR-002; NFR-001, NFR-002; SC-001, SC-004.
- Acceptance scenarios: Given readable LocalDb, startup needs neither internet nor sign-in. Given critical corruption, Setup opens; a file lock instead shows Retry / Exit. Given two installations, each can connect independently to one Master with a distinct Local registration. Given an unusable selected Master, Connect does not install a LocalDb. Given two launches from one installation folder, activate the existing window; different folders may run simultaneously.

### BC-003 — Maintain groups and classifications

- Source: C Groups/Names/Account lifecycle.
- Trigger: owner creates/edits/moves/merges/deletes organizational data.
- Preconditions: local access; same-type hierarchy.
- Main flow: (1) Select operation. (2) Supply permitted names/descriptions/destination. (3) Enforce uniqueness/dependency rules. (4) Merge moves children/elements, renames incoming collisions and deletes empty source.
- Alternate/error flows: reject root changes, cycles, individual name collisions, nonempty group deletion or classification deletion while used. Merge into parent/another ancestor/root is allowed; root cannot be merge source.
- Outcome: valid organization with references preserved.
- Linked requirements: BR-006–BR-009, BR-011; FR-003; SC-002.
- Proposed scenarios: Given A contains B, when merging A into B, then reject. Given a non-root source and its parent, another ancestor or root as destination, when merging, then move source children/elements to destination, resolve naming collisions and delete the empty source. Given destination Travel, when bulk moving another unique Travel, then rename incoming Travel_1, repeat suffix if occupied. Given root, when renaming, then reject. Given Description is omitted or empty, saving remains allowed if other validation passes.

### BC-004 — Maintain currencies and accounts

- Source: C Currency/Account lifecycle/Names/Precision/Dates.
- Trigger: add/maintain currency, rate or account.
- Preconditions: local access; base currency established.
- Main flow: (1) Add currency/initial rate or maintain ordinary rates. (2) Create account with group/currency and optional classifications. (3) Generate/edit name and Description. (4) Maintain allowed values/restore defaults.
- Alternate/error flows: reject base changes, nonpositive rounded rate, duplicate ISO, protected deletion or currency change on an already saved account. Currency choices come from system culture/region data. One entry per ISO code is required, using the first returned Name/Symbol; account-name order/separator policy is resolved.
- Outcome: usable accounts and rates.
- Linked requirements: BR-008–BR-015, BR-017, BR-021; FR-004; SC-002.
- Proposed scenarios: Given repeated regional entries for one ISO code, when building currency choices, then show one entry with the first returned Name and Symbol. Given prior draft/template use, when references removed and account currency changed, then still reject. Given all classifications absent in slash format and Add currency unchecked, then valid name // generated. Given the same empty classifications, Add currency checked and account currency UAH, then valid name //(UAH) generated. Given a new Local configuration, then Add currency is unchecked. Given Add currency checked, then append the account currency identifier for both base-currency and other-currency accounts. Given `DefaultAccountName` is `{Correspondent}/{Category}/{Project}` and an account was generated as `Alice/Food/Home`, when Correspondent Alice is renamed to Bob, then that account name remains `Alice/Food/Home`. Different LocalDbs may use different default formats. Given new local configuration, then default order is Correspondent, Category, Project and separator is `/`. Given format settings, when choosing an order, then all six permutations are available. Given an empty or whitespace-only separator textbox, when focus leaves it or Save is clicked, then replace the input with /. The textbox accepts at most one character; the saved separator is exactly one non-whitespace character. A single non-whitespace character is valid. Given a rate that rounds to zero at configured RPr, reject. Given dataset creation, persist selected APr/RPr and base currency; later changes are rejected.

### BC-005 — Record, revise or duplicate transactions

- Source: C Transactions/Precision/Currency/Dates.
- Trigger: create/edit/duplicate/delete transaction.
- Preconditions: local access; completeness is required for Confirmed state, not for saving Draft work.
- Main flow: (1) Set time/accounts/amounts/Description. (2) Default rates by transaction date in the current device/UI timezone, permit non-base override/restore. (3) Calculate rounded base amounts. (4) Save a valid balanced complete transaction as Confirmed; otherwise save incomplete or unbalanced work as Draft, whether new or previously saved. (5) Calculate balances on demand.
- Alternate/error flows: fewer than two entries or imbalance permit Draft saving with a persistent warning, provided every present entry is valid. Missing accounts or invalid rates reject the save in either state. A previously Confirmed transaction may return to Draft and loses its accounting contribution. Empty amount becomes zero. Duplicate resets time to now; deletion removes contribution. Numeric-limit failures reject the operation with an error and unchanged existing data. Date and numeric validation remain mandatory in either state; Q-09 records the clarified Draft boundary.
- Outcome: active balanced record or excluded draft; account currency remains immutable from its first save.
- Linked requirements: BR-009, BR-011, BR-015–BR-021; FR-005; SC-002.
- Proposed scenarios: Given complete +100/-100, when saved with Confirmed selected, then active; with Draft or Planned selected, retain that state and exclude it from totals. Given new +100/-99, when saved, then draft excluded from totals. Given 55555.5555 × 0.2222, then 12344.4444; opposite -12344.4444 at 1 balances. Given a Confirmed record, when saving an unbalanced edit, then save as Draft, show a warning and exclude the entire transaction from accounting results. Given zero entries or one valid entry, when saved, then retain a Draft for later repair. Given any larger number of individually valid entries with an unbalanced total, when saved, then retain a Draft; entry count alone imposes no Draft limit. Given an entry without an account or valid rate, when saving in either state, then reject without changing stored data. Given an amount or calculation exceeds supported numeric limits, when the operation is attempted, then reject it, show an error and leave existing data unchanged.

### BC-006 — Reuse transaction templates

- Source: C Templates.
- Trigger: define/apply template or create from transaction.
- Preconditions: local access; group-unique Name and account per entry.
- Main flow: (1) Define accounts/amounts/Description or copy active/draft transaction. (2) Save template. (3) Apply into transaction for review with applicable rates/copied Description. (4) Save under transaction rules.
- Alternate/error flows: empty/unbalanced templates allowed; applying does not save. For empty/single-entry templates, the editor opens with those entries and allows Save as Draft with a warning. User may repair immediately, save for later repair, or cancel without saving. Each present transaction entry must be valid under BR-016 before either Draft or Confirmed saving.
- Outcome: reusable template and optionally reviewed saved transaction.
- Linked requirements: BR-008, BR-009, BR-011, BR-015, BR-022; FR-006; SC-003.
- Proposed scenarios: Given unbalanced draft, when making template, then copy accounts/amounts/Description. Given applied template, then transaction persists only on Save and uses date-applicable rates. Given a single-entry template, when applied and saved, then retain a Draft excluded from accounting results. Given an empty template, then the editor opens empty and permits saving an empty Draft with a visible warning. Given Cancel before saving, then no new transaction is saved.

### BC-007 — Calculate balances and reports

- Source/role: user-confirmed Reporting decisions through 2026-11-19; ROLE-001. Existing Business account-balance operations are unchanged.
- Trigger/preconditions: run a saved Turnover or Balance definition in an accessible Local dataset.
- Main flow: choose dates, resolve automatic boundaries, confirm an estimated report above 60 periods using Run anyway, attempt to remember changed dates without making that a calculation prerequisite, select matching Accounts, calculate classification/combined tables by BR-027, display results and optionally export CSV.
- Alternate/error flows: explicit reversed dates block Run; unresolved/too-late automatic From or no included tables gives No matching data. Empty filters produce a generic warning; identifying the dimension is not required. Declining size confirmation makes no writes. Balance history can precede From. Calculation/export failures follow BR-028.
- Outcome: read-only historical movements or date-valued balances without changing bookkeeping data.
- Linked requirements: BR-010/017/019/021/023–028; FR-007; SC-002/003.
- Acceptance examples from confirmed rules: USD opening 70 at rate 40, turnover 147 with BaseAmounts totalling 6151, closing 217 at rate 43 gives Balance valuation 9331, not 2800+6151. A repeated Account in one transaction uses its last eligible entry's cumulative amount. A July 15–December 15 monthly Balance values the final row on December 15. Turnover net-zero entries remain visible with hiding enabled. Balance classifications with opening balances remain even without in-range movements. A rename-only editor Save cleans missing/redundant selections; Run does not.

### BC-008 — Save and reopen report settings

- Source: C Saved selection/definitions.
- Trigger: organize report groups, or save/reopen, rename, edit, move, favorite or delete a saved report.
- Preconditions: local access; saved type, classification grouping, period, selections and optional dates.
- Main flow: (1) Offer editable default name in `yyyy-MM-dd HH:mm:ss` format. (2) Save choices with the selected ReportGroup and favorite status. (3) Reopen against current hierarchy. (4) Ignore missing references and apply inheritance/overrides; before calculation, choose a date range in the modal pre-run dialog initialized from the saved range and apply BR-026 validation/size confirmation before writing. After accepted Run/Enter (or Run anyway when required), close the date popup, attempt to update only changed saved dates, and calculate on demand using entered dates even if saving failed. Open the read-only result with a UI save warning when needed; unchanged dates require no write. (5) Allow renaming and editing saved instructions, or deleting the saved definition without deleting bookkeeping data.
- Alternate/error flows: duplicate names allowed; missing entities do not block execution. Preserve choices until resave. Reject empty or whitespace-only report names; duplicates allowed. Moves preserve saved explicit choices, including redundant overrides; only resaving recalculates stored IDs. A returning identity resumes its saved choice only while that choice remains stored; every editor Save cleans all filters, including missing IDs and redundant overrides. Q-06 is resolved.
- Outcome: reusable report retaining selection intent as membership changes, updated definition, or deleted definition; bookkeeping data remains untouched by report deletion.
- Linked requirements: BR-024, BR-025, BR-028; FR-008; SC-003.
- Proposed scenarios: Given selected group gains member, then new member inherits unless overridden. Given a saved included/excluded ID is absent from the actual tree, when running the report, then ignore it without modifying saved instructions; if that same ID returns while its saved choice remains, apply that choice again. Given explicitly included subgroup B moves under an excluded parent, when the report runs, then B stays included. Given explicitly excluded B moves under another excluded group, then its saved exclusion remains recorded; only a user save recalculates IDs and may remove that now-redundant exclusion. Given selected Group1, excluded descendant Group2 and included deeper Group4, when Group2 checked again, then whole subtree selected and redundant overrides cleared. Given a saved report, when deleted, then only its calculation definition is removed and accounts/transactions remain unchanged. Given a saved report and changed bookkeeping data, when run again, then results are calculated from current data. Given a new report, then its default name follows `yyyy-MM-dd HH:mm:ss`. Given an empty or whitespace-only report name, when saving, then reject; an existing duplicate name alone does not prevent saving.

### BC-009 — Synchronize business changes

- Source: S Configuration/Conflicts/Deletion/Triggers/No changes.
- Trigger: Sync button or configured start/exit event.
- Preconditions: registered copy, authenticated cloud access, required connectivity.
- Main flow: (1) Prevent editing; wait/inform if another sync active. (2) Apply the deletion acknowledgement threshold under BR-032. (3) Reconcile changes by priority. (4) Enforce validity with silent permitted corrections. (5) Publish master result, obtain local result and confirm receipt. (6) Record acknowledgement; provide latest report.
- Alternate/error flows: no changes either side skips business transfer. Cancel allowed; healthy wait unlimited; inactivity timeout separate. Ordinary startup failure permits offline work; post-publication uncertainty BC-010. Unresolvable conflicts explain/log; combined-case mechanics belong to TRD analysis under settled policy (Q-11).
- Outcome: reconciled business data retaining local configuration, or described failure/recovery state.
- Linked requirements: BR-005, BR-011, BR-029–BR-038; FR-009; NFR-001–NFR-004; SC-004.
- Proposed scenarios: Given Food renamed Groceries locally and Meals on master, when Master priority, then Meals. Given master-deleted account used in offline transaction, then restore dependency despite Master priority. Given neither side changed, then no business transfer and no expiry renewal is needed. Given AmountPrecision and RatePrecision were selected at creation, then all synchronized copies use those immutable System values for calculation and display; their Local account-name preferences remain unchanged. Given mobile-only Android, automatic sync does not start, manual may. Given authorization remembered after successful Create/Open, when normal synchronization runs, then no repeated interactive sign-in is required while cloud access remains authenticated.

### BC-010 — Recover interrupted synchronization

- Source: S Recovery/version direction.
- Trigger: interrupted/uncertain sync or startup with pending recovery.
- Preconditions: pending state, copy; connectivity to resolve outcome.
- Main flow: (1) Block business access. (2) Resolve master acceptance. (3) Preserve unreceived changes or avoid replaying accepted batch. (4) Obtain latest published master including later changes. (5) Confirm installed result and complete recovery.
- Alternate/error flows: unreachable preserves uncertainty/block. Lost receipt repeatable without duplicate application. Interrupted download starts over. Cancel/timeout leaves pending. Android automatic start requires Wi-Fi; manual may use mobile.
- Outcome: consistent usable local data or retained pending state; no rollback of already published master result.
- Linked requirements: BR-005, BR-035, BR-036, BR-038–BR-040; FR-010; NFR-002–NFR-004; SC-004.
- Proposed scenarios: Given lost publication response, then resolve before replay/discard. Given later device publication, when recovering, then latest version obtained. Given pending recovery/no connectivity, then viewing/reports blocked.

### BC-011 — Retired: expired-copy replacement

Removed by user decision on 2026-10-22. Local copies may merge regardless of inactivity; there is no disposal/replacement flow triggered by elapsed time.

### BC-012 — Inspect latest sync result

- Source: S Report/diagnostics.
- Trigger: owner opens Latest result, or the summary opens automatically after a synchronization attempt under BR-043.
- Preconditions: report available in current app session.
- Main flow: (1) Open the latest attempt in a read-only modal popup. (2) Show conflicts/corrections/errors and received created/updated/deleted counts by type. (3) Omit zero values/uploads. (4) Save the displayed summary to a TXT file when the owner chooses Save to file.
- Alternate/error flows: newer attempt replaces report; closure discards it. Critical failures have separate diagnostic logs in a log folder, automatically cleaned up after 7 days. Exact platform-specific paths are technical design details. Full replacement must count business changes rather than every downloaded row as new; calculation is later design.
- Outcome: owner can inspect meaningful latest-attempt results and optionally save their summary to TXT.
- Linked requirements: BR-030, BR-043; FR-012; NFR-005; SC-004.
- Proposed scenarios: Given two categories received/three transactions uploaded, then category received count shown, uploads not counted. Given app closed/reopened, then previous session report not retained. Given a diagnostic log has reached the end of its 7-day retention period, then it is automatically cleaned up.

## Functional Requirements

All capabilities below are first-release decisions from the cited sources; their consolidated wording is Draft, not approved.

| ID | Capability and verifiable outcome | Priority/status | Source | Linked business capabilities/rules |
| --- | --- | --- | --- | --- |
| FR-001 | Select startup mode under BR-002 and create a new local-testing Master plus registered LocalDb with fixed base currency, precisions and agreed initial content. | Current Setup iteration; Draft | User 2026-12-09 | BC-001; BR-001–BR-004, BR-017 |
| FR-002 | For cloud Setup support per-Local account selection and recovery as described in BC-002. For current local Setup open a readable LocalDb offline, or select an existing Master and register/download a new LocalDb through unauthenticated local Setup. Handle corruption separately from access errors. Azure authentication is future scope. | Current Setup iteration; Draft | User 2026-12-09 | BC-002; BR-001–BR-003, BR-005 |
| FR-003 | Maintain valid groups/classifications, including ReportGroup, roots, moves/merges/deletions, naming and favorites filtering. | First release; In Review | C/U | BC-003, BC-008; BR-006–BR-009, BR-011, BR-044 |
| FR-004 | Maintain currencies/rates/accounts with defaults, currency immutability after first save and protected deletion. | First release; In Review | C | BC-004; BR-008–BR-015, BR-017, BR-021 |
| FR-005 | Record/duplicate/edit/delete transactions, enforce balancing/draft rules and calculate balances. | First release; In Review | C | BC-005; BR-009, BR-011, BR-015–BR-021 |
| FR-006 | Maintain/apply templates, create from active/draft transactions without bypassing save rules. | First release; In Review | C | BC-006; BR-008, BR-009, BR-011, BR-015, BR-022 |
| FR-007 | Calculate classification-first Turnover and Balance reports with shared currency columns, effective dates, calendar periods, large-report confirmation and optional Turnover empty-period hiding; display and export the agreed tables. | First release; In Review | User decisions 2026-11-16–19 | BC-007; BR-010/017/019/021/023–028 |
| FR-008 | Organize report definitions in ReportGroup trees with shared group actions and favorites; save/reopen, rename, edit, move, favorite and delete report definitions. Calculate on demand against current data/hierarchy with inherited selections and overrides. Deleting a definition does not delete bookkeeping data. | First release; In Review | C/U | BC-003, BC-008; BR-006, BR-007, BR-008, BR-024, BR-025, BR-028, BR-044 |
| FR-009 | Configure/perform synchronization preserving validity and resolving/reporting conflicts. | First release; In Review | S | BC-009; BR-005, BR-011, BR-029–BR-038 |
| FR-010 | Recover uncertain/partly completed sync without duplicate application/premature loss. | First release; In Review | S | BC-010; BR-005, BR-035, BR-036, BR-038–BR-040 |
| FR-011 | Retired: inactivity expiry and forced fresh download removed. | Removed 2026-10-22 | User decision | BR-041, BR-042 |
| FR-012 | Present the latest sync report in a read-only modal popup with TXT summary export, and provide diagnostics for unresolved critical failures. | Latest sync report: existing delivery scope; Diagnostics: future version within Synchronization (user decision 2026-12-09); In Review | S/U | BC-012; BR-030, BR-043 |

## Business-Facing Non-Functional Requirements

| ID | Expectation | Measure/target/status | Source | Linked business capabilities |
| --- | --- | --- | --- | --- |
| NFR-001 | Offline availability | Ordinary local work without internet/sign-in; current local Setup also needs neither. Remote Setup/cloud synchronization require connectivity in their applicable scope; recovery exceptions remain explicit. | S/F; User Setup clarification 2026-12-09 | BC-001, BC-002, BC-009 |
| NFR-002 | Ownership/accounting integrity | No cross-owner cloud access; exact-zero active rounded totals; dependencies and locks preserved | C/S confirmed | BC-002–BC-007, BC-009, BC-010 |
| NFR-003 | Communication inactivity detection | 30 seconds without response/data, not total duration; healthy queue wait unlimited/cancellable | S confirmed | BC-009, BC-010 |
| NFR-004 | Predictable recovery | No duplicate application; pending recovery blocks access; preserve pending changes regardless of inactivity | User confirmed 2026-10-22 | BC-009, BC-010 |
| NFR-005 | Session-limited report | Latest attempt only, retained until closure; separate diagnostic logs retained for 7 days, then automatically cleaned up | S/U confirmed | BC-012 |

No response-time, dataset-size, accessibility, uptime percentage or quantified performance target was supplied. Approval considers the stated functional acceptance criteria without inventing those targets; exact numeric bounds are reserved for the TRD under resolved Q-05.

## Assumptions and Dependencies

### Facts and decisions

| Statement | Source | Decision owner/date |
| --- | --- | --- |
| Core manual bookkeeping/templates/saved reports/merging first release | C Decisions | Requesting user, 2026-09-25–26 |
| Sync first release on Android/Windows; ordinary use offline | S Scope/Ownership | Requesting user, 2026-09-26–27 |
| First-use/seed content agreed; single-user personal prototype | F/U | Requesting user, 2026-09-27 |
| Multiple masters, local-copy names and multi-user administration version two | S/F Deferred | Requesting user, 2026-09-26–27 |
| Consolidated drafting authorized; no artifact approval inferred | U | Requesting user, 2026-09-27 |

### Assumptions

No remaining unconfirmed assumption is used as an active business rule. Earlier assumptions are resolved in the decision register.

### Decision register and approval item

Resolved rows preserve decisions and must not be re-asked. Q-01 is the remaining approval item. Technical analysis identified in Q-05/Q-11 is required during TRD work and cannot change the business rules without a new decision.

| ID | Question | Decision owner | Impact on draft/approval | Affected IDs |
| --- | --- | --- | --- | --- |
| Q-01 | BRD 0.240 Reporting scope and the Reporting contribution to SC-002/003 approved on 2026-12-09; exact-version approval remains pending for unrelated scope and SC-001/004; historical approval of 0.32 does not approve later changes. No additional performance/capacity target was supplied; none is silently added. | Requesting user | Approval decision pending; not a missing functional requirement | SC-001–SC-004; all BCs |
| Q-02 | Resolved 2026-09-28: Description is optional and visible; previous mandatory-description rejection is superseded. | Requesting user, 2026-09-27 | Closed | BR-009; FR-003, FR-004 |
| Q-03 | Resolved: per-LocalDb `DefaultAccountName`; six field orders; one non-whitespace separator, with empty or whitespace-only textbox input defaulting to / on focus loss or Save. Initial order: Correspondent, Category, Project. Initial separator: `/`. Existing account names do not change automatically after classification renames. | Requesting user, 2026-09-27 | Closed; original order/separator decisions and the currency-checkbox default are settled | BR-012; FR-004 |
| Q-04 | Resolved: use supplied CultureInfo/RegionInfo approach; keep one entry per ISO currency code using the first returned Name and Symbol. Superseded 2026-10-09: only Name is editable (1–6 characters), initially Code; EnglishName and Symbol remain read-only. | Requesting user, 2026-09-27 | Closed | BR-013; FR-004 |
| Q-05 | Resolved: APr/RPr are creation-time immutable System settings; calculations follow BR-017/018. APr/RPr ranges 0–4 and defaults 2/4 are confirmed. Display uses APr for amounts/BaseAmount and RPr for rates, without an independent display setting. Numeric overflow handling remains rejection without mutation; exact numeric bounds belong in TRD. | Requesting user, 2026-09-28 | Closed at business level; exact numeric bounds remain technical | BR-005/017/018; FR-001/004/005/009 |
| Q-06 | Resolved: partial checkbox and inherited/explicit selections; read/Run never normalize choices. Every editor Save cleans all filters, including missing IDs and redundant overrides; selected existing empty groups remain. A returning identity resumes a choice only if it survived the last cleanup. | Requesting user, 2026-09-27 and 2026-11-16/19 | Closed | BR-024, BR-025; FR-007, FR-008 |
| Q-07 | Resolved: allow report rename/edit/delete; delete only calculation instructions. Default name is `yyyy-MM-dd HH:mm:ss`; reject empty/whitespace-only names; duplicates allowed. | Requesting user, 2026-09-27 | Closed | BR-028; FR-008 |
| Q-08 | Resolved: a non-root group may merge into its parent, another ancestor or the root. Root as source and descendant as destination remain forbidden. | Requesting user, 2026-09-27 | Closed | BR-007; FR-003 |
| Q-09 | Resolved 2026-10-01: Drafts relax only the minimum entry count and exact balance requirement. Zero or one entry is allowed, but every present entry requires an existing account, a valid rate and numeric amount (zero allowed). Date and numeric validation still apply. Previously Confirmed transactions may return to Draft. At least two valid entries and exact zero are required for automatic Confirmed state. Drafts can be copied into templates under the existing template rules. | Requesting user | Closed; invalid entries cannot be persisted by selecting Draft | BR-015–BR-022; FR-005, FR-006 |
| Q-10 | Resolved for version one: backup/restore deferred to version two. Azure-side-only backup/restore is the user-proposed direction; detailed policy remains future work. | Requesting user, 2026-09-27 | Closed for version one; version-two design pending | BC-010, BC-011; SC-004 |
| Q-11 | Business policy already settled: whole-version priority is subordinate to validity; restore dependencies, resolve name/currency/rate conflicts under BR-029–BR-033, and explain/log cases with no valid resolution. Combined-case algorithms and initial-rate remapping belong to TRD analysis. Return only genuinely new business-policy conflicts for decision; never silently relax rules. | S Priority/Dependencies/Uniqueness | Closed as generic business blocker; technical analysis remains required | BR-029–BR-033; FR-009 |
| Q-12 | Resolved: write diagnostic logs to a log folder; retain for 7 days, then automatically clean up. Exact platform-specific folder paths belong to technical design. Share/Export logs was proposed but not selected. | Requesting user, 2026-09-27 | Closed at business level | BR-043; FR-012 |
| Q-13 | Resolved: Setup errors return to the Master list; retries are manual. Preserve a successfully created Master if Local download fails; the user may Connect to an available Master or Create another. Failed Master creation cleans up only its incomplete folder and reports cleanup failures. Registration retry identity remains TRD work. | User 2026-12-09 | Closed at business level | BC-001, BC-002 |
| Q-14 | Local Setup requires no credentials. Cloud v1 uses verified email and Email OTP under BR-005. | Requesting user | Closed for authentication method | BR-003, BR-005, FR-001, FR-002, FR-009 |
| Q-15 | Resolved: reinstalling the app registers a new local copy; the old registration has no inactivity deadline. Retry duplicate-prevention mechanics remain later technical design. | Requesting user, 2026-09-27 | Closed for reinstallation behavior | FR-002, FR-010, FR-011 |
| Q-16 | Current local Setup requires no network. For network operations in their applicable scope, manual actions may use any internet connection; automatic actions require Wi-Fi to start. Existing continuation after Wi-Fi loss remains unchanged. | User 2026-12-09; earlier network rules | Closed | BC-001, BC-002, BC-009–BC-011 |
| Q-17 | Resolved: add ReportGroup as the sixth hierarchy, with shared group actions/rules, report Group picker, favorites for groups/reports and report double-click Run. Search/Next/Previous is also accepted for the existing Category/Project/Correspondent checkbox trees and does not change their checkbox selections. | Requesting user, 2026-10-05 | Closed | BC-003, BC-007, BC-008; BR-006, BR-007, BR-008, BR-024, BR-028, BR-044; FR-003, FR-007, FR-008 |
| Q-18 | Customer subscription management (status, payment, renewal, plan changes and cancellation) is deferred to v2. Cloud billing remains open. Discuss how Microsoft charges DEHB for Azure infrastructure and External ID usage separately from how DEHB charges customers for synchronization. Which costs and usage limits should inform pricing? | Product owner | Discussion only. No pricing or billing policy selected. | BR-005, BC-001, BC-002 |

### Current release preparation

The application is not in production. Current schema changes are prepared by updating initial scripts and initial data and creating fresh development databases. Migrating existing development reports is not an acceptance requirement for this change. This clarification does not authorize deleting databases during requirements discussion.

### Dependencies

| Dependency | Owner/source | Required by | Status |
| --- | --- | --- | --- |
| Exact-version approval and later technical analysis | Requesting user; C/S/F/U | TRD drafting and implementation handoff respectively | Approval pending; business decisions recorded |
| Internet/cloud service for setup/sync/recovery | S/F | BC-001, BC-002 setup, BC-009–BC-011 | Confirmed; uptime target unknown |
| Device timezone/currency defaults | C/U | BC-004, BC-005, BC-007 | Timezone and culture/region source settled; one entry per ISO code with first returned Name/Symbol confirmed |
| Later technical requirements and verification | TRD phase after BRD approval | Implementation handoff | Not authorized by draft |

Technical preferences remain in [core discovery](001-personal-bookkeeping/discovery.md), [sync discovery](002-synchronization/discovery.md), [first-use discovery](003-first-using/discovery.md) and unchanged [legacy TRD](TRD.md): SQLite local/master files, Azure Functions/hardcoded prototype address, SQLite Admin.db then Microsoft SQL Server administration in version two, version publication and SyncId/acknowledgement, parent references and saved-report representation. User additionally requires two configuration tables in the database, System and Local; System synchronizes and Local does not. These are design inputs, not new business requirements. Hosting, schema, serialization, atomic activation/publication, metadata isolation, snapshot cleanup, initial-rate sentinel, log storage and report-count calculation belong in later technical work. Startup existence-only selection is distinct from sync download/activation safeguards.

### User-supplied currency catalog example

Source: requesting user, current BRD review, 2026-09-27; reaffirmation of the earlier example. Preserved as technical input for later TRD, not newly generated implementation. It enumerates all cultures, skips neutral cultures, skips conversions that fail, and maps region currency values. The sample does not itself deduplicate repeated ISO codes. The user subsequently confirmed one available-list entry per ISO code; apply that requirement in addition to the supplied example. For each ISO code, retain the first returned Name and Symbol (user confirmation). BR-013 also requires uniqueness among currencies created in bookkeeping.

```csharp
private static IEnumerable<RegionInfo> GetRegionInfos()
{
    return CultureInfo.GetCultures(CultureTypes.AllCultures)
        .Where(c => !c.IsNeutralCulture)
        .Select(c =>
        {
            try
            {
                return new RegionInfo(c.Name);
            }
            catch
            {
                return null;
            }
        })
        .OfType<RegionInfo>();
}

public static List<CurrencyProfile> GetListOfAvailableCurrencyData()
{
    return [.. GetRegionInfos()
        .Select(ri => new CurrencyProfile
        {
            Code = ri.ISOCurrencySymbol,
            Symbol = ri.CurrencySymbol,
            EnglishName = ri.CurrencyEnglishName
        })];
}
```

## Risks

| Risk | Business impact | Mitigation/question | Owner/status |
| --- | --- | --- | --- |
| Inactive copies delay deletion cleanup | Previously acknowledged copies can delay deletion cleanup indefinitely under BR-032 | Preserve markers; no automatic deregistration by age | Consequence of no-expiry decision |
| Conflict priority discards losing versions | Concurrent edits may be lost | Validity overrides/report; no edit-history promise | Owner; S confirmed |
| Unknown sync outcome while offline | Recovery blocks bookkeeping access | Preserve pending state until resolved | Owner; S confirmed |
| Current membership/classification affects historical reports | Earlier-period results can change | Intentional behavior; saved explicit choices retained and reapplied as agreed | Owner; confirmed |
| Lost credentials; no first-version backup/restore | Cloud reconnection/recovery may be unavailable | Credential change/recovery and backup/restore deferred to version two; required-fields-only initial validation and remembered authorization for normal sync are settled | Owner; deferrals confirmed |

## Deferred Requirements

| Candidate | Source/decision | Revisit trigger/owner | Status |
| --- | --- | --- | --- |
| Multiple separate masters/startup choice; local-copy display names | S | Version two; owner | Deferred |
| Multi-user administration | F refines S | Version two; owner; no shared ownership implied | Deferred |
| Account/Account Group report grouping | C 2026-09-26 correction | Next version; owner | Deferred |
| Database templates for initial setup | F | Future version unspecified | Deferred |
| Browser/Apple clients | S | Later version unspecified | Deferred |
| Backup and restore | U, 2026-09-27; Azure-side-only proposed | Version two; owner | Deferred; detailed policy pending |
| Additional sign-in methods and MFA | Requesting user | Future review | Deferred |
| Bank imports, archive flags, other account presets (excluding the initialization rebalancing account) | C | Later version | Deferred |
| Bulk account copying/bulk default-name restoration/smarter missing-value formatting | C | Future work | Deferred |
| Alternative cloud provider | S | Possible later consideration; no commitment | Deferred candidates |

Backup/restore is deferred to version two (user decision, 2026-09-27). User proposed Azure-side-only backup/restore; coverage, retention, restore behavior and treatment of existing local copies remain future-version decisions.

## Traceability Summary

| Outcome | Success | Business capability | Rules | Functional | NFR | Source/status |
| --- | --- | --- | --- | --- | --- | --- |
| Initialize bookkeeping | SC-001 | BC-001 | BR-001–BR-004 | FR-001 | NFR-001 | F; confirmed source/Draft wording |
| Open offline/add device | SC-001, SC-004 | BC-002 | BR-001–BR-003, BR-005 | FR-002 | NFR-001, NFR-002 | F/S |
| Valid organization | SC-002 | BC-003 | BR-006–BR-009, BR-011 | FR-003 | NFR-002 | C |
| Accounts/currencies | SC-002 | BC-004 | BR-008–BR-015, BR-017, BR-021 | FR-004 | NFR-002 | C |
| Correct transactions | SC-002 | BC-005 | BR-009, BR-011, BR-015–BR-021 | FR-005 | NFR-002 | C |
| Reuse templates | SC-003 | BC-006 | BR-008, BR-009, BR-011, BR-015, BR-022 | FR-006 | NFR-002 | C |
| Meaningful totals | SC-002, SC-003 | BC-007 | BR-010, BR-019, BR-021, BR-023, BR-024, BR-026, BR-027 | FR-007 | NFR-002 | C |
| Reusable reports | SC-003 | BC-008 | BR-006, BR-007, BR-008, BR-024, BR-025, BR-028, BR-044 | FR-008 | None separately specified | C/U |
| Reconcile work | SC-004 | BC-009 | BR-005, BR-011, BR-029–BR-038 | FR-009 | NFR-001–NFR-004 | S |
| Recover sync | SC-004 | BC-010 | BR-005, BR-035, BR-036, BR-038–BR-040 | FR-010 | NFR-002–NFR-004 | S |
| Expired-copy replacement retired | SC-004 | BC-011 retired | BR-041, BR-042 | FR-011 retired | NFR-004 | User decision 2026-10-22 |
| Inspect sync results | SC-004 | BC-012 | BR-030, BR-043 | FR-012 | NFR-005 | S |

### Legacy identifier continuity

Legacy IDs remain permanent aliases or explicitly superseded references; never reuse for unrelated meanings. New IDs normalize the consolidated template. Discovery preserves historical rules and corrections.

| Legacy ID | Current equivalent/disposition |
| --- | --- |
| BRD-GRP-001 | BR-006; six single-root hierarchies, with Reports added in the current controlled revision |
| BRD-GRP-002 | BR-006 business hierarchy; self-parent/foreign-key details retained in C for later TRD |
| BRD-GRP-003 | BR-006; child-collection representation remains technical source input |
| BRD-GRP-004 | BR-006; group membership/collection representation in C |
| BRD-GRP-005 | BR-006 mandatory same-type group; foreign-key representation in C |
| BRD-GRP-006 | BR-010 classification meanings |
| BRD-ACC-001 | BR-010 mandatory currency |
| BRD-ACC-002 | BR-010 independent optional classifications |
| BRD-ACC-003 | Superseded by BR-011 currency immutability after first successful account save; standalone sync lock trigger not reintroduced |
| BRD-REP-001 | FR-007/BR-023–BR-027; refined report rules |
| BRD-CUR-001 | BR-003/BR-004 base selection |
| BRD-CUR-002 | BR-004 immutable base |
| BRD-CUR-003 | BR-014/BR-015 relative rates; collection representation in C |
| BRD-CUR-004 | BR-014 base rate 1 |
| BRD-TXN-001 | FR-005 transaction entry |
| BRD-TXN-002 | BR-016/BR-020/BR-021 occurrence; optional text renamed Description |
| BRD-TXN-003 | BR-016 minimum two entries for Confirmed transactions; Drafts may have fewer, but every entry must be valid |
| BRD-TXN-004 | BR-015–BR-017 account/currency/amount/rate |
| BRD-TXN-005 | BR-018 rounded base amount |
| BRD-TXN-006 | BR-018 exact zero for active transactions; drafts permitted |
| BRD-TXN-007 | Superseded BR-019: drafts excluded from calculations but may synchronize/create templates |

## Clarification Log

### 2026-12-22 — Cloud account selection

The requesting user selected option C over the earlier one-account-per-installation proposal. The Local determines the Owner for synchronization. Loss of credentials does not end a registration (BR-001, BR-005, BR-041, BC-002). The product owner still needs to decide how to select an account for an unlinked Local, retire a lost device and handle pending changes during Disconnect or Master deletion before cloud Setup approval.
### 2026-12-08 — Reconciliation with current Reporting TRD

- Request: align BRD with the latest TRD decisions and remove cross-document contradictions.
- Sources: user confirmations in this conversation through 2026-12-07, TRD revisions 0.254–0.274, and the explicit reconciliation request on 2026-12-08.
- Applied in place: best-effort date persistence and failure outcomes; asynchronous preparation/cancellation; calculation-start date; one save/calculation progress popup; warning ownership; CSV compact timestamp, suffixes, retained partial files and missing From; report typography, geometry and overflow. No new business alternatives were selected.
- Affected IDs: BR-023–028; BC-007/008; FR-007/008; inherited UI/error rules only where Reporting overrides them. Current BRD is 0.240 Draft; prior approvals are unchanged.

This log preserves decision history, including superseded questions and answers. It is not a second active requirement definition. Current Reports/Results, BC-007/008 and FR-007/008 take precedence for Reporting.
### 2026-12-07 — Configurable result-region backgrounds

- Request: add JSON-configured background colors for the upper/lower regions and the middle region, allowing users to choose matching or contrasting colors.
- Accepted requirement: expose two background settings in the portable appearance JSON: a shared top/bottom background and a separate middle background. Equal and different values are both valid; existing startup application of appearance settings applies.
- Affected items: BR-028 Results and export; BC-007; FR-007.
- Source: requesting user, this conversation, 2026-12-07. No default colors selected; no TRD or implementation change.
### 2026-12-07 — CSV metadata, Balance visibility and configured region heights

- Question 1: "CSV metadata теж змінюємо на Name, Range, Type, Period, Grouping, Empty rows у такому порядку?"
- Accepted answer: yes; UI and CSV share the new metadata labels and order.
- Question 2: "Balance: рядок Empty rows приховуємо? Для нього hiding не застосовується."
- Accepted answer: yes; omit Empty rows for Balance in UI and CSV.
- Question 3: "Висоти header/footer задаємо в JSON, як dimensions інших UI elements?"
- Accepted answer: yes; configure both fixed region heights in the portable JSON appearance settings.
- Affected items: BR-028 Results and export; BC-007; FR-007.
- Source: requesting user, this conversation, 2026-12-07. No TRD or implementation change.
### 2026-12-07 — Three-region results and scrollable metadata

- Question 1: "Rates: width для rate columns така сама, як для amount columns, чи окрема в JSON?"
- Accepted answer: "так", interpreted as accepting the first option, shared rate/amount width. This interpretation was stated to the user.
- Question 2: "Horizontal scrolling: date columns прокручуються разом з amounts чи залишаються fixed зліва?"
- Accepted answer: everything scrolls horizontally; no frozen date columns.
- Question 3: "Metadata: показуємо компактно в один рядок із переносом при звуженні results window? Вона залишається над header, а область tables відповідно зменшується."
- Accepted answer: replace that proposal with three regions. Fixed-height top contains headers; fixed-height footer has buttons right and errors/warnings left, with full overflow text in a tooltip. The middle scrolls and contains metadata and tables without headers except Rates. Metadata is a borderless, headerless two-column table with rows Name, Range (from ... to ...), Type, Period, Grouping, Empty rows (visible/hidden).
- Affected items: BR-028; BC-007; FR-007. Supersedes fixed metadata, a growing footer and omission of Name in UI metadata. CSV metadata alignment and Balance Empty rows presentation remain unresolved.
- Source: requesting user, this conversation, 2026-12-07. No TRD or implementation change.
### 2026-12-06 — CSV row labels and Total caption

- Question 1: "У CSV теж залишаємо Start порожньою, а label записуємо в End, як у цьому прикладі?"
- Accepted answer: yes; two-date-column CSV tables place supporting/total row labels in End and leave Start blank.
- Question 2: "У CSV також використовуємо Open.Bal. / Clos.Bal., чи залишаємо повні назви?"
- Accepted answer: yes to the abbreviations; use Open.Bal. and Clos.Bal. in CSV as in UI.
- Question 3: "Total Turnover у UI скорочуємо до Turnover, щоб він теж уміщувався в date column?"
- Accepted answer: use Total instead. The display caption changes; the total-turnover calculation is unchanged.
- Affected items: BR-027/028; Results and export; BC-007; FR-007.
- Source: requesting user, this conversation, 2026-12-06. No TRD or implementation change.
### 2026-12-06 — Abbreviated balance labels and single-line section titles

- Question 1: "Довгі row labels: якщо Opening Balance не вміщується в date column, переносимо текст і збільшуємо row height, без обрізання?"
- Accepted answer: use Open.Bal. and Clos.Bal. abbreviations instead of wrapping the full opening/closing balance labels.
- Question 2: "Довгі section titles: Category/Correspondent/Project name теж переносимо на кілька рядків, щоб було видно повністю?"
- Accepted answer: no; keep names on one line and allow horizontal scrolling for overflow.
- The user requested an explanation of the third question about CSV label placement; no CSV change is accepted in this turn.
- Affected items: BR-027/028; Results and export; BC-007; FR-007.
- Source: requesting user, this conversation, 2026-12-06. No TRD or implementation change.
### 2026-12-06 — Day column, Turnover row labels and empty result placement

- Question 1: "Turnover з Period = Day: теж показуємо дві columns Start/End з однаковою date? Раніше для Day була погоджена одна Date."
- Accepted answer: Day has one Date column; retain that exception.
- Question 2: "Opening Balance / Total Turnover / Closing Balance: у Turnover їхні labels займають об’єднану область двох date columns, без dates?"
- Accepted answer: do not merge cells; place the label in the second column on that row and leave the first column empty. This applies to the two-date-column layout.
- Question 3: "Порожній result: No matching data показуємо в області tables, а нижню панель залишаємо для warnings? Metadata та column header залишаються видимими."
- Accepted answer: yes; keep metadata/header and put the empty-state message in the table area, with warnings in the footer.
- Affected items: BR-027/028; Results and export; BC-007; FR-007.
- Source: requesting user, this conversation, 2026-12-06. No TRD or implementation change.
### 2026-12-06 — Run anyway confirmation and separate date columns

- Question 1: "Приймаємо цей flow?" Context: Run performs Prepare; an excessive period estimate leaves the runner open with a bottom warning and replaces Run with Run anyway; date changes reset it to Run.
- Accepted answer: yes; replace the button with Run anyway. Preparation is on demand, not on every date change.
- Question 2: "Для порожнього filter показуємо warning у results без додаткового confirmation?"
- Accepted answer: the user describes blank date boundaries (from the beginning through today) as normal and states that confirmation is required only above 60 periods. This does not change BR-023 empty classification-selection semantics.
- Question 3: "Для Week/Month/Year об’єднуємо Start і End в одну column Period із date range?"
- Accepted answer: no; Turnover has two columns, Start and End, while Balance has one Date column. The existing Turnover Day exception needs a focused follow-up.
- Affected items: BR-023/026/027/028; Reports — main screen; BC-007/008; FR-007/008.
- Source: requesting user, this conversation, 2026-12-06. No TRD or implementation change.
### 2026-12-06 — Bottom validation messages, Run-only size warning and amount widths

- Question 1: "Validation dates у editor. Якщо обидві dates задані й From > To, показуємо error біля dates та вимикаємо Save, як уже погоджено для Run?"
- Accepted answer: disable Save, but place errors and warnings at the bottom in both editor and runner, consistent with the UI; do not put errors beside fields. Runner From > To disables Run.
- Question 2: "Warning понад 60 periods. Показуємо лише під час Run. Звичайний Save у Report editor зберігає settings без цього confirmation, бо calculation не запускається. Підходить?"
- Accepted answer: yes; only Run requests the size acknowledgment.
- Question 3: "Column widths у results. Задаємо в JSON окремі widths для date columns, currency amounts і All (Base); усі currency columns мають однакову width. Якщо не вміщуються — horizontal scrolling. Підходить?"
- Accepted answer: configure the first date/period column width and a common width for all amounts, including All (Base). The mention of one period column requires clarification against the existing Start/End layout.
- Additional input: runner contains only From/To and Cancel/Run plus bottom messages. A valid warning-free Run shows results. The user questions a second Run click after a warning and asks for alternatives; no replacement acknowledgment UX is accepted yet.
- Affected items: BR-026/028; Reports — main screen; Results and export; BC-007/008; FR-007/008.
- Source: requesting user, this conversation, 2026-12-06. Bottom-message changes are recorded for Reporting; no unrelated UI implementation or TRD change.
### 2026-12-06 — Calculating popup close behavior

- Question: "У Calculating popup вимикаємо закриття через × та Esc, щоб він закривався лише після завершення або error?"
- Accepted answer: yes; disable closing through × and Esc, and close the popup automatically after calculation completes or fails.
- Affected items: Reports — main screen; BR-028; BC-007; FR-007.
- Source: requesting user, this conversation, 2026-12-06. Resolves the unanswered third question recorded in revision 0.230. No TRD or implementation change.
### 2026-12-06 — Report Description and date clearing

- Question 1: "Description у Report editor. Воно вже передбачене загальними rules, але пропущене в layout. Додаємо однорядковий optional TextBox після Name, як у Template editor?"
- Accepted answer: yes; show optional single-line Description immediately after Name.
- Question 2: "Очищення dates. From і To можуть бути порожніми. Додаємо кнопку × біля кожного date control? Порожнє From означає початок доступної history, порожнє To — today."
- Accepted answer: yes; each date control has a clear button, with unchanged BR-026 automatic-date resolution.
- Affected items: Reports — main screen; BR-009/026/028; BC-007/008; FR-007/008.
- Source: requesting user, this conversation, 2026-12-06. The third question about disabling Calculating popup close-button/Esc received no answer and remains unresolved. No TRD or implementation change.
### 2026-12-06 — Filter focus, Enter and wrapping result warnings

- Question 1: "Click на назві row лише ставить focus, а selection перемикається кліком саме на checkbox або Space?"
- Accepted answer: yes; a row-text click focuses the row without toggling its checkbox; checkbox click or Space toggles selection.
- Question 2: "Enter у filter popup приймає вибір і закриває popup, як OK?"
- Accepted answer: yes; Enter performs OK, overriding the generic Enter-matches-double-click rule in this popup mode.
- Question 3: "Довгі warnings переносимо на кілька рядків, збільшуючи висоту нижньої панелі; buttons залишаються справа?"
- Accepted answer: yes; warnings wrap and increase the footer height, while buttons stay anchored to the bottom-right corner.
- Affected items: Reports — main screen; BR-024/028; Results and export; BC-007/008; FR-007/008.
- Source: requesting user, this conversation, 2026-12-06. No TRD or implementation change.
### 2026-12-06 — Root versus All, filter interaction and results footer

- Question 1: "Root у filter popup. Окремий All уже керує всім tree. Пропоную Root залишити для структури, але без checkbox, щоб не дублювати All. Підходить?"
- Accepted answer: rejected. Root selects/clears the tree except Unassigned; All selects/clears everything, including Unassigned. This supersedes earlier tree-only All behavior and removal of the Root checkbox.
- Question 2: "Double-click у filter popup. Пропоную: на group — expand/collapse, на element — перемикання checkbox. Popup залишається відкритим; вибір приймається кнопкою OK. Підходить?"
- Accepted answer: click and Space toggle checkboxes; the triangle and Left/Right Arrow control expansion. Double-click expands/collapses groups only and is ignored for elements. Row-text click scope and Enter behavior await clarification.
- Question 3: "Warnings у results. Пропоную показувати їх під metadata, над спільним header, без додаткового modal popup. Наприклад: One of the filters selects nothing. Підходить?"
- Accepted answer: metadata remains at the top; add a bottom panel with red warnings on the left and Close/Export buttons on the right.
- Affected items: BR-024/028; Reports — main screen; Results and export; BC-007/008; FR-007/008.
- Source: requesting user, this conversation, 2026-12-06. No TRD or implementation change.
### 2026-12-05 — Fixed metadata and shared result column header

- Question 1: "Приймаємо один fixed header для всіх основних tables, включно з combined table?"
- Accepted answer: yes; use one shared fixed column header. Classification and combined sections below it contain titles and rows without repeated headers; columns align with the shared header during horizontal scrolling.
- Question 2: "Rates залишаємо внизу з власним header, який прокручується разом із нею?"
- Accepted answer: yes; Rates remains last and its own header scrolls with the table.
- Question 3: "Metadata (Type, Grouping, Period, From, To) розміщуємо над fixed header, теж без vertical scrolling?"
- Accepted answer: yes; metadata stays fixed above the shared header. The existing metadata order and Turnover-only Hide empty periods field remain unchanged.
- Affected items: BR-028 Results and export; BC-007; FR-007.
- Source: requesting user, this conversation, 2026-12-05. This UI layout does not change CSV's per-table headers. No TRD or implementation change.
### 2026-12-05 — Result dimensions on reopening and single-line filter summaries

- Question 1: "Розміри results: кожне відкриття бере width/height із JSON, без запам’ятовування ручного resizing?"
- Accepted answer: yes; use JSON dimensions on every opening and do not retain manual resizing.
- Question 2: "Довгий filter summary: TextBox залишається однорядковим, повний текст показуємо через tooltip?"
- Accepted answer: keep a single-line TextBox, but provide no tooltip; the user opens the popup to inspect selections.
- Affected items: Windows application and window state; Reports — main screen; BR-028; BC-007/008; FR-007/008.
- Source: requesting user, this conversation, 2026-12-05. The shared-header proposal remains exploratory and is not recorded as an accepted requirement. No TRD or implementation change.
### 2026-12-05 — Group summaries, indeterminate All and resizable results

- Question 1: "Якщо вибрана група, що містить лише дві Category, показуємо Multiselection? Selected Cat1, Cat2 — лише коли Category вибрані окремо."
- Accepted answer: yes; group-based selection uses Multiselection unless Selected all applies. Name lists require individually selected elements.
- Question 2: "Якщо вибрана лише частина tree, checkbox All показує minus; натискання вибирає все. Підходить?"
- Accepted answer: yes; All is indeterminate for a partial tree selection and clicking it selects all tree groups/elements. Unassigned remains independent.
- Question 3: "Report results робимо resizable, а початкові width/height задаємо в JSON?"
- Accepted answer: yes; report results are resizable with initial width/height in the portable JSON appearance settings. Retention of resized dimensions is not established by this answer.
- Affected items: Windows application and window state; Reports — main screen; BR-024/028; BC-007/008; FR-007/008.
- Source: requesting user, this conversation, 2026-12-05. No TRD or implementation change.
### 2026-12-05 — Reporting filter summary labels

- Question 1: "Для другого checkbox приймаємо назву Unassigned?"
- Accepted answer: yes; label the independent unassigned-account checkbox Unassigned.
- Question 2: "Коли нічого не вибрано, показуємо Selected none?"
- Accepted answer: yes; show Selected none when neither the tree nor Unassigned is selected.
- Question 3: "Пропоную Unassigned відображати окремим suffix: Selected all + Unassigned, Selected Cat1, Cat2 + Unassigned, Multiselection + Unassigned; якщо вибрано лише його — Unassigned. Підходить?"
- Accepted answer: yes; append + Unassigned to the nonempty tree summary, or show Unassigned alone when only that checkbox is selected.
- Affected items: BR-024; Reports — main screen; BC-007/008; FR-007/008.
- Source: requesting user, this conversation, 2026-12-05. No TRD or implementation change.

### 2026-12-05 — Fixed editor dimensions and compact Reporting filter selection

- Question 1: "Розміри інших popup. BRD зараз визначає pickers і transaction/template editors як resizable. Замінюємо це загальним правилом: усі popup fixed-size, крім report results?"
- Accepted answer: transaction/template editors are fixed-size with dimensions in JSON; verify the implementation. No blanket resizing exception for results was accepted. Verification: Assets/uisettings.json supplies 1120 by 800 for both editors; UiSession.Transactions.cs passes these dimensions to EditorWindow, whose fixed-size branch disables resizing.
- Question 2: "Date shortcuts. Раніше погоджені кнопки Current week/month/year теж прибираємо, залишаємо лише From/To date controls?"
- Accepted answer: yes; remove those shortcuts.
- Question 3: "Filter summaries. У fixed-size editor довгі списки вибраних Category/Correspondent/Project показуємо в multiline read-only textbox із vertical scrolling?"
- Accepted answer: no; each filter uses a TextBox/button opening the familiar classification treegrid with checkboxes for every group/element, plus separate All and unassigned-account checkboxes above it. Use compact summaries; exact labels and boundary cases remain under discussion.
- Affected items: Windows application and window state; Reports — main screen; BR-024/026/028; BC-007/008; FR-007/008.
- Source: requesting user, this conversation, and read-only verification of the cited UI sources. No implementation or TRD change.

### 2026-12-05 — Reporting editor size, calculation indicator and date controls

- Question 1: "Report editor: чи робимо його resizable зі збереженням розмірів?"
- Accepted answer: the Report editor has fixed dimensions. The user also describes other non-main windows as fixed; that broader statement conflicts with existing picker/editor sizing rules and awaits scope clarification. Report-result resizing was tentative, not a new decision.
- Question 2: "Calculation: показуємо modal «Calculating…» з кнопкою Cancel чи без неї?"
- Accepted answer: show a modal calculation indicator without Cancel; calculation is expected to be brief, without a specified time limit.
- Question 3: "Run dates: Previous/Next зсуває dates на один збережений Period — Day, Week, Month або Year?"
- Accepted answer: no Previous/Next date navigation. From/To are filter dates chosen through date controls; Day/Week/Month/Year is independent time grouping chosen through a combo. Current-period shortcut retention is unresolved.
- Affected items: Reports — main screen; BR-026/028; BC-007/008; FR-007/008.
- Source: requesting user, this conversation. Only this BRD is revised; TRD alignment is downstream work.

### 2026-10-08 — Business-only increment and account-reference guards

User accepted tracking current account references in open existing transaction/template editors, checking every UI account-delete path before the service call, and removing protection when the editor closes. Persisted-reference checks remain in the service. User then requested a complete Business UI flow using an existing Local database and postponement of all other subdomains, including Reports, Synchronization and Help. Existing decisions are preserved; only actual Business integration gaps require further discussion.


### 2026-10-08 — Account-name properties and currency validation

Source: requesting user explicitly agreed to conditional CurrencyId validation and selected AccountNameOrder, AccountNameSeparator and AccountNameAddCurrency. The order name is unchanged; the other two names replace DefaultAccountNameSeparator and AddCurrencyToAccountName in current contracts. The saved LocalConfig bool controls the suffix. Empty currency is allowed for name generation with the flag off; flag on requires a valid currency, and Restore default name is disabled until it is chosen. Historical names below remain provenance.


### 2026-10-08 — Configuration flag source correction

The user rejected nested Local/System read objects because an existing function returns one flat POCO. Save includes only editable fields. Account-name generation reads the bool AddCurrencyToAccountName from LocalConfig; this supersedes the earlier bool parameter requirement.


### 2026-10-08 — Four-rule consistency cleanup

Source: requesting user, explicit four answers and Make cleanup. Updated BR-005/009/013/014/016/017/029 and affected acceptance scenarios. Local is the default; only CurrencyRate has Description among currency/rate entities; configured amount/rate precisions apply to calculation and display; Drafts have no separate entry-count limit and every present entry must remain valid. Historical superseded decisions below are retained as history. Review checklists for BRD 0.212/TRD 0.222 are historical and do not constitute a re-review of this revision.


### 2026-09-28 — Local calendar dates with UTC timestamp storage

- Confirmed explanation: transactions remain stored in UTC; CurrencyRate.Date is DateOnly without timezone conversion; rate lookup and report calendar grouping use the current UI/device timezone.
- Accepted answer: “agree. Make corrections”, following clarification of the UTC+8 example.
- Source: requesting user in this chat. Explicit request authorizes correcting both BRD and TRD for this rule.
- Affected IDs: BR-014/015/021/026; BC-004/005/007.
- Example: January 1 04:00 at UTC+8 is stored as December 31 20:00 UTC but selects the rate applicable on January 1. January 1 reporting spans December 31 16:00 UTC inclusive to January 1 16:00 UTC exclusive.
- This controlled Draft 0.33 revision preserves the prior approval provenance below; the 0.32 approval does not cover this modified version.

### 2026-09-28 — Account currency fixed on first save

- Exact question: “Does closes the creating dialog mean successfully saves the new account? Canceling would create nothing.”
- Accepted answer: “yes”, following the request to remove CurrencyLocked and allow currency changes only during account creation.
- Source: requesting user in this chat.
- Decision: BR-011 now makes currency immutable on first successful account save; transaction/template use is no longer the trigger. Reference-based deletion protections remain unchanged.
- Affected IDs: BR-011/030; BC-004/005; FR-004.
- Draft 0.33 becomes Draft 0.34; prior BRD 0.32 approval provenance is retained and does not cover this revision.

### 2026-09-28 — Hidden template Description

- Exact question: “Should the app copy Name → Description on every template save, including renaming, or only when creating the template?”
- Accepted answer: “every”, following “Let's leave both. We will hide Template.Description form user in the first version (app makes copy name->description). After that I will think what to do with it”.
- Source: requesting user in this chat.
- Decision: BR-009/022 retain both fields; version 1 keeps Description hidden and copies final Name into it on every template save. Comment remains the transaction-comment source; future Description behavior is undecided.
- Affected IDs: BR-009/022; BC-006; FR-006.
- Draft 0.34 becomes Draft 0.35; prior 0.32 approval does not cover this revision.

### 2026-09-28 — Mandatory descriptions and optional rate comments

- Exact question: “Keep a comment on each rate, for notes such as bank exchange rate or manual estimate, separate from the currency's own comment?”
- Accepted answer: “yes. Discription - is mandatory field like long name. Comment - is optional. Rate, Template, Transaction comments are optional. For groups and elements description are mandatory”.
- Source: requesting user in this chat.
- Decision: BR-009 clarifies Description versus Comment; BR-014 includes optional per-rate Comment. The hidden, app-maintained Template.Description exception remains unchanged.
- Affected IDs: BR-009/014; BC-003/004/005/006; FR-003/004/005/006.
- Draft 0.35 becomes Draft 0.36; prior 0.32 approval does not cover this revision.

### 2026-09-28 — Visible optional Description replaces Comment

- Accepted direction: “Name - mandatory; Description - optional; Comment - remove at all. Remove in Template. Substitute with Description in Rate.”
- Clarification accepted: replace Transaction.Comment with optional Description and copy Template.Description to transactions; answer “yes”. Further correction: “no hidden”.
- Source: requesting user in this chat.
- Decision: BR-009/022 now require visible optional Description, no Comment fields, and no hidden/automatic name-copy template behavior. Existing named entities retain mandatory Name; no new Name field is added to rates, transactions or entries.
- Affected IDs: BR-009/013/014/016/020/022; BC-003–BC-006; Q-02.
- Draft 0.36 becomes Draft 0.37; previous 0.32 approval does not cover this revision.

### 2026-09-28 — Synchronized favorites

- User direction: “keep it. It's small feature. It's flag for favorite groups and elements. User can filter by it”.
- Exact follow-up: “Should favorites synchronize across devices as ordinary content changes, using ModificationType.Content and the configured conflict priority?” Accepted answer: “yes”.
- Source: requesting user in this chat.
- Decision: BR-044 records first-release favorites/filtering and content synchronization. Unspecified currency/root/filter presentation details are not inferred.
- Affected IDs: BR-044; BC-003/004/006/009; FR-003/004/006/009.
- Draft 0.37 becomes Draft 0.38; prior 0.32 approval remains historical.

### 2026-09-28 — Currency favorites

- Exact question: include currencies in favorites too? Your Currency model already has IsFavorite.
- Accepted answer: yes.
- Source: requesting user in this chat.
- Decision: currencies support favorites and filtering with the same ordinary Content synchronization and configured conflict-priority rules as groups/elements.
- Affected IDs: BR-044; BC-004/009; FR-004/009.
- Draft 0.38 becomes Draft 0.39; full-version approval remains outstanding.

### 2026-09-28 — Favorite default

- Exact question: should IsFavorite default to false for newly created items?
- Accepted answer: yes.
- Source: requesting user in this chat.
- Decision: new favorite-capable items default to IsFavorite = false; existing favorite values and synchronization rules are unchanged.
- Affected IDs: BR-044.
- Draft 0.39 becomes Draft 0.40; full-version approval remains outstanding.

### 2026-09-28 — Root groups remain non-favorite

- Exact question: may users mark root groups as favorites, or should roots always remain non-favorites?
- Accepted answer: non favorite.
- Source: requesting user in this chat.
- Decision: all five root groups have IsFavorite fixed to false; the general favorites feature does not relax root protection.
- Affected IDs: BR-044; BR-006 root protection.
- Draft 0.40 becomes Draft 0.41; full-version approval remains outstanding.

### 2026-09-28 — Ancestor paths in favorites filtering

- Exact question: when filtering favorites, show non-favorite parent groups only as navigation paths to favorite descendants? They would remain non-favorites.
- Accepted answer: yes.
- Source: requesting user in this chat.
- Decision: retain necessary ancestor paths without changing IsFavorite; do not treat navigation ancestors as favorite matches.
- Affected IDs: BR-044.
- Draft 0.41 becomes Draft 0.42; full-version approval remains outstanding.

### 2026-09-28 — Favorites-only children

- Exact question: when opening a favorite group with the filter active, show only favorite descendants, or all its children?
- Accepted answer: only favorite.
- Source: requesting user in this chat.
- Decision: keep the filter active inside favorite groups; retain only favorite descendants and their necessary navigation ancestors, without inherited favorite status.
- Affected IDs: BR-044.
- Draft 0.42 becomes Draft 0.43; full-version approval remains outstanding.

### 2026-09-28 — Immutable precision settings and balancing button

- Accepted sequence: separate APr/RPr; round each BaseAmount to APr; offer a base-currency balancing entry for any difference only when the user clicks Add balancing entry.
- Final answer: configured at the creating. Set in System config. User cannot change them. So user cannot change Base currency, APr, RPr.
- Source: requesting user in this chat.
- Decision: record creation-time immutable settings and the explicit balancing action; prior fixed-four-place/no-assisted-adjustment rules are superseded. Precision ranges/defaults, balancing-account configuration details and physical scaling remain unresolved.
- Affected IDs: BR-017/018; Q-05; BC-001/005/009.
- BRD Draft 0.43 becomes 0.44; full-version approval remains outstanding.

### 2026-09-28 — Precision bounds and defaults

- Exact question: what allowed ranges and defaults should APr and RPr have?
- Accepted answer: 0-4. ARr - 2 default, RPr - 4 default. ARr is interpreted as APr in context.
- Source: requesting user in this chat.
- Decision: both precisions accept integer values 0 through 4 inclusive; APr defaults to 2 and RPr defaults to 4. Creation-time immutability remains unchanged.
- Affected IDs: BR-017; Q-05.
- BRD 0.44 becomes Draft 0.45; full-version approval remains outstanding.

### 2026-09-28 — Display precision and SQLite scaling

- Exact question: remove DisplayDecimalPlaces and display amounts using APr and rates using RPr?
- Accepted answer: Yes. And for SqLite we use 4 digits scale.
- Source: requesting user in this chat, following scaled-integer SQLite storage discussion.
- Decision: remove independent display precision; fixed SQLite INTEGER scaling is 10,000 for Amount/Rate regardless of APr/RPr. Calculation rounding remains governed by APr/RPr; BaseAmount stays derived.
- Affected IDs: BR-017; Q-05.
- BRD 0.45 becomes Draft 0.46; full-version approval remains outstanding.

### 2026-09-28 — Shared balancing-account setting

- Exact question: store the balancing-account selection in System config, shared across devices?
- Accepted answer: yes.
- Source: requesting user in this chat.
- Decision: the base-currency balancing-account selection belongs to synchronized System configuration. Selection/default and unavailable-account behavior remain unresolved.
- Affected IDs: BR-018; System configuration BR-005.
- BRD 0.46 becomes Draft 0.47; full-version approval remains outstanding.

### 2026-09-28 — Initialize rebalancing account and handle its deletion

- User direction: create five roots plus one rebalancing account in the root group during initialization; if deleted, explain that automatic rebalancing cannot proceed and ask the user to choose a rebalancing account in Settings.
- Source: requesting user in this chat; replaces the suggestion to start with an empty selection.
- Decision: create/select an ordinary base-currency account in Account root; missing/deleted account blocks the assisted action without modifying the transaction and displays the Settings guidance. Ordinary reference-based deletion protection remains.
- Affected IDs: BR-004/018/020; BC-001/005; FR-001.
- BRD 0.47 becomes Draft 0.48; full-version approval remains outstanding.

### 2026-09-29 — Initial rebalancing account name

- Question: use "Rebalancing" as its initial name?
- User answer: "yes".
- Decision: the base-currency account created in the Account root during initialization has initial Name = Rebalancing.
- BRD 0.48 becomes Draft 0.49. Full-version approval remains outstanding.

### 2026-10-01 — Incomplete Drafts and return to Draft

- User direction: "User can save any transaction (old or new) but in the Draft state. App must show warning ... until he fixes transaction. But he can save transaction anytime".
- Exact clarification: "Drafts may contain zero or one entry, and entries without an account. They remain excluded from balances/reports. Is that what you mean?"
- Accepted answer: "Yes. Of course. Draft states are excluded everywhere. It's only for future fix".
- Source: requesting user, this chat, 2026-10-01.
- Updated BR-016/019/022, BC-005/006, Q-09 and legacy mapping. Drafts represent unfinished work and have no accounting effect; confirmed-to-draft saves are allowed. Historical disabled-Save decisions no longer apply to incomplete transaction drafts.
- Q-09 retains unresolved rate/date validity and incomplete Draft-to-template behavior. Existing draft synchronization is unchanged; no removal from synchronization was requested in this accounting-exclusion discussion.
- BRD 0.49 becomes Draft 0.50. Prior 0.32 approval remains historical and does not cover this revision.
- Downstream: TRD transaction/entry schemas, DTO nullability, state transitions and template-apply rules need alignment before implementation; this turn changes BRD only.

### 2026-10-01 — Every Draft entry must be valid

- Exact question: "may a Draft also save with a missing or nonpositive exchange rate, keeping it for later correction?"
- Accepted correction: "I think no. We can give possibility to save transaction with 0 or 1 entries, unbalanced. Put each entry mist be valid. It must have account, rate, amount (even 0)".
- Source: requesting user, this chat, 2026-10-01.
- Updated BR-016/019/022, BC-005/006 and Q-09. This supersedes the earlier permission to save entries without accounts: Draft relaxes entry count and balance only, not individual entry validity. Existing date, rate and numeric safety rules remain.
- BRD 0.50 becomes Draft 0.51; prior approval remains historical. TRD must align its minimum-entry, state-transition and Draft rules before implementation; entry AccountId and amount/rate need not become nullable for persisted Drafts.

### 2026-10-04 — Main navigation groups and currencies

- Source: the user's proposed left navigation panel, correction placing Accounts and Templates in Catalogs, and explicit "agree" accepting the revised group table and currency-rate placement.
- Recorded the accepted navigation under Main Navigation. Anza screenshots in docs/sources/Anza are visual references, not approval of their other features or accounting behavior.
- BRD 0.51 becomes Draft 0.52. This decision does not imply full-document approval.

### 2026-10-04 — Initial Ledger view and displayed transaction amount

- Source: the user's instruction to start with the newest 300 transactions without account filtering; requested date/time, optional Description and positive displayed amount; balancing-account example; positive-side fallback confirmation; final "correct" accepting the three-case rule.
- Recorded the agreed all-transactions Ledger behavior under Main Navigation. Account-specific Ledger details remain separate discussion.
- BRD 0.52 becomes Draft 0.53. No full-document approval is inferred.

### 2026-10-04 — Open and add transactions in a dialog

- User decision: "dialog. By double click or edit button".
- Accepted follow-up: Add opens the same dialog with date/time set to now and no entries; user answered "correct".
- Recorded these interactions under Ledger — transaction dialog. BRD 0.53 becomes Draft 0.54; no full-document approval is inferred.

### 2026-10-04 — Save, cancel and close the transaction dialog

- Accepted proposal: Save closes the dialog; Cancel discards changes; Cancel or closing the window asks for confirmation when unsaved changes exist. User answered "agree".
- Recorded under Ledger — transaction dialog. Existing validation remains binding; closing after Save requires a successful save.
- BRD 0.54 becomes Draft 0.55; no full-document approval is inferred.

### 2026-10-04 — Single-transaction deletion in the first version

- Source: proposal to delete the selected transaction after confirmation and question about single versus multiple selection; user selected "single selected transaction in the first version".
- Recorded under Ledger — delete a transaction. BRD 0.55 becomes Draft 0.56; no full-document approval is inferred.

### 2026-10-04 — Duplicate and From template buttons

- Accepted proposal: Duplicate opens the selected transaction as a new unsaved copy with date/time set to now. User confirmed the Duplicate button and additionally requested a From template button.
- Recorded both buttons under Ledger — transaction dialog without prescribing the template-selection interaction.
- BRD 0.56 becomes Draft 0.57; no full-document approval is inferred.

### 2026-10-04 — From template selection flow

- Accepted proposal: select a template in a tree dialog, then open the populated transaction dialog for review and saving. User answered "agree".
- Updated the From template rule in place. BRD 0.57 becomes Draft 0.58; no full-document approval is inferred.

### 2026-10-04 — Transaction dialog layout

- Accepted proposal: date/time and Description at the top, followed by Account, Amount, Rate and Base amount columns; Base amount is calculated and read-only. User answered "agree".
- Recorded under Ledger — transaction dialog. BRD 0.58 becomes Draft 0.59; no full-document approval is inferred.

### 2026-10-04 — Inline entry editing and account picker

- User confirmed editing Amount and Rate directly in the entries table and specified a button on the right of the Account field that opens an account-tree dialog.
- Recorded under Ledger — transaction dialog. BRD 0.59 becomes Draft 0.60; no full-document approval is inferred.

### 2026-10-04 — Account-tree selection interaction

- Accepted proposal: choose an account by double-clicking it or selecting it and clicking OK; groups expand/collapse but cannot be chosen as entry accounts. User answered "correct".
- Recorded under Ledger — transaction dialog. BRD 0.60 becomes Draft 0.61; no full-document approval is inferred.

### 2026-10-04 — Add and remove transaction entries

- Accepted proposal: Add entry appends a blank row; Remove entry removes the selected row; these changes remain unsaved until Save. User answered "agree".
- Recorded under Ledger — transaction dialog. BRD 0.61 becomes Draft 0.62; no full-document approval is inferred.

### 2026-10-04 — Difference display and balancing-button placement

- Accepted proposal: show Difference (sum of Base amounts) and the existing Add balancing entry button below the entries table; update Difference as entries change. User answered "agree".
- Recorded under Ledger — transaction dialog. BRD 0.62 becomes Draft 0.63; no full-document approval is inferred.

### 2026-10-04 — Amount field and currency label

- Accepted proposal: editable numeric Amount with a separate read-only currency label beside it, rather than inserting the code into the field on focus loss. The label stays visible during typing, adds no tab stop and updates when the account changes. User answered "agree".
- Recorded under Ledger — transaction dialog. BRD 0.63 becomes Draft 0.64; no full-document approval is inferred.

### 2026-10-04 — Restore rate button placement

- Accepted proposal: place Restore rate beside each Rate field to reload the applicable catalog rate for the transaction date. User answered "Ok".
- Recorded under Ledger — transaction dialog. BRD 0.64 becomes Draft 0.65; no full-document approval is inferred.

### 2026-10-04 — Entry account change and rate preservation

- User confirmed retaining Amount when changing an entry account and specified that Rate is retained when the old and new account currencies match; otherwise load the default rate for the new currency.
- Recorded under Ledger — transaction dialog, preserving the existing transaction-date rate lookup and calculated Base amount rules.
- BRD 0.65 becomes Draft 0.66; no full-document approval is inferred.

### 2026-10-04 — Draft badge and dialog warning

- Accepted proposal: a Draft badge beside date/time in the Ledger, a persistent explanatory Draft warning in the transaction dialog, and no manual status selector. User answered "agree".
- Recorded under Ledger — Draft visibility. BRD 0.66 becomes Draft 0.67; no full-document approval is inferred.

### 2026-10-04 — Single-line transaction Description

- User rejected the proposed multiline textbox and selected a single-line Description textbox in the edit dialog, matching its single-line presentation in the Ledger.
- Recorded under Ledger — transaction dialog. No character limit was specified. BRD 0.67 becomes Draft 0.68; no full-document approval is inferred.

### 2026-10-04 — Ledger Description overflow

- Accepted proposal: show an ellipsis when Description exceeds the Ledger column width, with full text available on hover. User answered "correct".
- Recorded alongside the single-line Description rule. BRD 0.68 becomes Draft 0.69; no full-document approval is inferred.

### 2026-10-04 — Ledger account selector and selection-control convention

- User accepted the account selector above the Ledger, initially All accounts, with an account-tree picker button and Clear to return to all accounts.
- User specified modal popups for complex selection structures such as account trees; combo boxes are reserved for simple, small, flat lists. No numeric size threshold was supplied.
- Recorded under Main Navigation. BRD 0.69 becomes Draft 0.70; no full-document approval is inferred.

### 2026-10-04 — Account-filtered Ledger cumulative amount

- User confirmed that repeated uses of an account remain separate transaction entries, potentially with different rates. The account-filtered transaction list displays the cumulative amount from the last entry for the selected account.
- User specified accounting order: transaction date/time, transaction GUID, entry order. Recorded this under Ledger — account selector; no entry combination is introduced.
- BRD 0.70 becomes Draft 0.71; no full-document approval is inferred.

### 2026-10-04 — Account-filtered Ledger amount and columns

- User accepted the signed sum of the selected account's entry amounts in its own currency and the Date/time, Description, Amount, Cumulative amount columns, specifying Currency as a separate column at the end.
- Recorded under Ledger — account selector. Separate transaction entries and the last-matching-entry cumulative amount remain unchanged.
- BRD 0.71 becomes Draft 0.72; no full-document approval is inferred.

### 2026-10-04 — Currency visible in every Ledger row

- User confirmed that the unfiltered transaction list shows amounts in base currency, the account-filtered list shows amounts in account currency, and currency is visible in every row in both modes.
- Updated the all-transactions columns to include Currency last, consistent with the already accepted final Currency column in account-filtered mode.
- BRD 0.72 becomes Draft 0.73; no full-document approval is inferred.

### 2026-10-04 — Add from the account-filtered Ledger

- User confirmed that Add from an account-filtered Ledger opens a new transaction with its first entry using the filtered account.
- Updated the Add rule in place: no initial entries in the all-transactions view; one preselected-account entry in account-filtered mode. Date/time still defaults to now.
- BRD 0.73 becomes Draft 0.74; no full-document approval is inferred.

### 2026-10-04 — Accounts catalog double-click behavior

- User rejected double-click navigation from an account to its Ledger. Double-click a group to edit only its name in a modal popup; double-click an account to edit it in a modal popup. A single click performs no opening/navigation action.
- Recorded under Accounts catalog — tree interaction, separate from account-picker behavior and subject to existing root protection.
- BRD 0.74 becomes Draft 0.75; no full-document approval is inferred.

### 2026-10-04 — Accounts tree selection and action availability

- User clarified that single click changes selection: the tree permits one selected group or account. Buttons and menus must enable/disable according to the selected type, with account-specific actions disabled for groups and group-specific actions disabled for accounts.
- User example: Merge 2 groups is enabled for a group selection and disabled for an account selection, subject to the existing root-group restrictions.
- Updated Accounts catalog — tree interaction in place. BRD 0.75 becomes Draft 0.76; no full-document approval is inferred.

### 2026-10-04 — Group merge flow and destination selection

- User accepted selecting the source in the catalog, choosing the destination in a modal tree popup and showing a warning before merging.
- User specified that after closing, the destination must be selected and the tree scrolled so the destination group is visible. Recorded this as the post-success merge state.
- Updated Accounts catalog — tree interaction. BRD 0.76 becomes Draft 0.77; no full-document approval is inferred.

### 2026-10-04 — Move and drag-and-drop catalog actions

- User accepted Move through a destination-group modal picker, followed by selecting and revealing the moved item.
- User specified group-to-group drag as move, element-to-group drag as move, and Shift-drag of a group onto another group as merge. The existing merge confirmation and destination-selection behavior apply.
- Recorded under Catalog trees — move and drag-and-drop. Other possible gestures remain unspecified. BRD 0.77 becomes Draft 0.78; no full-document approval is inferred.

### 2026-10-04 — Expand groups during drag hover

- Accepted proposal: expand a collapsed group when the user holds a dragged item over it, making nested destinations reachable. User answered "agree".
- Recorded under Catalog trees — move and drag-and-drop. BRD 0.78 becomes Draft 0.79; no full-document approval is inferred.

### 2026-10-04 — Add groups and accounts under the selected group

- Accepted proposal: Add group / Add account place the new item inside the selected group, then select and reveal it after Save. User answered "Agree".
- Recorded under Accounts catalog — tree interaction. BRD 0.79 becomes Draft 0.80; no full-document approval is inferred.

### 2026-10-04 — Selection after deleting a group or account

- Accepted proposal: select the parent group after deleting a group or account. User answered "yes".
- Recorded under Accounts catalog — tree interaction. BRD 0.80 becomes Draft 0.81; no full-document approval is inferred.

### 2026-10-04 — Shared catalog interactions and five dialog types

- User confirmed shared tree behavior across Correspondents, Categories, Projects and Templates and defined Edit-select, Select only groups, Select only all, Edit element and Edit group.
- Recorded uniqueness per catalog/window type, inclusion of the docked catalog, mode-dependent double-click behavior, conditional selection routing and both supplied flows under Catalog windows and selection modes.
- The proposed already-open select-only scenario was rejected as unreachable with blocked modal parents and non-editing leaf pickers. Earlier broad select-only nesting proposals are superseded.
- User explicitly requested saving the discussion in BRD/TRD. BRD 0.81 becomes Draft 0.82; full-document approval is not inferred.

### 2026-10-04 — Independent catalog activity inside pickers

- User fully accepted that catalog changes saved from a selection popup remain saved when the calling transaction is canceled, explaining that editing there is for convenience but is a separate activity.
- Recorded independent catalog persistence under Catalog windows and selection modes; TRD captures the corresponding operation boundary.
- BRD 0.82 becomes Draft 0.83; no full-document approval is inferred.

### 2026-10-04 — Account deletion and open transaction/template editors

- User confirmed that used entities cannot be deleted, specified the same account-deletion protection for editing transactions/templates, and chose entry removal for new transactions.
- The preceding user instruction also specifies clearing deleted optional selections without warning. Recorded both decisions under Catalog changes affecting an open editor.
- New templates and the remaining mandatory-reference/merge cases remain open. BRD 0.83 becomes Draft 0.84; no full-document approval is inferred.

### 2026-10-04 — Account deletion in a new template

- Question: For a new template, use the same entry-removal rule as a new transaction? User answered "yes".
- Updated Catalog changes affecting an open editor: a new unsaved template removes entries referencing an account deleted through catalog activity, subject to existing deletion restrictions. Related capability BC-006 and requirement FR-006.
- BRD 0.84 becomes Draft 0.85; no full-document approval is inferred.

### 2026-10-04 — Deleted currency in a new account editor

- Question: if the selected currency of a new unsaved account is deleted, clear Currency and require another selection before Save? User answered yes and specified choosing another currency or canceling the dialog.
- Updated Catalog changes affecting an open editor. Existing account currency immutability and saved-reference deletion protection remain unchanged. Related capability BC-004 and requirement FR-004.
- BRD 0.85 becomes Draft 0.86; no full-document approval is inferred.

### 2026-10-04 — Topmost modal interaction and parent-group protection

- User confirmed that only the top popup in the modal stack can be used or closed. Lower windows remain blocked.
- Accepted conclusion: the parent-group chooser is select-only in the confirmed catalog editor flows, so the selected group cannot be deleted through that interaction and no automatic root fallback is needed.
- Updated Catalog changes affecting an open editor; related capabilities BC-003/004/006 and requirements FR-003/004/006. BRD 0.86 becomes Draft 0.87; no full-document approval is inferred.

### 2026-10-04 — Element combination restricted to the main window

- User rejected automatic replacement of combined accounts in open editors and chose to make combining accounts, categories and similar elements available only from the main window, unavailable in popups.
- Recorded under Catalog changes affecting an open editor. Existing topmost-only modal interaction prevents initiating these operations while another editor is open. Group Merge scope remains a separate clarification.
- Related capabilities BC-003/004 and requirements FR-003/004. BRD 0.87 becomes Draft 0.88; no full-document approval is inferred.

### 2026-10-04 — Group merging remains available in Edit-select popups

- Question: does main-window-only combination also apply to group Merge, including Shift-drag in popups? User answered no: element combination substitutes entities across the dataset, whereas group merging moves contents to another group and is allowed from popups.
- Updated Catalog changes affecting an open editor to retain group Merge in Edit-select popups, with existing confirmation and merge rules. Select-only dialogs remain non-modifying.
- Related capability BC-003 and requirement FR-003. BRD 0.88 becomes Draft 0.89; no full-document approval is inferred.

### 2026-10-04 — Refresh renamed or moved references after picker cancellation

- Accepted proposal: after renaming or moving the currently selected item and canceling the picker, preserve its identity in the calling field and refresh the displayed name/path; saved changes are not undone. User answered "agree".
- Updated Catalog changes affecting an open editor; related capabilities BC-003–BC-006 and requirements FR-003–FR-006.
- BRD 0.89 becomes Draft 0.90; no full-document approval is inferred.

### 2026-10-04 — Reveal the current selection when opening a picker

- Accepted proposal: when opening a picker for a populated field, select its current item and scroll it into view, expanding parent groups as needed. User answered "correct".
- Recorded under Selection controls; related capabilities BC-003–BC-006 and requirements FR-003–FR-006.
- BRD 0.90 becomes Draft 0.91; no full-document approval is inferred.

### 2026-10-04 — Clear optional reference fields

- Accepted proposal: optional reference fields have a Clear (×) button beside the picker button; it clears the field without opening the picker. Mandatory fields have no Clear button. User answered "agree".
- Recorded under Selection controls; related capabilities BC-003–BC-006 and requirements FR-003–FR-006.
- BRD 0.91 becomes Draft 0.92; no full-document approval is inferred.

### 2026-10-04 — Favorites only toggle in tree pickers

- Question: should each tree picker have a Favorites only toggle, retaining ancestor groups as navigation paths under the existing rule? User answered "yes".
- Recorded under Selection controls, linked to BR-044 and capabilities BC-003/004/006. Picker-specific selection and modification restrictions remain unchanged.
- BRD 0.92 becomes Draft 0.93; no full-document approval is inferred.

### 2026-10-04 — Picker favorites toggle and selection restoration

- Question: if Favorites only would hide the field's current item, should opening the picker turn the filter off so the item is selected and visible?
- User decision: open the whole set for selection each time; when enabling favorites hides the selection, use the first possible selection; when disabling favorites, restore the whole set with the previous selection.
- Updated Selection controls, linked to BR-044 and capabilities BC-003/004/006. Whole-tree selection is remembered across each filter-on/filter-off transition; caller eligibility remains binding.
- BRD 0.93 becomes Draft 0.94; no full-document approval is inferred.

### 2026-10-04 — Name search in catalog trees and pickers

- Question: provide a search textbox matching names case-insensitively, retaining ancestor paths, and searching within the favorites-filtered set when Favorites only is on?
- User answered "argee", accepting the proposal.
- Recorded under Selection controls, linked to BR-044 and capabilities BC-003/004/006.
- BRD 0.94 becomes Draft 0.95; no full-document approval is inferred.

### 2026-10-04 — Search navigates the tree using Next and Previous

- User replaced search filtering with a search textbox and Next/Previous buttons, searching groups and elements across the whole set and navigating within the tree. Matching-only tree filtering was explicitly rejected.
- Updated Selection controls in place; the earlier favorites-limited search proposal is superseded. Handling a match hidden by Favorites only remains open.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006. BRD 0.95 becomes Draft 0.96; no full-document approval is inferred.

### 2026-10-04 — Disable search while Favorites only is on

- Question: if a search match is hidden by Favorites only, should search turn Favorites off to reveal it?
- User decision: disable the search feature when Favorites is switched on.
- Updated Selection controls: disable the search textbox and Next/Previous navigation while Favorites only is active; re-enable them when it is off. This resolves the hidden-search-match question without changing favorite flags or the existing selection-restoration rule.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006; BR-044. BRD 0.96 becomes Draft 0.97; no full-document approval is inferred.

### 2026-10-04 — Wrap search navigation

- Question: when search reaches the last match, should Next wrap to the first match, and Previous wrap from first to last?
- User answered "yes".
- Updated Selection controls, linked to capabilities BC-003/004/006 and requirements FR-003/004/006.
- BRD 0.97 becomes Draft 0.98; no full-document approval is inferred.

### 2026-10-04 — Search matches any part of a name

- Question: should search match any part of a name, for example bank finding both Bank account and My bank savings?
- User answered "correct".
- Updated Selection controls in place; existing case-insensitive matching remains applicable. Related capabilities BC-003/004/006 and requirements FR-003/004/006.
- BRD 0.98 becomes Draft 0.99; no full-document approval is inferred.

### 2026-10-04 — Search with no matches

- Question: if search finds no matches, keep the current selection and show No matches beside the search box?
- User answered "argee", accepting the proposal.
- Updated Selection controls; related capabilities BC-003/004/006 and requirements FR-003/004/006.
- BRD 0.99 becomes Draft 0.100; no full-document approval is inferred.

### 2026-10-04 — Shared Save and Cancel behavior for catalog editors

- Question: apply the transaction dialog Save/Cancel rules to all group and element editors, including closing after successful Save and confirmation before discarding unsaved changes?
- User answered "correct".
- Updated Catalog windows and selection modes; related capabilities BC-003/004/006 and requirements FR-003/004/006. Independently saved nested catalog activity remains separate.
- BRD 0.100 becomes Draft 0.101; no full-document approval is inferred.

### 2026-10-04 — Field and general save error presentation

- Question: show field validation errors beside the affected field and general save errors in a banner inside the dialog, keeping entered data intact?
- User answered "agree".
- Recorded under Editor error presentation; related capabilities BC-003–BC-006 and requirements FR-003–FR-006.
- BRD 0.101 becomes Draft 0.102; no full-document approval is inferred.

### 2026-10-04 — Confirm catalog deletion by name

- Question: should deleting a catalog group or element ask for confirmation showing its name, in both the main window and Edit-select popups?
- User answered "agree".
- Recorded in the shared catalog tree behavior; related capabilities BC-003/004/006 and requirements FR-003/004/006. Existing deletion restrictions remain applicable.
- BRD 0.102 becomes Draft 0.103; no full-document approval is inferred.

### 2026-10-04 — Tree context menu and right-click selection

- Question: should right-clicking a tree item select it and open a context menu with the same actions and enabled/disabled rules as the toolbar?
- User answered "correct".
- Recorded in the shared catalog tree interaction rules; related capabilities BC-003/004/006 and requirements FR-003/004/006.
- BRD 0.103 becomes Draft 0.104; no full-document approval is inferred.

### 2026-10-04 — Preserve main-window screen state during the session

- Question: when switching between main-window screens, preserve each screen selection, scroll position, search text and filters during the session, with modal pickers retaining their separate opening rules?
- User answered "correct".
- Recorded under Main-window screen state. This decision establishes session retention only, not persistence after application restart.
- BRD 0.104 becomes Draft 0.105; no full-document approval is inferred.

### 2026-10-04 — Ledger is the initial screen

- Question: after opening the books, should Ledger be the initial screen, showing the newest 300 transactions across all accounts?
- User answered "correct".
- Updated Ledger — all-transactions view in place; related capability BC-005 and requirement FR-005.
- BRD 0.105 becomes Draft 0.106; no full-document approval is inferred.

### 2026-10-04 — Ledger date navigation control layout

- Accepted proposal: a date picker, Today button, Previous/Next buttons and a step combo with Week / Month / Quarter / Year, above the Ledger list. User answered "Agree".
- Recorded under Ledger — date navigation controls. The user separately asked about WinUI date and time components; transaction time-entry precision is not established by this layout decision.
- BRD 0.106 becomes Draft 0.107; no full-document approval is inferred.

### 2026-10-04 — Transaction date and time with seconds

- User accepted the date/time component discussion and specified 24-hour transaction time with seconds, explaining that multiple transactions can occur within the same minute.
- Recorded separate calendar date and time fields, with HH:mm:ss transaction time, under Ledger — transaction dialog. The standard WinUI TimePicker does not provide seconds editing; the implementation must provide seconds-capable time input.
- Related capability BC-005 and requirement FR-005. BRD 0.107 becomes Draft 0.108; no full-document approval is inferred.

### 2026-10-04 — Reload Ledger when date or account filter changes

- Question: should changing the Ledger date or account filter reload the list immediately, without an Apply button?
- User answered "yes".
- Recorded under Ledger — date navigation controls, retaining existing query limits and post-edit refresh behavior. Related capability BC-005 and requirement FR-005.
- BRD 0.108 becomes Draft 0.109; no full-document approval is inferred.

### 2026-10-04 — Ledger transaction-limit notice

- Question: when more than 300 transactions match, show a notice above Ledger: Showing the newest 300 transactions. Choose an earlier date to view older transactions?
- User answered "agree".
- Recorded under Ledger — date navigation controls, tied to the existing query limit indication. Related capability BC-005 and requirement FR-005.
- BRD 0.109 becomes Draft 0.110; no full-document approval is inferred.

### 2026-10-04 — Currency list and exchange-rate table layout

- Question: place the currency list on the left and the selected currency exchange-rate table on the right within the main workspace?
- User answered "agree".
- Recorded under Currencies — layout; related capability BC-004 and requirement FR-004.
- BRD 0.110 becomes Draft 0.111; no full-document approval is inferred.

### 2026-10-04 — Exchange-rate columns and initial-rate label

- Question: use Date, Rate and Description columns and display the special initial rate as Initial in the Date column, hiding its internal date?
- User answered "agree".
- Updated Currencies — layout; related capability BC-004 and requirement FR-004, under BR-014.
- BRD 0.111 becomes Draft 0.112; no full-document approval is inferred.

### 2026-10-04 — Modal exchange-rate Add and Edit

- Question: should double-clicking a rate or clicking Edit open a modal rate editor, with Add opening the same editor for a new rate, under existing date, precision and base-currency restrictions?
- User answered "agree".
- Updated Currencies — layout; related capability BC-004 and requirement FR-004, under BR-014/017.
- BRD 0.112 becomes Draft 0.113; no full-document approval is inferred.

### 2026-10-04 — Exchange-rate display order

- Question: show ordinary exchange rates newest first, with the Initial rate fixed at the bottom?
- User answered "agree".
- Updated Currencies — layout; related capability BC-004 and requirement FR-004, under BR-014.
- BRD 0.113 becomes Draft 0.114; no full-document approval is inferred.

### 2026-10-04 — Currency-list columns

- Question: use Code, Name, Symbol and Favorite (star) columns in the currency list?
- User answered "yes".
- Updated Currencies — layout; related capability BC-004 and requirement FR-004, under BR-013/044.
- BRD 0.114 becomes Draft 0.115; no full-document approval is inferred.

### 2026-10-04 — Delete rates date-range dialog without initial-rate warning

- Proposal: a modal Delete rates dialog with From/To dates, the selected currency and a warning that Initial remains untouched.
- User accepted the range dialog but rejected the warning, specifying that the Initial rate is simply ignored by deletion.
- Recorded under Currencies — layout; related capability BC-004 and requirement FR-004, under BR-014. Initial-rate deletion remains prohibited.
- BRD 0.115 becomes Draft 0.116; no full-document approval is inferred.

### 2026-10-04 — Currency editor fields and Restore defaults

- Question: should currency editing open a modal dialog with Code read-only, editable Name/Symbol, a Favorite toggle and Restore defaults for Name/Symbol?
- User answered "yes".
- Recorded under Currencies — layout; related capability BC-004 and requirement FR-004, under BR-013/044.
- BRD 0.116 becomes Draft 0.117; no full-document approval is inferred.

### 2026-10-04 — Add currency editor and initial rate

- Question: should Add currency open a modal editor with a system-currency picker, fill editable Name/Symbol defaults after selection, and require the initial rate before Save?
- User answered "agree".
- Recorded under Currencies — layout; related capability BC-004 and requirement FR-004, under BR-013/014/017.
- BRD 0.117 becomes Draft 0.118; no full-document approval is inferred.

### 2026-10-04 — Hide existing codes in the Add currency picker

- Question: should the Add currency picker hide currency codes already present in the books, showing only currencies available to add?
- User answered "yes".
- Updated Currencies — layout; related capability BC-004 and requirement FR-004, under BR-013.
- BRD 0.118 becomes Draft 0.119; no full-document approval is inferred.

### 2026-10-04 — No search in currency picker dialogs

- Proposal: use Next/Previous search matching Code or Name in the system-currency picker.
- User rejected search in the currency picker dialog, explaining that a home user will not have many currencies.
- Recorded the no-search rule under Currencies — layout; related capability BC-004 and requirement FR-004. The rejected Code-or-Name search proposal is not an active requirement.
- BRD 0.119 becomes Draft 0.120; no full-document approval is inferred.

### 2026-10-04 — New ordinary exchange-rate date defaults to today

- Question: when adding an ordinary exchange rate, should Date default to today and remain editable?
- User answered yes and explicitly confirmed today as the default value.
- Updated Currencies — layout; related capability BC-004 and requirement FR-004, under BR-014.
- BRD 0.120 becomes Draft 0.121; no full-document approval is inferred.

### 2026-10-04 — Windows regional date and numeric formats

- User reaffirmed 24-hour HH:mm:ss and configured amount/rate precision.
- Follow-up question: should date format and decimal/thousands separators follow Windows regional settings? User answered "yes".
- Recorded under Windows display and input formats, retaining the already confirmed clock and precision rules. Related capabilities BC-004/005/006 and requirements FR-004/005/006; BR-017.
- BRD 0.121 becomes Draft 0.122; no full-document approval is inferred.

### 2026-10-04 — Accounts screen is management only

- Proposal: show account-currency and base-currency balances on the Accounts screen with a selected-date control.
- User rejected it: Accounts is only for management; users view an account balance in the transaction screen filtered by account.
- Recorded under Accounts catalog — tree interaction, linked to BC-004/005 and FR-004/005. Earlier technical notes assigning balance display to Accounts need downstream UI-purpose alignment; existing balance calculation behavior is unaffected.
- BRD 0.122 becomes Draft 0.123; no full-document approval is inferred.

### 2026-10-04 — Restore default account name button placement

- Question: place Restore default name beside the account Name field, using the chosen classifications and existing naming settings?
- User answered "yes".
- Recorded under Accounts catalog — tree interaction; related capability BC-004 and requirement FR-004, under BR-012.
- BRD 0.123 becomes Draft 0.124; no full-document approval is inferred.

### 2026-10-04 — New-account default name only on explicit Restore or empty-name Save

- Proposal: automatically refresh a new account's generated name on classification changes until manually edited.
- User replaced that proposal: use a manually entered name; fill a blank new-account name with the default when closing; Restore fills from the current category/correspondent/project, and later classification changes do not change Name.
- Recorded under Accounts catalog — tree interaction. Closing with Save uses the default if Name is empty; previously confirmed Cancel semantics still discard unsaved account changes. Automatic name refresh on classification change was rejected.
- Related capability BC-004 and requirement FR-004, under BR-008/012. BRD 0.124 becomes Draft 0.125; no full-document approval is inferred.

### 2026-10-04 — Template entries and account selection

- After clarification, user accepted Account, Amount and read-only account-derived Currency columns in the template editor.
- User accepted an account-selection button opening the account-tree popup with double-click/OK selection, plus Add entry and Remove entry for unsaved template rows.
- Recorded under Templates — entry editing; related capability BC-006 and requirement FR-006, under BR-022.
- BRD 0.125 becomes Draft 0.126; no full-document approval is inferred.

### 2026-10-04 — Create template from the selected Ledger transaction

- Question: add Create template for the selected Ledger transaction, opening a new template editor with copied accounts, amounts and Description, with Name and Group chosen before Save?
- User answered "correct".
- Recorded under Ledger — transaction dialog, linked to BC-005/006 and FR-005/006, under BR-022. This action opens a template editor directly from Ledger; its group picker must still obey catalog-window uniqueness.
- BRD 0.126 becomes Draft 0.127; no full-document approval is inferred.

### 2026-10-04 — Select-only fallback while a catalog editor is active

- Question: at Ledger → Create template → Choose group, open Select only groups because the template editor is already open, even without a Templates Edit-select window?
- Accepted answer: "Got it. Agree. And we have this issue for all elements. Category, Correspondent, Project, Account, Template I agree with proposed fix".
- Source: requesting user, this conversation. Updated the active catalog routing and parent-group rules and added the direct-editor flow. The same-catalog editor guard prevents a picker from requesting a duplicate editor; different catalogs retain their independent routing.
- Related capabilities BC-003–BC-006 and requirements FR-003–FR-006. TRD routing requires later alignment; no second artifact or implementation is changed by this clarification.
- BRD 0.127 becomes Draft 0.128; no full-document approval is inferred.

### 2026-10-05 — Template editor header

- Question: above the template entries table, show Name, Group with picker button, optional single-line Description and a Favorite checkbox?
- Accepted answer: "Agree." The user then returned to catalog-picker routing for further brainstorming; that new proposal is unresolved and is not applied by this revision.
- Source: requesting user, this conversation. Recorded the header under Templates — entry editing; related capability BC-006 and requirement FR-006, under BR-006/008/009/022/044.
- BRD 0.128 becomes Draft 0.129; no full-document approval is inferred.

### 2026-10-05 — Main-window-only group merging

- Question: restricting combinations to the main tree must also disable popup Shift-drag merging and context-menu commands?
- Accepted answer: "correct. We allow this only in the main windows."
- Source: requesting user, this conversation. Updated the active Merge availability, Shift-drag and Edit-select modification rules. This supersedes the earlier permission to merge groups inside Edit-select popups; ordinary permitted moves remain available there.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006, under BR-007. TRD popup-merge scope requires later alignment.

### 2026-10-05 — Favorites in groups-only trees

- Question: a groups-only tree needs a clear rule: group favorites alone, or also paths to favorite elements that are hidden?
- Accepted answer: "Only favorite groups".
- Source: requesting user, this conversation. Added the groups-only filter rule under Selection controls. Existing necessary ancestor navigation paths remain under BR-044; hidden element favorites do not affect this filter.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006, under BR-044. The revised picker-routing proposal remains open for clarification.
- BRD 0.129 becomes Draft 0.130; no full-document approval is inferred.

### 2026-10-05 — Docked catalog counts for nested group selection

- Question: Main Accounts tree → Add account → Choose group: open Edit-select groups with group management, or Select only groups because the main Accounts tree already exists?
- Accepted answer: "Select only groups".
- Source: requesting user, this conversation. Reaffirmed Confirmed flow 2 and clarified the active routing rule: the docked catalog counts even while blocked by a modal editor. Choosing the account group in this flow opens the non-modifying groups-only picker.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006. This resolves the docked-tree condition in the revised picker discussion; other proposed changes and remaining count/editor details are not approved by this answer.
- BRD 0.130 becomes Draft 0.131; no full-document approval is inferred.

### 2026-10-05 — Direct hidden-element counts in groups-only trees

- Question: for Store (4), count only elements directly inside Store, with each subgroup showing its own count, rather than including all subgroup elements?
- Accepted answer: "agree". This completes the earlier proposal to display hidden-element counts such as Store (4).
- Source: requesting user, this conversation. Added the count display and scope under Selection controls. Actual group-content deletion restrictions remain under BR-007.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006, under BR-006/007. Revised direct-editor picker routing remains a separate clarification.
- BRD 0.131 becomes Draft 0.132; no full-document approval is inferred.

### 2026-10-05 — Groups-only Edit-select from a direct element editor

- Question: Ledger → Create template → Choose group, with no Templates tree already open: open Edit-select groups, allowing Add/Edit/Delete/Move groups, with element commands and Merge unavailable?
- Accepted answer: "Correct".
- Source: requesting user, this conversation, following the revised account/group picker scenarios and the confirmed docked-tree rule. Updated the active Edit-select presentations, group-selection routing and direct-template flow. A same-catalog element editor alone permits the groups-only editing picker; an existing same-catalog tree or group editor requires Select only groups.
- Related capabilities BC-003–BC-006 and requirements FR-003–FR-006. This supersedes the earlier element-editor guard for group selection. Select only all removal and group-editor fields remain separate open decisions; TRD routing requires later alignment.

### 2026-10-05 — Deleted group in a new unsaved account

- Question: new unsaved account selects Group G, its groups-only Edit-select picker deletes the eligible empty G, and the picker is canceled: clear Group without warning and require another group before Save?
- Accepted answer: "user cannot close new, unsaved account without choosing another group. Agree with you proposition".
- Source: requesting user, this conversation. Recorded the accepted clear-and-require-valid-group-before-Save rule under Catalog changes affecting an open editor, replacing the superseded claim that group deletion is impossible in every element-editor picker. The earlier shared Cancel/discard behavior is retained; no automatic root fallback is introduced.
- Related capabilities BC-003/004 and requirements FR-003/004, under BR-006/007. Applying this clear-field behavior to other new catalog element editors remains a separate clarification.
- BRD 0.132 becomes Draft 0.133; no full-document approval is inferred.

### 2026-10-05 — Deleted group in any new unsaved catalog element

- Question: apply the deleted-group rule to all new unsaved elements — Accounts, Categories, Correspondents, Projects and Templates: clear Group without warning, require a valid group before Save, and allow Cancel to discard the unsaved element?
- Accepted answer: "correct".
- Source: requesting user, this conversation. Expanded the existing mandatory-group rule under Catalog changes affecting an open editor to all five grouped catalogs and explicitly retained Cancel/discard when Group is missing. Existing group-content deletion restrictions remain unchanged.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006, under BR-006/007. TRD editor-reference behavior requires later alignment.
- BRD 0.133 becomes Draft 0.134; no full-document approval is inferred.

### 2026-10-05 — Group editor parent selection and defaults

- Question: group editor has Name and Parent group with a picker; Add defaults to the selected group, Edit to its existing parent, the picker uses Select only groups, and changing parent moves the group only on Save while Cancel leaves it unchanged?
- Accepted answer: "Agree. Default group is group where user make selection otherwise root group".
- Source: requesting user, this conversation. Updated the active group editor and creation defaults, replacing the earlier Name-only editor. New group/account creation uses the originating selection's group context, falling back to the catalog root when none is available. Existing group edits start with the actual parent; parent changes remain unsaved until successful Save.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006, under BR-006/007/008. Root protection, cycle rejection, naming validation and shared Save/Cancel rules remain applicable. TRD editor/routing requirements require later alignment.
- BRD 0.134 becomes Draft 0.135; no full-document approval is inferred.

### 2026-10-05 — Remove the groups-and-elements select-only mode

- Question: remove Select only all because no current flow needs it; element choices use Edit-select groups+elements and nested group choices use Select only groups?
- Accepted answer: "agree".
- Source: requesting user, this conversation. Removed the legacy Select only all type and fallback from active requirements. The five current catalog types are Edit-select groups+elements, Edit-select groups, Select only groups, Edit element and Edit group. Historical clarification entries remain as provenance.
- Related capabilities BC-003–BC-006 and requirements FR-003–FR-006. Existing same-catalog tree routing, dialog uniqueness, topmost-only modal behavior and caller eligibility remain applicable. TRD dialog types/routing require later alignment.
- BRD 0.135 becomes Draft 0.136; no full-document approval is inferred.

### 2026-10-05 — Reveal a newly added item hidden by Favorites only

- Question: Favorites only is on and the user saves a new non-favorite item, which would be hidden despite the post-Add select-and-reveal rule; turn Favorites only off after Save, then select and reveal the new item?
- Accepted answer: "agree".
- Source: requesting user, this conversation. Added the post-Add filter rule under Selection controls for catalog groups/elements. In this automatic filter-off case, select the new item rather than restoring the earlier whole-tree selection; ordinary manual toggle restoration remains unchanged.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006, under BR-044 and shared post-Add behavior. Opening/saving a nested editor still does not automatically accept the picker choice. TRD tree-refresh behavior requires later alignment.
- BRD 0.136 becomes Draft 0.137; no full-document approval is inferred.

### 2026-10-05 — Keep a saved edit visible after clearing Favorite

- Question: Favorites only is on → edit a favorite item → clear Favorite → Save: turn the filter off and keep the edited item selected and visible?
- Accepted answer: "agree".
- Source: requesting user, this conversation. Added the saved-edit filter rule under Selection controls for catalog groups/elements in docked trees and Edit-select pickers. Retaining the edited item takes precedence over earlier remembered-selection restoration in this automatic filter-off case; ordinary manual filter toggling remains unchanged.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006, under BR-044 and shared Save/Cancel behavior. Saving a nested edit still does not automatically accept a picker choice. TRD tree-refresh behavior requires later alignment.
- BRD 0.137 becomes Draft 0.138; no full-document approval is inferred.

### 2026-10-05 — Favorite checkbox in every group and element editor

- Question: add a Favorite checkbox to every catalog group and element editor, for both Add and Edit, with changes taking effect on Save?
- Accepted answer: "yes".
- Source: requesting user, this conversation. Added the shared control rule for all five grouped catalogs and updated the active group/element editor descriptions. Existing-value initialization, false new-item default, root protection and Cancel/discard follow the established BR-044 and editor rules.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006, under BR-044. Saved favorite changes use the already agreed filter/selection behavior; the separate currency editor retains its existing favorite control. TRD editor requirements require later alignment.
- BRD 0.138 becomes Draft 0.139; no full-document approval is inferred.

### 2026-10-05 — Currency column in account trees

- Question: show a separate Currency column for account rows in the main tree and account pickers, for example Cash | USD and Cash | EUR, to help when account names repeat?
- Accepted answer: "agree."
- Source: requesting user, this conversation. Added the read-only account-currency column under Accounts catalog — tree interaction. Group rows have no currency value; the column applies to account pickers that display account elements.
- Related capabilities BC-004/005/006 and requirements FR-004/005/006, under BR-008/010/011. Existing account naming and currency immutability rules remain unchanged.

### 2026-10-05 — Toggle favorites directly using grid stars

- User request: "user should have possibility to switch favorite status on/off via grid, not only edit dialog"; use an empty/filled star, click to toggle, and when isFavorite filtering is active an element switched off disappears from the grid.
- Source: requesting user, this conversation. Added the inline favorite-control and filtered-row behavior under Selection controls and aligned the currency-list star description. Inline changes save directly as independent catalog activity. Explicitly scoped the earlier filter-off behavior to Add/Edit-dialog Save, so an inline star click keeps Favorites only active. Existing root and ancestor-navigation rules remain applicable.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006, under BR-044. Select only groups permission and selection after a filtered selected row disappears remain separate clarifications; TRD grid/routing requirements require later alignment.
- BRD 0.139 becomes Draft 0.140; no full-document approval is inferred.

### 2026-10-05 — Read-only stars in Select only groups

- Question: keep favorite stars read-only in Select only groups, preserving its no-editing rule?
- Accepted answer: "correct. It's only for edit-selection popups".
- Source: requesting user, this conversation. Updated Select only groups and inline-star permissions. Within catalog tree popups, clicking a star is available in both Edit-select types only; Select only groups can display status and filter the view but cannot change favorite flags. Existing inline favorite controls in editable main catalogs remain under the preceding grid-star rule.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006, under BR-044 and the catalog mode rules. Selection after a filtered selected row disappears remains a separate clarification; TRD mode permissions require later alignment.
- BRD 0.140 becomes Draft 0.141; no full-document approval is inferred.

### 2026-10-05 — Selection after an inline favorite change

- Question: if a star click removes the selected row or makes it unselectable, select and reveal the first selectable item in the remaining filtered tree; if none exists, clear selection and disable the picker OK button?
- Accepted answer: "agree".
- Source: requesting user, this conversation. Replaced the pending inline-selection clarification with the active fallback under Selection controls, applying the caller's existing selection rules. Selection changes remain separate from accepting a picker choice and keep Favorites only on.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006, under BR-044 and catalog picker eligibility. TRD tree-refresh/selection behavior requires later alignment.
- BRD 0.141 becomes Draft 0.142; no full-document approval is inferred.

### 2026-10-05 — Failed inline favorite update

- Question: if saving a star change fails, keep the original favorite status, row and selection, and show an error banner in the current screen or picker?
- Accepted answer: "correct".
- Source: requesting user, this conversation. Added the failure behavior under Selection controls. Preserve the original filtered state and selection rather than applying the successful-change row-removal fallback; show the error in the current catalog screen or Edit-select picker.
- Related capabilities BC-003/004/006 and requirements FR-003/004/006, under BR-044 and inline-favorite behavior. TRD UI error handling requires later alignment.
- BRD 0.142 becomes Draft 0.143; no full-document approval is inferred.

### 2026-10-05 — Synchronization progress and TXT summary; status meaning pending

- Question 1: "Screen: Show current status, last successful synchronization date/time, and Sync now / Latest result buttons. Agree?"
- Accepted date/buttons and request to clarify status: "--1. Current status. What does it mean? All others agree"
- Question 2: "Progress: Sync now opens a modal progress popup showing the current stage, including waiting for the server, with a Cancel button. Editing stays blocked during synchronization. Agree?"
- Accepted answer 2: "--2. agree."
- Question 3: "Latest result: Open a read-only modal summary showing received additions/updates/deletions by entity type, plus conflicts, corrections and errors. Omit zero counts, as already agreed. Agree?"
- Accepted answer 3 with additional export requirement: "--3. agree. With buttot save to file (txt)"
- Source: requesting user, this conversation. Recorded the date/buttons, modal progress and read-only latest summary with Save to file TXT export. Text export saves the displayed synchronization summary; detailed diagnostic logging remains under the existing separate BR-043/Q-12 rules. Current status meaning/labels remain unresolved in this batch; no acceptance of status labels or new access restrictions is inferred.
- Affected IDs: BR-034/043; BC-009/012; FR-009/012 and Synchronization — screen and dialogs. TRD synchronization UI and TXT export require later alignment; no TRD or implementation change in this turn.
- BRD 0.155 becomes Draft 0.156; no full-document approval is inferred.

### 2026-10-05 — Ready/recovery labels accepted; Master-controlled expiry questioned

- Exact question: "Show these three statuses on the Synchronization screen?", following the proposed Ready / Recovery required / Expired labels.
- Accepted labels and expiry question: "Status Expired. How can we identify it? Ready - OK Recovery required - OK. We have made sync, but doesn't get confirmation from Master. Master's status is undefined. Expired ???"
- Source: requesting user, this conversation. Recorded acceptance of Ready and Recovery required; Expired remains unresolved as a screen status. The user described an uncertain Master acceptance response as a recovery example. Existing BR-038–BR-040 also cover unfinished local recovery after a known publication; the example does not replace those rules.
- Rechecked BR-041/042 and their cited synchronization discovery, Expiration and replacement: Master clock controls the fixed 90-day registration period; Master-confirmed expiry rejects old synchronization and triggers disposal/replacement. Offline local elapsed time alone is not confirmation. Whether to present expiry as a lasting status or via the existing message/Download flow requires clarification.
- Affected IDs: BR-038–BR-042; BC-009/010/011; FR-009/010/011 and Synchronization — screen and dialogs. No underlying expiry/recovery policy, TRD or implementation change in this turn.
- BRD 0.156 becomes Draft 0.157; no full-document approval is inferred.

### 2026-10-05 — Two synchronization screen statuses and separate expiry/Download presentation

- Exact question: "Agree with this presentation?", following the proposal: Current status is Ready / Recovery required; expiry is shown as a message with Download after Master confirmation, not as a permanent screen status.
- Accepted answer: "Yes. I agree. And agree with this status"
- Source: requesting user, this conversation. Confirmed the two Current status labels and expiry presentation. Removed the pending expiry-display wording. The existing Master-clock 90-day expiration, disposal/replacement and recovery-access rules remain applicable; this answer selects their UI presentation.
- Affected IDs: BR-038–BR-042; BC-009/010/011; FR-009/010/011 and Synchronization — screen and dialogs. TRD status and expiry UI requires later alignment; no TRD or implementation change in this turn.
- BRD 0.157 becomes Draft 0.158; no full-document approval is inferred.

### 2026-10-05 — Recovery action caption, handled cancellation and automatic manual-result summary

- Question 1: "Button label: Show Sync now when Ready and Retry recovery when Recovery required. Both use the same progress popup. Agree?"
- Accepted answer 1: "--1 agree"
- Question 2: "Cancellation: Cancel, Esc or the popup's X requests cancellation. The popup stays open until the service finishes handling cancellation, then closes. Agree?"
- Accepted answer 2: "--2 agree"
- Question 3: "Manual completion: After a manual synchronization attempt ends, close progress and automatically open the latest-result summary, including success, failure or cancellation. Agree?"
- Accepted answer 3: "--3 agree"
- Source: requesting user, this conversation. Recorded all three accepted synchronization UI rules. Cancellation handling refers to completion by the local service; it does not imply Master rolled back or stopped, and existing pending-recovery/expiry rules still govern the resulting state. Automatic startup/exit presentation is the next discussion area.
- Affected IDs: BR-034/038–BR-040/043; BC-009/010/012; FR-009/010/012 and Synchronization — screen and dialogs. TRD progress/cancellation/completion UI requires later alignment; no TRD or implementation change in this turn.
- BRD 0.158 becomes Draft 0.159; no full-document approval is inferred.

### 2026-10-05 — Automatic startup and successful-exit synchronization presentation

- Question 1: "Startup: normal success opens Ledger. Failure, cancellation, conflicts or corrections show the result popup first. Ledger opens afterward only when business access is allowed. Agree?"
- Accepted answer 1: "--1 agree"
- Question 2: "Successful exit sync: normal success closes the app. If conflicts or corrections occurred, show the result first, with Save to file available. Closing this result completes exit. Agree?"
- Accepted answer 2: "--2 agree"
- Source: requesting user, this conversation. Recorded the two accepted flows. Startup presentation retains existing recovery/expiry access restrictions. Successful exit allows summary inspection and optional TXT saving before app closure. Failed/cancelled exit choices remain pending clarification; no acceptance of Retry / Exit / Stay is inferred.
- Affected IDs: BR-035/039/041/043; BC-009/010/012; FR-009/010/012 and Synchronization — screen and dialogs. TRD automatic synchronization presentation requires later alignment; no TRD or implementation change in this turn.
- BRD 0.159 becomes Draft 0.160; no full-document approval is inferred.

### 2026-10-05 — Failed/cancelled exit synchronization choices confirmed

- Exact clarification question: "Agree with these three buttons?", following the explanation: Retry tries synchronization/recovery again; Exit closes the app; Cancel exit keeps the app open instead of completing the exit request. Ordinary work is possible only when existing access rules allow it; pending recovery still blocks business access.
- Accepted answer: "agree"
- Source: requesting user, this conversation. Confirmed Retry / Exit / Cancel exit after failed or cancelled automatic exit synchronization. Replaced the unclear Stay caption with Cancel exit and removed the active unresolved presentation wording. The existing TXT summary export, retention, recovery and expiry rules continue to apply. This synchronization discussion batch is complete; the next UI area is Settings.
- Affected IDs: BR-035/039/041/043; BC-009/010/012; FR-009/010/012 and Synchronization — screen and dialogs. TRD exit/result presentation requires later alignment; no TRD or implementation change in this turn.
- BRD 0.160 becomes Draft 0.161; no full-document approval is inferred.

### 2026-10-05 — Settings sections, explicit Save/Cancel and immutable information

- Question 1: "Layout: two sections: This device (account naming, sync trigger, conflict priority) and Shared settings (balancing account). Agree?"
- Question 2: "Saving: changes apply only after clicking Save. Cancel restores saved values and keeps the Settings screen open. Agree?"
- Question 3: "Information: also show base currency, amount precision and rate precision in Shared settings as read-only fields, since they were fixed during bookkeeping creation. Agree?"
- Accepted answer to all three: "all agree"
- Source: requesting user, this conversation. Recorded the section layout, staged Settings edits with explicit Save/Cancel, and read-only creation-time information. Existing configuration scopes, immutability, precision and balancing rules remain applicable. No separate DisplayDecimalPlaces setting is introduced.
- Affected IDs: BR-005/012/017/018/029/034; BC-001/004/005/009; FR-001/004/005/009 and Settings — main screen. TRD Settings UI requires later alignment; no TRD or implementation change in this turn.
- BRD 0.161 becomes Draft 0.162; no full-document approval is inferred.

### 2026-10-05 — Device Settings controls and optional account-name currency suffix

- Question 1: "Account naming: combo with six classification orders, a single-character separator textbox, and a live example of the resulting name. Agree?"
- Accepted answer 1 and addition: "--1 agree. Let's add new checkbox Add currency. This check box added currency. E.g is not checked Store/Food/Life and checked Store/Food/Life(UAH) (if account in UAH) (this require add bool parameter to the function in IAccountService)"
- Question 2: "Synchronization: three radio buttons: Manual only / On startup / On exit. Only one selected. Agree?"
- Accepted answer 2: "--2 agree"
- Question 3: "Conflict priority: two radio buttons: Prefer Master / Prefer this device, with explanation: Used when the same item changed on both sides. Agree?"
- Accepted answer 3: "--3. agree"
- Source: requesting user, this conversation. Recorded all three control choices and the Local Add currency checkbox. The suffix uses the account currency code in parentheses with no preceding space. The existing default-name, manual override and no-automatic-renaming rules remain applicable. The initial checkbox value was not supplied and remains unresolved.
- User-specified technical input: add a bool parameter to the account default-name function in IAccountService. Recorded for later technical alignment, without selecting a signature or changing backend code.
- Affected IDs: BR-005/012/029/034; BC-004/009; FR-004/009 and Settings — main screen. TRD requires later alignment for Settings controls, the Local currency-suffix option and account-name service contract. No TRD or implementation change in this turn.
- BRD 0.162 becomes Draft 0.163; no full-document approval is inferred.

### 2026-10-05 — Account-name currency suffix defaults and final empty-classification rule

- Question 1: "Default: initially unchecked, preserving the current naming format. Agree?"
- Accepted answer 1: "--1 agree"
- Question 2: "Base currency: when checked, include the code for base-currency accounts too. Agree?"
- Accepted answer 2: "--2 yes. It is not differences. Base or not"
- Question 3: "Empty classifications: preserve existing separators. With all classifications empty and currency UAH, the generated name becomes //(UAH). Agree?"
- Initial response rejected that empty case and reiterated the checked format: "{Correspondent}/{Category}/{Project}({Account.CurrencyName})", with examples Store/Food/Life(UAH) and currency suffixes (UAH)/(USD)/(EUR).
- Final explicit clarification superseding the initial rejection and the assistant's currency-only interpretation: "Got it. If all empty the default name is //(UAH)"
- Source: requesting user, this conversation. Recorded Add currency initially unchecked, applicability to all currencies including the base currency, and retention of classification positions/separators when appending the account currency identifier. The all-empty checked slash format is //(UAH), not (UAH). Existing stored/manual account names and the default-name/Restore behavior remain unchanged.
- Updated the owning account-name rule, Settings control, account-naming acceptance scenario and original naming decision register. The user-requested IAccountService boolean parameter remains recorded technical input for later implementation; no backend change in this turn.
- Affected IDs: BR-005/012; BC-004; FR-004; Q-03 and Settings — main screen. TRD requires later alignment for Local naming configuration and the default-name service contract, including the user's Account.CurrencyName notation and its UAH/USD/EUR examples. No TRD or implementation change in this turn.
- BRD 0.163 becomes Draft 0.164; no full-document approval is inferred.

### 2026-10-05 — Balancing-account picker eligibility and Settings navigation/save failures

- Question 1: "Balancing account: use the usual account-tree picker. Only base-currency accounts can be chosen; other accounts remain visible. Agree?"
- Accepted answer 1 and addition: "--1. agree. We should disable button Select when user selects group or non basic account"
- Question 2: "Unsaved changes: navigating away or exiting shows Save / Discard / Cancel. Save or Discard continues the requested action; Cancel keeps Settings open. Agree?"
- Accepted answer 2: "--2. agree"
- Question 3: "Save failure: keep Settings open with entered values and an error message. Previously saved settings remain unchanged. Agree?"
- Accepted answer 3: "--3 agree"
- Source: requesting user, this conversation. Recorded the full balancing-account tree with only base-currency account selection, including the disabled Select button for groups/non-base-currency accounts. All selection gestures enforce the same eligibility rule. Recorded the unsaved Settings navigation/exit choice and preservation of entered/prior saved values after a save failure; failed Save does not continue a pending navigation or exit request.
- Affected IDs: BR-005/012/017/018/029/034; BC-001/004/005/009; FR-001/004/005/009 and Settings — main screen. TRD requires later alignment for picker eligibility, pending Settings edits and configuration-save failure behavior. No TRD or implementation change in this turn.
- BRD 0.164 becomes Draft 0.165; no full-document approval is inferred.

### 2026-10-05 — Missing balancing account, empty separator default and sync-trigger activation

- Question 1: "Missing balancing account: show an empty field and allow saving other settings. Adding a balancing entry requires choosing a replacement account. Agree?"
- Accepted answer 1: "--1 agree"
- Question 2: "Invalid separator: show an error beside the textbox and disable Save until it contains exactly one non-whitespace character. Agree?"
- User's replacement for the empty-input case: "--2 If empty, just put default /"
- Question 3: "Changing sync trigger: saving does not immediately start synchronization. On startup applies at the next launch; On exit applies at the next actual exit. Agree?"
- Accepted answer 3: "--3 agree"
- Source: requesting user, this conversation. Recorded the missing-balancing-account field/save behavior, default / for an empty separator textbox, and deferred trigger activation. Empty separator input is no longer an error. The separator normalization timing, handling of whitespace-only input and presentation for other invalid input still require clarification in this batch; no acceptance of the proposed error/Save-disable behavior is inferred.
- Updated owning rules and Settings UI; replaced the contradictory empty-separator acceptance scenario. Existing currency-suffix, precision, manual synchronization and recovery rules remain unchanged.
- Affected IDs: BR-005/012/018/034; BC-004/005/009; FR-004/005/009; Q-03 and Settings — main screen. TRD requires later alignment for Settings validation, missing balancing-account display and sync-trigger activation. No TRD or implementation change in this turn.
- BRD 0.165 becomes Draft 0.166; no full-document approval is inferred.

### 2026-10-05 — Separator input limit and normalization confirmed

- Exact clarification question: "One clarification: limit the separator textbox to one character. When focus leaves it or Save is clicked, replace empty or whitespace-only input with /. Agree?"
- Accepted answer: "agree"
- Source: requesting user, this conversation. Confirmed the one-character input limit, whitespace handling and normalization timing. Empty/whitespace-only input defaults to / on focus loss or Save, without a validation error. Updated the owning rule, Settings UI, account-naming acceptance scenario and naming decision register; removed the active pending validation wording. This Settings discussion batch is complete; the next area is Help.
- Affected IDs: BR-012; BC-004; FR-004; Q-03 and Settings — main screen. TRD requires later alignment for separator input/normalization alongside the earlier Settings changes. No TRD or implementation change in this turn.
- BRD 0.166 becomes Draft 0.167; no full-document approval is inferred.

### 2026-10-05 — Illustrated PDF guide deferred; About popup confirmed

- Question 1: "Guide: a read-only main-window screen with a short built-in guide, available offline. Agree?"
- User's replacement of the guide format: "--1. I think it's should be pdf with pictures"
- Question 2: "Navigation: topic list on the left, selected text on the right. Topics: Getting started, Transactions, Catalogs, Reports, Synchronization, Settings. Agree?"
- User's deferral: "--2. Pdf we will make latter."
- Question 3: "About: a button opens a modal popup showing the application name and version, with Close. Agree?"
- Accepted answer 3: "--3. agree"
- Source: requesting user, this conversation. Recorded a PDF with pictures and deferred its authoring to a later task, without assuming version-two scope. The proposed built-in text guide, two-pane topic navigation and topic list are not accepted requirements. Recorded the accepted modal About popup. Guide access/distribution/availability UI requires clarification; the PDF itself is not created in this turn.
- Affected items: Main Navigation and Help and About. TRD requires later alignment for Help access and the About popup once remaining UI decisions are settled. No TRD or implementation change in this turn.
- BRD 0.167 becomes Draft 0.168; no full-document approval is inferred.

### 2026-10-05 — Help dialog and offline PDF access confirmed

- Question 1: "Help opens a small modal dialog with User guide / About / Close. User guide stays disabled until the PDF is available. Agree?"
- Accepted answer 1: "--1 Agree"
- Question 2: "User guide opens the PDF in the default Windows PDF viewer. Agree?"
- Accepted answer 2: "--2 agree"
- Question 3: "Once ready, bundle the PDF with the application so Help works offline. Agree?"
- Accepted answer 3: "--3 agree"
- Source: requesting user, this conversation. Recorded all three Help UI decisions and removed the active pending guide-access wording. The illustrated guide's authoring/content remains deferred to a later task; no PDF is created in this turn. The previously accepted modal About popup remains unchanged. This Help discussion batch is complete; the next area is first-start setup UI.
- Affected items: Main Navigation and Help and About. TRD requires later alignment for Help/About modal presentation, PDF availability, offline bundling and launching the default Windows viewer. No TRD or implementation change in this turn.
- BRD 0.168 becomes Draft 0.169; no full-document approval is inferred.

### 2026-10-06 — First-start setup fields, creation controls and application exit

- Question 1: "Setup dialog: one modal dialog with Login, Password and Create / Open / Exit buttons. Agree?"
- Question 2: "Creation settings: base-currency picker and amount/rate precision combos (0–4, defaults 2 and 4). This section is disabled whenever Create is unavailable. Agree?"
- Question 3: "Closing: when no operation is running, Exit or X closes the app. Successful setup closes the dialog and opens Ledger. Agree?"
- Accepted answer to all three: "all agree"
- Source: requesting user, this conversation. Recorded the modal first-start UI, creation controls and exit/success navigation. Existing local-copy gating, Master-existence restrictions and immutable creation-time configuration remain applicable. Updated the Create rule/capability flow to explicitly include the already required amount/rate precision selections and their BR-017 trace.
- Affected IDs: BR-002/003/017; BC-001/002; FR-001/002 and First-start setup — dialog. TRD requires later alignment for setup presentation, creation controls and exit/navigation. No TRD or implementation change in this turn.
- BRD 0.169 becomes Draft 0.170, dated 2026-10-06; no full-document approval is inferred.

### 2026-10-06 — Master-check status, setup progress and return after failure/cancellation

- Question 1: "Master check: show Checking Master / Master exists / No Master / Check failed. After failure, offer Retry check. Agree?"
- Question 2: "Create/Open progress: use a modal popup showing the current stage and Cancel. Setup remains blocked; cancellation keeps progress open until the service handles it. Agree?"
- Question 3: "Failure or cancellation: return to Setup with entered values preserved. Show an error for failure; retries remain manual. Agree?"
- Accepted answer to all three: "agree all"
- Source: requesting user, this conversation. Recorded the three setup UI rules in the owning Create/Open rule and First-start setup section. No Master is only confirmed absence; failure/unknown state keeps Create unavailable. Cancellation handling refers to the local service and does not imply Master rollback. The existing created-Master/failed-download rule remains applicable.
- Affected IDs: BR-002/003; BC-001/002; FR-001/002 and First-start setup — dialog. TRD requires later alignment for status presentation, manual check retries, progress/cancellation and preservation of setup input. No TRD or implementation change in this turn.
- BRD 0.170 becomes Draft 0.171; no full-document approval is inferred.

### 2026-10-06 — Explicit base-currency selection and unknown Create outcome; field availability pending

- Question 1: "Field availability: enable creation fields once Master absence is confirmed. Keep them editable while required inputs are incomplete; Create stays disabled until inputs are valid. Agree?"
- Answer requiring explanation: "--1. I don't understand"
- Question 2: "Base currency: initially unselected; the user must choose it before creating bookkeeping. Agree?"
- Accepted answer 2: "--2. Agree"
- Question 3: "Unknown creation outcome: if Create loses its response, keep Create disabled and offer Retry check. Master exists → use Open; confirmed absence → allow Create again. Agree?"
- Accepted answer 3: "--3 Agree"
- Source: requesting user, this conversation. Recorded explicit base-currency selection and manual resolution of an unknown Master-creation outcome. Earlier absence confirmation must not enable another Create while that outcome is unknown. Confirmed existence routes to Open; confirmed absence allows Create subject to valid required input. Field availability while the Create button is disabled by incomplete input remains unresolved in this batch; the proposed field/button distinction is not accepted.
- Affected IDs: BR-002/003/017; BC-001/002; FR-001/002 and First-start setup — dialog. TRD requires later alignment for the empty initial base-currency field and uncertain creation-outcome handling. No TRD or implementation change in this turn.
- BRD 0.171 becomes Draft 0.172; no full-document approval is inferred.

### 2026-10-06 — Credentials-first automatic attachment/creation route

- Previous clarification asked whether creation fields remain usable while required input is incomplete.
- User's replacement flow: "User enter login/password. If master exist, new Local attaches to this master. If doesn't exist, new Master creates"
- Source: requesting user, this conversation. Recorded credentials-first Master determination and application selection of the existing-Master attachment or absent-Master creation branch. This supersedes the prior manual Create/Open choice and its field/button availability question. Required explicit base-currency selection and amount/rate precision settings still apply to new-Master creation. Activation controls, creation-settings presentation and navigation remain unresolved UI decisions.
- Updated BR-003, the owning setup section, BC-001/002 flows/scenarios and Q-13 wording. Existing manual retries, created-Master preservation, unknown-outcome checks, authentication and no-local-copy access restrictions remain applicable. Earlier clarification entries and approved 0.32 provenance are preserved.
- Affected IDs: BR-002/003/017; BC-001/002; FR-001/002; Q-13 and First-start setup — dialog. TRD first-use flow/contracts and setup UI require later alignment with the credentials-first route. No TRD or implementation change in this turn.
- BRD 0.172 becomes Draft 0.173; no full-document approval is inferred.

### 2026-10-06 — Continue, same-dialog creation step and Back confirmed

- Question 1: "Credentials step: Login, Password, Continue / Exit. Continue checks Master; if it exists, attachment starts automatically. Agree?"
- Question 2: "Master absent: the same dialog shows currency/precision fields and a Create button. Agree?"
- Question 3: "Back: before creation, return to the credentials step while preserving entered values. Agree?"
- Accepted answer to all three: "all agree"
- Source: requesting user, this conversation. Recorded the credential-step controls, automatic existing-Master attachment after Continue, same-dialog creation step and Back before creation. Removed the active unresolved setup-controls wording. Existing authentication, required creation settings, manual retry/unknown-outcome handling, progress/cancellation and setup access restrictions remain applicable.
- Affected IDs: BR-002/003/017; BC-001/002; FR-001/002 and First-start setup — dialog. TRD first-use UI requires later alignment for the Continue/Create/Back controls and two steps within one modal dialog. No TRD or implementation change in this turn.
- BRD 0.173 becomes Draft 0.174; no full-document approval is inferred.

### 2026-10-06 — Single Windows instance, restored window state and no theme feature

- Question 1: "Single instance: launching the app again brings the existing window and its active modal popup to the front. Agree?"
- Question 2: "Window state: remember the main window's size, position and maximized state between launches. Agree?"
- Accepted answer to questions 1 and 2: "1,2 agree."
- Question 3: "Appearance: follow Windows light/dark theme automatically. Agree?"
- User's rejection: "3. Don't need theme"
- Source: requesting user, this conversation. Recorded single-instance Windows activation and main-window state persistence. Recorded that no application theme feature is required; the automatic switching proposal is not accepted. No fixed light/dark mode or custom palette is inferred. Existing modal restrictions and session-only screen-state retention remain unchanged.
- Affected items: Main Navigation, Windows application and window state, and Main-window screen state. TRD Windows-host requirements require later alignment for activation, window-state restoration and theme-feature scope. No TRD or implementation change in this turn.
- BRD 0.174 becomes Draft 0.175; no full-document approval is inferred.

### 2026-10-06 — Minute-only transaction time replaces seconds input

- User decision: "CalendarDatePicker - OK. TimePicker. Let's change requirements. Will use without seconds TimePicker is OK".
- Source: requesting user, this conversation. Transaction time display/input uses 24-hour HH:mm without seconds, replacing the prior HH:mm:ss requirement. Calendar date selection remains accepted; specific built-in Windows controls are recorded in TRD.
- Device-local display and UTC timestamp storage remain binding. This UI decision does not establish timestamp truncation, treatment of pre-existing seconds or seconds for new/edited times; those details remain TQ-15. Report default-name timestamp formats and synchronization timeout seconds are unrelated and unchanged.
- Affected items: Windows display and input formats; Ledger transaction dialog; BC-005/FR-005; TRD Windows UI integration and TQ-15.
- BRD 0.175 becomes Draft 0.176. No full-document approval, database migration or application-code change is inferred.

### 2026-10-06 — Seconds on transaction save

- Exact question: "Next: I propose seconds = 00 for new transactions or when time changes. If an existing transaction's time stays unchanged, preserve its stored seconds. Agree?"
- Accepted answer: "agree".
- Source: requesting user, this conversation. New transactions and changed transaction times save seconds as 00. An unchanged existing time preserves its stored seconds despite the minute-only display/input. This resolves the previous seconds policy gap without requiring a database-wide truncation or migration.
- Affected items: Windows display and input formats; Ledger transaction dialog; BC-005/FR-005; TRD date/time controls and TQ-15.
- BRD 0.176 becomes Draft 0.177. No full-document approval or application-code change is inferred.

### 2026-10-06 — Flattened tree expansion and row interaction

- Source: requesting user, this conversation, following the supplied TreeGrid.png design and ListView-based flattened-tree proposal.
- Accepted answers: "--1. agree" for a separate bound visible-row collection; "--2. agree" for visibility through every ancestor and preserved nested expansion state; "--4. Agree" for nullable report check state; "One interaction detail Agree" for arrow-only expansion with ordinary row selection.
- Recorded arrow versus row-click behavior and expansion restoration in the shared catalog interaction rules. Technical collection, row-model and checkbox representation choices belong to TRD.
- Item 3 remains a clarification: the user accepts indentation if it can use a monospace font. No layout-spacer or monospace-font requirement is inferred as settled.
- Affected items: catalog windows/selection modes; BR-024; BC-003/004/006/007/008; TRD Windows UI integration and TQ-15.
- BRD 0.177 becomes Draft 0.178. No full-document approval or application implementation is inferred.

### 2026-10-06 — Selection after collapse confirmed

- Requesting user agreed: when collapsing a group hides the selected row, select that group; selection elsewhere stays unchanged.
- Resume discussion in batches of three related questions at the user's request.
- BRD 0.178 becomes Draft 0.179. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Tree/table headers and overflow confirmed

- User accepted stationary column headers without sorting and single-line text with ellipsis/full-text tooltips. User rejected horizontal scrolling: users should make columns narrower.
- Width-configuration details remain open; no automatic resizing policy is inferred.
- BRD 0.179 becomes Draft 0.180. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Column setup and local preferences confirmed

- User accepted all three proposals: Columns popup with editable widths and Apply/Cancel, local per-view width persistence separate for main screens and selection popups, and Restore defaults.
- BRD 0.180 becomes Draft 0.181. No full-document approval or application implementation is inferred.

### 2026-10-06 — Percentage column widths and limits confirmed

- User accepted widths expressed as percentages totaling 100%, proportional resizing with the window, minimum widths protecting essential controls, and fixed column order with all columns visible in version one.
- The minimum-viewport fallback is still open; no horizontal scrolling is introduced.
- BRD 0.181 becomes Draft 0.182. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Minimum window width and cell alignment confirmed

- User accepted the minimum usable window/popup width and the proposed text/control alignment, adding that the currency-name string in the Account tree must be centered.
- User requested an explanation of the proposed deep-nesting indentation cap. It is not approved; finish this clarification before the next question batch.
- BRD 0.182 becomes Draft 0.183. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Fixed eight-level visual indentation cap confirmed

- User specified a constant limit of 8 indentation steps. Every deeper row is displayed at level-8 indentation; the underlying hierarchy is unchanged. This replaces the pending proposal for a width-dependent cap.
- BRD 0.183 becomes Draft 0.184. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Tree arrow-key navigation confirmed

- User accepted all three keyboard proposals: Up/Down moves through visible rows; Right expands or enters an expanded group; Left collapses or navigates to its parent, with no parent navigation at the root.
- BRD 0.184 becomes Draft 0.185. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Tree activation and checkbox shortcuts confirmed

- User accepted Enter matching double-click, Home/End selecting the first/last visible row, and Space toggling a report-tree checkbox with partial becoming fully checked.
- BRD 0.185 becomes Draft 0.186. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Tree refresh and failure behavior confirmed

- User accepted refresh on reactivation after saved catalog changes, retaining tree state subject to existing explicit reveal rules, and keeping old rows with Retry after refresh failure while disabling editing and selection confirmation. Cancel/Close remains available.
- BRD 0.186 becomes Draft 0.187. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Synchronous ordinary local loading and saving confirmed

- User rejected additional local loading UI and the proposed save-time busy controls, requesting synchronous execution because SQLite operations are expected to be fast. Do not infer removal of existing validation/error or refresh-failure rules; remote synchronization/setup keeps its distinct flows.
- BRD 0.187 becomes Draft 0.188. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Decimal editing and validation boundaries confirmed

- User accepted unfinished text during typing, validation/precision/rounding on focus loss or Save, and preserving invalid text with a field-level error while preventing Save until corrected.
- BRD 0.188 becomes Draft 0.189. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Plain numeric editing and focus behavior confirmed

- User accepted select-all on entering an amount/rate field and focusing the first invalid field on Save while preserving other entered values. User corrected editing to plain unformatted text, without regional formatting; formatting occurs after focus loss.
- Editing decimal separator remains to be clarified before closing this question batch.
- BRD 0.189 becomes Draft 0.190. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Dot decimal separator for editing confirmed

- User chose a dot as the decimal separator in plain amount/rate editing text, independent of Windows regional settings. Regional display formatting still applies after leaving a valid field.
- BRD 0.190 becomes Draft 0.191. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Numeric paste, keypad and syntax confirmed

- User accepted plain dot-decimal paste with surrounding whitespace ignored and currency/grouping symbols rejected, numeric keypad decimal normalized to dot, and simple decimal numbers without expressions or scientific notation.
- BRD 0.191 becomes Draft 0.192. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Popup placement, resizing and saved dimensions confirmed

- User accepted all three proposals: center over parent within the monitor work area; resize tree pickers, transaction/template editors and report results while keeping simple forms fixed; remember dimensions locally by popup type and catalog/mode for tree pickers, reopening centered.
- BRD 0.192 becomes Draft 0.193. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Main-window-only minimize and manual monitor adjustment

- User rejected stack minimization/restoration and automatic accommodation for a smaller monitor. Only the main window has a minimize button; users close all popups before adjusting the main window. This supersedes the prior automatic work-area position adjustment.
- User questioned the need for a taskbar. Clarify Windows taskbar terminology before selecting its application representation.
- BRD 0.193 becomes Draft 0.194. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Main-window Windows taskbar icon confirmed

- After clarification of Windows taskbar terminology, user accepted a normal taskbar icon for the main window and no separate popup icons. This does not introduce popup minimization or a stack-minimize command.
- BRD 0.194 becomes Draft 0.195. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Local JSON UI preferences confirmed

- User accepted local JSON storage under the Windows user profile without synchronization; save column widths on Apply, popup dimensions on closing, main-window geometry on exit; fall back to defaults for missing/invalid UI settings without affecting bookkeeping data.
- BRD 0.195 becomes Draft 0.196. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Drag reorder, invalid-drop feedback and edge scrolling confirmed

- User accepted sibling reordering with an insertion line, keeping separate group/element sequences; invalid destinations show a not-allowed cursor with no mutation; dragging near viewport edges scrolls the tree. Existing move/merge gestures and mode restrictions remain binding.
- BRD 0.196 becomes Draft 0.197. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Favorites reordering allowed; placement specified

- User rejected disabling reorder under Favorites only. Insert immediately after the preceding visible sibling in the full sequence, or first when dropped at the start. The stated initial Order of 1 needs reconciliation with the existing zero-based Order contract.
- The other two questions in this batch, Escape canceling only a drag and retaining hover-expanded groups, remain unanswered; no approval is inferred.
- BRD 0.197 becomes Draft 0.198. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Drag cancellation and start-position clarification

- User answered yes to the first-position clarification, interpreted as retaining stored Order = 0 rather than changing numbering, and agreed to Escape canceling only the drag and preserving hover-expanded groups.
- BRD 0.198 becomes Draft 0.199. No full-document approval or implementation completion is inferred.

### 2026-10-07 — English technical text and original business language

- User clarified that all technical information in reports, logs and similar outputs is English; business information is in the user language. Preserve stored business text without translation. This resolves the language question, not CSV byte encoding.
- BRD 0.199 becomes Draft 0.200. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Sync-only remembered token authorization

- User clarified that authorization is for synchronization, not local work, then accepted a server-issued remembered token without saving the password, current-user Windows DPAPI protection, and login again on expired/rejected authorization while preserving local data and pending changes.
- Affects BR-005 and TQ-03. BRD 0.203 becomes Draft 0.204. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Per-Local tokens and same-account reauthorization

- User accepted all three proposals: independent authorization token per registered Local copy; read-only existing login and empty password for reauthorization to the same Master account; canceling login cancels sync but preserves local work and offline access subject to existing expiry/recovery rules.
- Affects BR-005 and TQ-03. BRD 0.204 becomes Draft 0.205. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Token file, missing-token recovery and network failures

- User accepted a separate DPAPI-protected token file under the Windows user profile outside database/UI JSON, reauthentication for missing/unreadable tokens retaining the current Local registration/database, and keeping tokens on connection failures rather than treating those failures as rejected authorization.
- Affects BR-005 and TQ-03. BRD 0.205 becomes Draft 0.206. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Token lifetime, authoritative clock and ownership scope

- User accepted all three proposals: fixed 90-day token lifetime from issue without per-sync extension, Master UTC clock determines expiration, and every synchronization request checks token ownership of the owner/Master dataset/Local registration. Token lifetime is distinct from Local-copy expiry.
- Affects BR-005 and TQ-03. BRD 0.206 becomes Draft 0.207. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Login case/space rules and exact passwords

- User accepted all three proposals: case-insensitive login matching; trim leading/trailing login spaces before account lookup/creation; case-sensitive password with no trimming or other normalization.
- Affects BR-003/005 and TQ-03. BRD 0.207 becomes Draft 0.208. No full-document approval or implementation completion is inferred.

### 2026-10-08 — PasswordHasher, rehash after login and temporary throttling

- User accepted ASP.NET Core PasswordHasher with salted hash storage, upgrading old hashes after successful verification when requested by the hasher without changing the password, and temporary throttling of repeated failed login attempts without permanent account lockout.
- Affects BR-005 and TQ-03. Exact work factors and throttle policy remain open. BRD 0.208 becomes Draft 0.209. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Login throttling removed from version one

- User rejected all three throttle-detail questions, specifying no limit in the first version. This supersedes the earlier acceptance of temporary throttling; remove attempt limits, cooldowns and failed-attempt lockout from active version-one requirements. Accepted password hashing and rehash behavior remain unchanged.
- Affects BR-005 and TQ-03. BRD 0.209 becomes Draft 0.210. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Master endpoint configuration and token address boundary

- User accepted all three proposals: local-file Master URL configuration without a UI editor, HTTPS for remote connections with HTTP only for localhost development, and reauthorization on address changes without sending the saved token to a different address or losing local data/pending changes.
- Affects BR-005, cloud connection/authentication contracts and TQ-03. BRD 0.210 becomes Draft 0.211. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Endpoint reload, configuration errors and dataset identity

- User accepted all three proposals: read Master URL at startup with restart required for file changes; missing/invalid URL reports a synchronization configuration error without blocking otherwise permitted local work; reauthorization at a different server must match the existing MasterDatasetKey, not merely the login.
- Affects BR-005 and Master connection/authorization contracts. BRD 0.211 becomes Draft 0.212. No full-document approval or implementation completion is inferred.

## Approval

- Current version: **Draft 0.219**, not submitted for full-version approval. The date-rule and account-currency corrections are explicitly accepted; no full-document approval is inferred.

### Prior approved baseline — provenance

- **Approved 0.32**.
- Approver: requesting user in this conversation; no personal name supplied or inferred.
- Decision date: 2026-09-27.
- Source: explicit current user message, “I approve BRD. Lets start with TRD”.
- Scope: entire BRD 0.32, covering core bookkeeping, synchronization and first use, including proposed acceptance formulations. Q-01 approval is satisfied by this decision; preceding drafting/history text is retained as provenance.
- Substance and identifiers unchanged by this metadata-only approval record. Discovery documents remain Draft.
- Historical next step for 0.32: draft TRD. This prior approval does not cover BRD 0.33, approve TRD, or authorize implementation.


## Quick account filters — user request 2026-10-18

Source and authorization: the user explicitly requested these requirements and implementation together. This feature authorization does not approve the entire document.

- Provide five numbered account shortcuts after the account filter, separated from its controls.
- Choosing an account stores it in the lowest-numbered empty slot. With no empty slots, replace the slot immediately after the last stored slot, wrapping from 5 to 1. Filling an empty slot makes that slot the new replacement starting point.
- Clearing the active account filter shows all transactions and retains the shortcuts. Clicking an occupied slot restores its account filter; its tooltip shows the account name. Empty slots are disabled.
- If a shortcut's account was deleted, clicking it shows a message and empties that slot. If it was also the active filter, return to all transactions.
- Acceptance sequences for successive new accounts: 1-2-3-4-5-1-2; after filling 1-5 then removing slot 3: 3-4-5-1; after filling 1-4 then removing slot 3: 3-5-1-2-3.
- Implementation assumptions: shortcuts last for the current application session, survive navigation between catalogs, and are not saved across restarts. Selecting an already stored account reuses its slot and refreshes its name without advancing the replacement position. Restoring a shortcut also leaves that position unchanged.

### 2026-10-21 — Permanent balancing account and Master-owned configuration

- User approved a permanent BalancingAccountId, replacing DefaultBalancingAccountId without changing its GUID. The account may be updated and moved but not deleted, including by combination into another account. Base currency remains immutable; its initial rate remains protected.
- Removed the configurable balancing-account selection. System configuration becomes read-only on Local and no longer participates in outgoing entity change tracking. These decisions supersede the earlier selectable/deletable balancing-account behavior.
- User approved Master synchronization metadata names LocalRegistration (Id, LocalDatasetKey, SyncDateTime, SyncRevision) and LocalSyncBatch (Id, LocalRegistrationId, LocalRegistration, SyncKey, Revision, PayloadHash).
- SyncDateTime is the Master UTC timestamp of successful acknowledgement; SyncRevision is the Local-installed revision confirmed to Master. Neither represents a batch identifier.

### 2026-10-22 — Download without pending Local changes

- User approved downloading the latest consistent Master database without first submitting changes, provided Local has no unsynchronized work. This includes both changes still in the local database and captured batches retained in pending synchronization JSON.
- A download can be newer than the revision returned by an earlier synchronization. Local acknowledges the actual revision only after successful installation, and older acknowledgements must not decrease the recorded Local revision.

### 2026-10-22 — Permanent currency identities

- User approved a maintained, bundled currency catalog with one permanent GUID per currency. All installations use those identities; adding a supported currency to the catalog preserves every existing identity.
- Concurrent creation of the same currency is reconciled using its shared identity and content priority. Currency rates match by CurrencyId and Date, with conflicting values resolved using priority rather than incoming rate GUID equality.
- Re-adding a soft-deleted currency restores its existing row. After physical deletion, adding that currency creates a row with the same permanent currency ID. The dataset's base currency is selected through SystemConfig.BaseCurrencyId rather than a global base-currency constant.

### 2026-10-22 — Remove Local inactivity expiration

- User removed the 90-day Local-copy business requirement: users may merge at any time. This supersedes all earlier Local-expiry, forced disposal, replacement and expiry-overrides-recovery decisions.
- Retired BC-011 / FR-011 and the expiry-replacement flow. Registration and acknowledgement history remain; neither inactivity nor an old acknowledgement discards pending work.
- The 2026-12-12 clarification to BR-032 limits this rule to registrations that have completed their first acknowledgement. A permanently inactive copy can therefore retain markers indefinitely; no automatic deregistration policy is introduced.
- Authorization-token lifetime and reauthentication are separate and unchanged.

### 2026-11-30 — Report catalog and handling responsibilities

Source: requesting user, report-service review and explicit follow-up decisions. Applies to BR-024–028 and FR-007/008; supersedes conflicting earlier report maintenance workflow descriptions.

- Reports use the same group tree, movement, ordering, favorites, group merging and soft-delete behavior as the existing catalogs. Report element merging is unsupported. Browsing loads catalog fields without report instructions; opening the editor loads the complete report.
- Report instructions contain no copy of the report identity. Definition conversion validates instructions without persisting them; the ordinary catalog save owns persistence and its atomic tracking changes.
- Saved From and To remain optional. HideEmptyPeriods may remain null or false and is ignored for Balance reports; its stored value is preserved when changing report type.
- Run prepares and obtains any required size confirmation before saving or calculating. If entered dates differ from the saved nullable dates, it serializes the definition with only those dates changed and performs the ordinary report Update. Unchanged dates skip serialization and Update. Automatically resolved dates do not replace saved null values.
- Editor Save cleans selections, including rename-only saves. Run date saves preserve missing identities and redundant overrides. Conversion explicitly distinguishes these two modes. Canceling size confirmation makes no changes; calculation failure after a successful Update does not undo that Update.
- No transaction spans conversion and catalog persistence. Individual catalog mutations retain their ordinary atomic data, ordering and tracking behavior. Calculation continues to use ordinary reads with the previously agreed UI blocking.

### Reporting selection cleanup clarification

Source: requesting user approval of the three cleanup rules during ConvertFromDefinition discussion.

- All selects the classification tree by default; explicit group and element exclusions still apply, and deeper explicit inclusions may restore selection. IncludeUnassigned remains independent of All.
- An identity simultaneously included and excluded within the same group or element selection is invalid; no implicit conflict priority is assigned.
- Cleanup preserves meaningful selections on existing empty groups. Overrides identical to inherited selection are redundant and may be removed, including on empty groups, without changing effective selection.
