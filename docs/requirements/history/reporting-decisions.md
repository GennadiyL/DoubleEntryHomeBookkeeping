# Reporting decision history

Status: Historical, non-authoritative. Extracted on 2026-11-19 during BRD consolidation. Rejected and superseded proposals are retained only as provenance. Current rules are BRD BR-023–028 and the Reporting sections of TRD.

### 2026-10-08 — Report failures

User agreed to all three report failure proposals: invalid saved JSON produces an error without replacing saved settings; calculation failure after successful date saving keeps those dates and returns to the report list with an error; failed CSV export retains the results popup and allows retry.

### 2026-10-08 — Shared report catalog and fresh data

User confirmed ReportGroup and report group/favorite/order conventions match the other five catalogs. Existing-report migration was not accepted: the application is pre-production and will use updated initial scripts/data with databases created from scratch. Technical initialization details are recorded in TRD 0.227.

### 2026-10-05 — Reports list and commands

- Question: Reports screen starts with a list of saved reports and New / Edit / Delete / Run buttons?
- Accepted answer: "Agree."
- Source: requesting user, this conversation. Added Reports — main screen under Main Navigation. Existing report-definition and on-demand calculation rules remain under BR-028; editor, filter-picker and results presentation are separate upcoming UI decisions.
- Related capabilities BC-007/008 and requirements FR-007/008, under BR-023–BR-028. TRD report UI requirements require later alignment.
- BRD 0.143 becomes Draft 0.144; no full-document approval is inferred.

### 2026-10-05 — Reports editor, filter trees and pre-run date selection

- Question 1: "Editor: New/Edit opens a modal report editor with Name, date range, grouping and filters. Save/Cancel follows our existing rules. Double-click a saved report opens Edit. Agree?"
- Accepted answer 1: "--1. Agree"
- Question 2: "Filters: Category, Project and Correspondent each have a modal tree picker with checkboxes and Unassigned. Users can change selections, but cannot add/edit/delete catalog items here. Agree?"
- Accepted answer 2: "--2. Agree. These trees are different. They contains checkboxes on the groups and elements + unassignment row."
- Question 3: "Results: Run opens a modal results window. From the list, it uses saved settings. From the editor, it previews current settings without saving them. Close returns to the list or editor. Agree?"
- User's replacement for question 3: "--3. Before run, user should see modal popup and can choose new range, (from-to, current week, current month, current year, +/- week , moths, year). After clicking run, the new range should be saved to the report. Then user can see report result and can save them"
- Source: requesting user, this conversation. Recorded accepted editor/filter requirements and the explicit replacement Run flow. Removed the superseded exclusion of relative report periods to allow the requested date shortcuts. Saving generated results is now required; its destination/format, exact shortcut behavior and handling of new/unsaved settings remain unresolved within this batch. The previously proposed unsaved-preview behavior and modal results placement are not accepted requirements.
- Related capabilities BC-007/008 and requirements FR-007/008, under BR-023–BR-028. TRD report UI/date and result-saving requirements require later alignment; no TRD change in this turn.
- Discussion workflow: the user requests three related questions per batch, recording accepted answers first, and resolving clarifications in the current batch before starting the next. This explicit instruction overrides the skill's single-question workflow.
- BRD 0.144 becomes Draft 0.145; no full-document approval is inferred.

### 2026-10-05 — Report date shifts, date-only update and CSV results

- Question 1: "Date buttons: Should Current week/month/year select the complete calendar period, and +/− move to the next/previous complete period? Example: February 1–28 → March 1–31. Or should +/− shift both entered dates?"
- Accepted answer 1: "--1. both entered date"
- Question 2: "Unsaved settings: When running from the editor, should Run save all current settings, including a new report? Or must the user Save first, with Run saving only the chosen date range?"
- Accepted answer 2: "--2. No. Ut should update current report only with date range information"
- Question 3: "Save results: Do you mean exporting a file, or keeping a calculated snapshot inside the app? If a file, which formats for version one—Excel, PDF, CSV?"
- Accepted answer 3: "--3. User can see result in the modal popup and can save it to the csv file"
- Source: requesting user, this conversation. Previous/next shifts both entered dates; Run changes only the current report date range, without saving other settings; results are modal and can be saved to CSV. No acceptance of full-current-period boundaries, month/year edge handling, Run availability for new/unsaved reports or detailed CSV contents is inferred.
- Affected IDs: BR-026/028; BC-007/008; FR-007/008 and Reports — main screen. TRD report UI/date and CSV requirements require later alignment; no TRD change in this turn.
- BRD 0.145 becomes Draft 0.146; no full-document approval is inferred.

### 2026-10-05 — Report calendar boundaries, saved-list Run and complete CSV export

- Question 1: "Date boundaries: Current buttons select the full calendar week/month/year. Month/year shifts use the last valid day when necessary: January 31 + one month → February 28. Agree?"
- Accepted answer 1: "--1 agree"
- Question 2: "Run flow: Run is available from the saved-report list. The editor has Save/Cancel; a new report must be saved before running. Canceling the date popup changes nothing. Agree?"
- Accepted answer 2: "--2. agree"
- Question 3: "CSV: A standard Save dialog lets users choose filename/location. Export the complete calculated table, including headers, grouping labels, currency codes and totals. Agree?"
- Accepted answer 3: "--3. agree"
- Source: requesting user, this conversation. Recorded the three accepted decisions and removed their active unresolved wording. Week boundaries remain Monday–Sunday under BR-026. This completes the pending date/Run/export questions; results layout, range changes while viewing results and report-list deletion interaction form the next Reports batch.
- Affected IDs: BR-026/028; BC-007/008; FR-007/008 and Reports — main screen. TRD report/date/CSV requirements require later alignment; no TRD change in this turn.
- BRD 0.146 becomes Draft 0.147; no full-document approval is inferred.

### 2026-10-05 — Read-only report results, double-click Run and confirmed list deletion

- Question 1: "Results layout: Report name and date range at the top, a read-only table using the chosen grouping, and Save CSV / Close buttons. Agree?"
- Accepted answer 1: "--1. agree"
- Question 2: "Change dates: Add a Change dates button to results. It opens the date popup; Run updates the saved range and refreshes the existing results. Cancel keeps the current results. Agree?"
- User's replacement for question 2: "-- 2. User double click (or run command) on the report. App showes popup with date range. user can change range and clicks run button (or Enter). app closes this popup and opens fully read-only popup with repost results"
- Question 3: "Delete report: Confirm deletion with the report name. Afterwards, select the next row, or the previous row if the deleted row was last. If none remain, clear selection. Agree?"
- User's replacement for question 3: "--3. User can click in the list of reports delete button (menu). After confirmation app deleted report"
- Source: requesting user, this conversation. Results layout is accepted. Double-click now invokes Run, superseding the earlier double-click Edit rule. The date popup closes before the read-only results popup opens; dates are changed by running again from the saved-report list. The proposed Change dates control is not accepted. Delete is available through the reports list button/menu and requires confirmation; the proposed automatic post-delete selection rule is not inferred from this answer.
- Affected IDs: BR-028; BC-007/008; FR-007/008 and Reports — main screen. TRD report UI requirements require later alignment; no TRD change in this turn.
- BRD 0.147 becomes Draft 0.148; no full-document approval is inferred.

### 2026-10-05 — Report saved-range initialization, invalid ranges and open-boundary shifts

- Question 1: "Initial range: The date popup starts with the report's saved range. For a new report, default to the current calendar month. Agree?"
- Accepted answer 1: "--1. agree"
- Question 2: "Invalid range: If From is later than To, disable Run—including Enter—and show an error beside the dates. Agree?"
- Accepted answer 2: "-- 2. agree"
- Question 3: "Open ranges: If only one date is entered, +/− shifts that date and leaves the other blank. If both are blank, disable +/−. Current week/month/year still fills both dates. Agree?"
- Accepted answer 3: "--3. agree"
- Source: requesting user, this conversation. Recorded all three accepted date rules under BR-026 and Reports — main screen. Existing inclusive and optional-boundary semantics remain applicable; no new mandatory-date constraint is introduced. The date-popup questions in this batch are settled.
- Affected IDs: BR-026; BC-007/008; FR-007/008. TRD report date/UI requirements require later alignment; no TRD change in this turn.
- BRD 0.148 becomes Draft 0.149; no full-document approval is inferred.

### 2026-10-05 — Report filter root checkbox; grouping and picker acceptance still pending

- Question 1: "Grouping: Use a Currency first checkbox and a Group by combo: Category, Project, Correspondent, Day, Week, Month, Year. New reports default to Category, with Currency first off. Agree?"
- Answer requiring explanation, not acceptance: "--1. recall me about currency checkbox. I forgot my idea."
- Question 2: "Filter picker: OK returns checkbox choices to the report editor. Cancel keeps the previous choices. Changes are persisted only when the report itself is saved. Agree?"
- Answer requiring explanation, not acceptance: "--2. I don't understand"
- Question 3: "Bulk selection: Each filter tree has Select all / Clear all buttons. They include groups, elements and the Unassigned row. Agree?"
- User's accepted replacement for the bulk-selection control: "--3. No. We have root node. User can make select all /clear all via it's check box"
- Source: requesting user, this conversation. Recorded root-checkbox bulk selection without separate buttons. Grouping controls/defaults and picker commit/cancel behavior are not accepted and require explanation. Whether the root action includes Unassigned remains a focused clarification. Stay in this batch until these items are resolved.
- Affected IDs: BR-024; BC-007/008; FR-007/008 and Reports — main screen. Existing currency calculation/display rules under BR-026/027 are unchanged. TRD filter UI requires later alignment; no TRD change in this turn.
- BRD 0.149 becomes Draft 0.150; no full-document approval is inferred.

### 2026-10-05 — Report grouping levels, picker confirmation and independent Unassigned node

- Question 1 after explaining the existing currency-total rules: "Keep this checkbox, default off, with Group by = Category initially?"
- Accepted answer 1: "--1. Agree. Currency is the first level grouping. The second combo is second-level (or single level) grouping"
- Question 2: "Filter popup: While editing a report, you open the Category checkbox tree. OK closes the tree and returns your choices to the report editor. Cancel closes it and keeps the previous choices. The report editor's Save persists them; canceling the report editor discards them. Agree with this behavior?"
- Accepted answer 2: "--2. correct"
- Question 3: "Root checkbox: Should selecting/clearing the root also select/clear Unassigned? I suggest yes."
- User's replacement for question 3: "--3. no. Let's make in this way. On the first level 2 nodes: unassigned and root. Root is tree. It's OK to select and deselect need to click both checkboxes"
- Source: requesting user, this conversation. Grouping controls/defaults and picker OK/Cancel are accepted. The picker first level contains Unassigned and Root as independent siblings; Root controls only its groups/elements tree. Selecting/clearing everything requires both checkboxes. Removed the superseded pending wording. This discussion batch is settled.
- Affected IDs: BR-024/026; BC-007/008; FR-007/008 and Reports — main screen. Currency totals under BR-027 remain unchanged. TRD report/filter UI requirements require later alignment; no TRD change in this turn.
- BRD 0.150 becomes Draft 0.151; no full-document approval is inferred.

### 2026-10-05 — Report list columns and empty-result display; new ReportGroup proposal

- Question 1: "Reports list: Columns Name | Grouping | From | To. Grouping can show, for example, Currency → Category. Agree?"
- Accepted answer 1: "--1. Agree"
- Question 2: "Filter-tree search: Use the same Search / Next / Previous navigation as other trees, revealing matches inside collapsed groups. Searching leaves checkbox selections unchanged. Agree?"
- Answer introducing a different idea: "--2. You think we should create ReportGroup entity. With same functionality? Good idea. Agree"
- Question 3: "Empty results: Show No matching data in the results popup. If a classification filter has no selections, show the existing warning and name that filter. Agree?"
- Accepted answer 3: "--3. Agree"
- Source: requesting user, this conversation. Recorded report-list columns and empty-result presentation. The second question referred to existing classification filter trees, not report organization; the user response proposes ReportGroup with catalog-like functionality. Opened Q-17 for the group proposal and original search question without assuming hierarchy, actions or favorites. Resolve these clarifications before proceeding to another topic.
- Affected IDs: BR-023/028; BC-007/008; FR-007/008 and Reports — main screen; new Q-17. TRD list/results UI requires later alignment, and any settled report-group scope needs later technical revision. No TRD change in this turn.
- BRD 0.151 becomes Draft 0.152; no full-document approval is inferred.

### 2026-10-05 — Sixth ReportGroup hierarchy and classification filter-tree search

- Question 1: "Filter search: Enable Search / Next / Previous in those checkbox trees, keeping checkbox selections unchanged. Agree?"
- Accepted answer 1: "--1. If you are talking about Category, Project, Correspondent tree, yes"
- Question 2: "Report groups: Show saved reports in a tree. Groups contain reports and nested groups; the report editor gets a Group picker. Agree?"
- Accepted answer 2: "--2. Agree. The behavior should be equals as for others 5 groups"
- Question 3: "Management: Reuse existing group Add/Edit/Delete/Move/Merge and drag/drop rules, with Favorites for groups and reports. Double-click a group edits it; double-click a report runs it. Agree?"
- Accepted answer 3: "--3. agree"
- Source: requesting user, this conversation. Added ReportGroup as the sixth hierarchy, applying shared group/root protection, movement, merging, selection, modal group-choice routing and favorite behavior. Report double-click continues to Run. The existing explicit report duplicate-name allowance is preserved as a naming exception. ReportGroup organizes saved definitions and does not add another classification filter. Search applies to the existing Category/Project/Correspondent checkbox trees without changing their checkbox selections. Q-17 is closed.
- Updated active hierarchy counts, initial content/capability scenarios, report/group/favorite rules, report UI, functional requirements and trace links. Historical clarification entries and approved 0.32 provenance are preserved.
- Affected IDs: BR-004/006/007/008/028/044; BC-001/003/007/008/009; FR-001/003/007/008/009; Q-17. TRD requires later alignment for ReportGroup, report group/favorite persistence, initial sixth root and report/filter UI. No TRD or implementation change in this turn.
- BRD 0.152 becomes Draft 0.153; no full-document approval is inferred.

### 2026-10-05 — Report header layout and full checkbox-filter trees; row layout pending

- Question 1: "Group rows: Show Name and favorite star. Leave Grouping, From and To blank. Report rows show their values and favorite star. Agree?"
- Answer requiring explanation, not acceptance: "--1. I dont' understand"
- Question 2: "Report editor: Header order: Name | Group picker | Favorite checkbox. Dates, grouping and classification filters appear below. Agree?"
- Accepted header-layout answer and terminology question: "--2. Agree. What does it mean classification filters"
- Question 3: "Checkbox filter trees: Always show the full Category/Project/Correspondent tree; omit the Favorites-only toggle in these filter popups. Agree?"
- Accepted answer 3: "--3.agree"
- Source: requesting user, this conversation. Recorded the editor header order and full report checkbox-filter trees without Favorites only. Named Category/Project/Correspondent filters explicitly in the editor layout; these are the already confirmed BR-023 filters. Scoped shared favorite-toggle rules to catalog tree pickers so they do not contradict the report checkbox-filter exception. ReportGroup row cells remain pending explanation in the same batch.
- Affected IDs: BR-023/028/044; BC-007/008; FR-007/008 and Reports — main screen/Selection controls. TRD report header/filter UI requires later alignment; no TRD or implementation change in this turn.
- BRD 0.153 becomes Draft 0.154; no full-document approval is inferred.

### 2026-10-05 — ReportGroup and report row layout confirmed

- Clarifying explanation: a ReportGroup organizes saved reports and has no calculation grouping or report date range. An example showed an Expenses group with blank Grouping/From/To cells and a nested Monthly expenses report with Category grouping and October dates, both with favorite stars.
- Exact question: "Agree with this row layout?"
- Accepted answer: "agree"
- Source: requesting user, this conversation. Confirmed the group/report row layout and removed its active unresolved wording. The example dates do not replace the existing regional date-format requirement. The Reports discussion batch is complete; the next UI discussion concerns Synchronization.
- Affected IDs: BR-006/028/044; BC-008; FR-008 and Reports — main screen. TRD report tree UI requires later alignment; no TRD or implementation change in this turn.
- BRD 0.154 becomes Draft 0.155; no full-document approval is inferred.

### 2026-10-07 — Empty exports, zero totals and report row ordering

- User accepted all three proposals: empty results remain exportable as headers only; include groups with matching transactions even when totals cancel to zero, excluding groups with no matches; date groups chronological and classification groups in catalog tree order, with CSV retaining displayed order.
- Affects BR-023/026/027/028 and UC-007-01. BRD 0.200 becomes Draft 0.201. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Report currency order, Unassigned and full paths

- User accepted currency catalog order and Unassigned first when matching data exists, then accepted full classification paths after clarification that these appear in report result grouping labels and CSV, not catalog trees or editors.
- Affects BR-026/027/028 and UC-007-01. BRD 0.201 becomes Draft 0.202. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Report sections, totals and negative amount presentation

- User accepted currency headings followed by rows with no expand/collapse, bold currency subtotals after sections and grand total at the bottom under existing calculation rules, and minus signs for negative amounts rather than parentheses.
- Affects BR-026/027/028 and UC-007-01. BRD 0.202 becomes Draft 0.203. No full-document approval or implementation completion is inferred.

### 2026-11-16 — Reporting review: responsibilities and current classifications

- The user reconfirmed Reporting review items 1–3 in this conversation; this confirms these rules only, not approval of the complete BRD or Reporting module.
- Account balance calculation remains owned by Business. Reporting calculates configurable filtered and grouped totals.
- Saved group selections resolve membership against the current hierarchy at each Run, subject to saved explicit inclusion/exclusion overrides. New members inherit selection; moved-out members no longer match through their former group. This reconfirms BR-025.
- Reports for historical periods use current Account classifications. Reclassifying an Account can change earlier-period report attribution without changing its transactions. Historical Account classification tracking is not required by this rule. This reconfirms BR-010.

### 2026-11-16 — Reporting review: net totals, defaults and proposed rate headers

- The user reconfirmed review item 4: signed net totals only, without separate positive/negative total columns (BR-027).
- The user reconfirmed review item 5: new reports default to Category grouping with Currency grouping disabled (BR-026). This does not filter currencies.
- For review item 6, the user requested a rate in each currency/period header. With date grouping, show the rate at the end of each period; the supplied example is USD transactions grouped by month, with a September 2025 header showing rate 40.0025. Without date grouping, show the rate on the date of the last transaction, with an example USD header showing rate 40.2034.
- Pending clarification: rate source and fallback, calendar-period end versus a report-range cutoff for partial periods, scope of the last transaction, and whether this rate is informational or changes base-total calculation. Do not infer replacement of BR-027 or the existing rounded-entry BaseAmount calculation from this proposal.

### 2026-11-16 — Reporting informational rate clarification

- The user clarified that the displayed rate comes from Currency rates and is informational only. Report base totals remain sums of rounded entry BaseAmounts calculated using each entry's saved Rate; the header rate does not revalue totals.
- For date grouping, use the date of the last matching transaction in the corresponding currency/period group, whether the period is complete or partial. This supersedes the period-end date proposal above. Without date grouping, use the last matching transaction date for that currency in the report.
- Apply the existing Currency rates lookup rule: latest rate on or before that device-local date, with initial-rate fallback. No lookup as of today or after the last matching transaction date is introduced.
- Review item 6 is resolved at the business-rule level; existing own/base columns and currency subtotal/grand-total rules remain unchanged. Exact header presentation across grouping modes remains to be specified.

### 2026-11-16 — Reporting review: rounded totals, zero groups and drill-through

- The user confirmed review item 7 after discussing rounding at the end: report base totals sum individually rounded entry BaseAmounts, preserving consistency with Business accounting calculations. Do not recalculate totals by summing unrounded Amount × Rate products and rounding only the final sum.
- The user confirmed review item 8: show groups with matching entries even when their net total is zero; omit groups without matching entries.
- The user confirmed review item 9: report results do not provide drill-through to constituent transactions in this version.
- These confirmations concern the listed rules only and do not approve the complete BRD or Reporting module.

### 2026-11-16 — Reporting review: Run and filter summaries

- The user confirmed review item 10: Run from the saved-report list opens the date-range dialog; running saves only the selected dates, preserving other report settings. Cancel preserves the previously saved dates.
- The user confirmed review item 11: a new report must be saved before running; the editor provides Save/Cancel without Run. Existing filter changes must likewise be saved before running from the list.
- For review item 12, the user replaced the proposed editor tree summaries with read-only multiline textboxes, one for each classification filter. Keep the full checkbox trees in separate selection popups.
- Each summary line contains the immediate parent group name, without ancestor paths, and its currently selected direct elements in parentheses, separated by `|`, for example `Groceries (Bread | Milk)`. Include effective selections inherited from selected groups. Omit groups without selected direct elements; selected elements in subgroups appear under their own immediate parent groups. Show selected Unassigned separately.
- Recalculate summaries from saved selection rules and the current hierarchy whenever the report editor opens. Reflect current membership and names while respecting explicit overrides; opening the editor must not rewrite saved selection rules. Reflect current editor selections when a filter picker is accepted, without persisting them before editor Save.
- The textboxes summarize effective selected elements; they do not replace or alter the saved group inheritance and explicit-selection rules. The user accepted this explanation and requested continuation.

### 2026-11-16 — Reporting names without ancestor paths

- The user rejected full classification paths because they would be unreadable. Use names without ancestor paths in report results, CSV and editor filter summaries. This supersedes the full-path presentation decision dated 2026-10-07 and the earlier path-based summary examples.
- The user suggested a future Admin validator that displays duplicate names. Record this as a deferred idea; its scope and behavior are not yet specified, and it does not impose global name uniqueness or block Reporting.
- The proposed rename-versus-selection-save rule in review item 15 remains unanswered; this naming clarification does not approve it.

### 2026-11-16 — Cleanup on every report editor Save

- The user resolved review item 15: every report editor Save recalculates all filter selections and performs cleanup, even if the user changed only the report name. Remove missing group/element identities and redundant explicit overrides using the current hierarchy and editor selection state. Preserve group-based inheritance rather than flattening selections into a snapshot of elements.
- This replaces the proposal to preserve selection serialization on rename or to rebuild only changed filters. Opening the editor and Cancel do not persist cleanup; Run remains a date-only update and does not clean selections.
- Once a missing identity has been removed by cleanup, its former explicit choice cannot be restored if it later returns. BR-025 and the capability descriptions above now reflect this boundary.
- The user explicitly accepted removal of redundant overrides after the Milk/Food example: an individually selected element moved under an included group loses its redundant explicit inclusion on Save and subsequently follows that group's inheritance. If later moved outside that group, it is not kept selected by the removed override. The analogous rule applies to redundant explicit exclusions.

### 2026-11-16 — Reporting order and informational rate export

- The user confirmed review item 16: classification result rows follow their catalog tree order, currencies follow Currency catalog order, date groups are chronological, and matching Unassigned appears first. CSV preserves result order. Display names without ancestor paths.
- The user confirmed review item 17: show informational rates only when Currency grouping is enabled. With Currency grouping disabled, do not add rate headers or a separate rates table.
- The user confirmed review item 18: CSV must include the informational rates shown in the corresponding result headers, preserving their currency and applicable period association. They remain informational and do not affect calculated totals.

### 2026-11-16 — Period rate presentation and empty selected groups

- The user confirmed review item 19: within each Currency section, each date group has its own period/rate header followed by its Amount and BaseAmount results; the currency subtotal follows the period groups. Determine each informational rate using the last matching transaction date in that currency/date group.
- The user rejected review item 20's proposed As of field. Do not display an additional rate-reference date beside the informational rate. The underlying rate lookup date remains unchanged.
- The user confirmed review item 21: preserve selection of an existing empty group during editor Save cleanup. It is a valid inheritance rule for future members, not an obsolete selection. Omit its summary textbox row while it has no selected direct elements; retain its checked state in the filter picker. Missing groups and redundant overrides remain subject to the agreed cleanup rules.

### 2026-11-16 — Classification rows, subtotal rates and CSV context

- The user confirmed review item 22: classification grouping produces element rows only, without classification group rows or group subtotals. Groups remain selection containers; the existing matching Unassigned row and currency/grand totals remain applicable.
- The user confirmed review item 23: do not show informational rates beside currency subtotals or grand totals. Period-specific informational rates are not common calculation rates for those totals.
- For review item 24, include metadata at the beginning of CSV in this exact order: Report, Grouping, From, To. The user added Grouping to the proposed context, giving `Grouping: Category` as an example, and subsequently placed it second, before From/To. Describe both levels when Currency grouping is enabled, for example `Grouping: Currency → Category` or `Grouping: Currency → Month`.
- Empty CSV exports retain this metadata and column headers without data rows. This supersedes the earlier headers-only wording with respect to metadata; No matching data and warnings remain UI messages rather than CSV data rows.

### 2026-11-16 — Empty filters, deferred CSV selections and open dates

- The user confirmed review item 25: allow report editor Save when any classification filter has no selections. Running such a report still produces an empty result and the agreed warning identifying the empty filter; empty selections do not block Save.
- The user deferred review item 26: do not include classification filter summaries in CSV for now. This may be reconsidered later; report context remains Report, Grouping, From and To, followed by the agreed result content.
- The user confirmed review item 27: blank From means no lower date bound, and blank To means no upper date bound. They represent the minimum/maximum extent of the applicable data, not today's date or an automatically persisted replacement date. Show `No lower bound` and `No upper bound` respectively in result headers and CSV metadata; editor date fields remain optional.

### 2026-11-17 — Classification-first period tables

Source: the user's explanation in this conversation and `../sources/Reports/Examples.xlsx` (Sheet1). This records the requested redesign, not approval of the complete BRD. The workbook is an example, not authority for unspecified edge cases.

- First-level grouping is Category, Correspondent or Project. Produce a separate table for each included classification element, followed by a combined All Categories, All Correspondents or All Projects table. After the combined table, show a Rates table with currency rates at period end.
- Preserve the existing account selection rules: OR within each classification filter, AND between Category, Correspondent and Project filters. Process only entries belonging to matching accounts. Preserve existing transaction date-range and accounting-status inclusion rules. Selecting all Correspondents and Projects while filtering Categories is a common usage pattern, not a change to saved-selection defaults.
- Period rows use Week, Month or Year grouping. No explicit period grouping means Day aggregation, combining all matching entries on the same device-local day. Day mode has one date column (user label: Data); other modes have Start and Finish. Existing device-local calendar conventions remain applicable unless explicitly revised.
- Determine one report-wide currency subset from all matching Accounts, even those without in-range entries, and use the same currency columns in every classification and combined table. Always include the base currency. Populate each currency cell with the signed sum of matching entry Amounts for that classification and period. Use zero when no matching entries contribute to a currency cell.
- Turnover is in base currency: convert each period's aggregated currency amount using the currency rate at calendar period end, then sum the converted amounts. A partial September report ending September 15 still uses the September 30 rate while including entries only through September 15. This replaces summing historical rounded entry BaseAmounts for Reporting only; Business transaction validation and balance calculations are unchanged. Rounding boundaries and missing-date rate lookup require clarification.
- The first Before sums one last eligible entry's CumulativeAmount per matching Account strictly before the report From boundary, with zero for an Account without a predecessor. Convert each non-base amount using the rate on the device-local day before From and aggregate within its classification. With no lower bound, Before is zero. Use the same report boundary even when a classification's first displayed period is later because earlier periods had no movement; do not use a single transaction as the predecessor for all Accounts.
- For each row, After = Before + Turnover. Each subsequent displayed row's Before equals the previous displayed row's After. These are carried report values, not an independently revalued closing balance at every period-end rate.
- Omit a classification's period row when it has no matching movement in that period. The supplied example omits August for Category 1 and November for Category 2. Preserve the existing distinction between no matching entries and entries whose signed net sum is zero unless the user explicitly changes it.
- Each table's Total contains only three values: Turnover = sum of period Turnovers; Before = first displayed row's Before; After = last displayed row's After. The combined table aggregates the classifications by period as illustrated in the workbook; its treatment of classifications with opening balances but no in-range entries remains unresolved.
- Currency sections and informational-only per-period header rates from the earlier model are superseded. Rates now participate in report Turnover calculation and are shown in a separate final table. Final result/CSV layout must follow the clarified redesign rather than the earlier flat-row presentation.

Open questions for this redesign:

1. Define presentation and combined-table treatment of classifications with opening balances but no in-range entries. The opening calculation boundary and predecessor selection are resolved above.
2. Confirm missing-date rate fallback and the rounding boundary for currency conversions and combined totals. Calendar period end is confirmed even for partial periods.
3. Currency subset is resolved: include every matching Account's currency plus the mandatory base currency, retaining zero currency cells where no in-range entries exist.
4. Define exact combined-table inclusion, rates-table rows (including opening conversion rates), labels, ordering and CSV representation after core calculations are settled. Earlier review proposals 28–30 were not approved and do not constrain this redesign.

### 2026-11-17 — Opening boundary, calendar-end rates and currency subset confirmed

- The user accepted the proposed per-Account opening lookup before From, zero for absent predecessors, conversion at From minus one day, and zero opening when From is absent. A later first displayed period indicates no movement in the omitted earlier periods, not a shifted opening boundary.
- The user explicitly chose September 30 as the rate date for a September period even when the report range ends September 15: always use the calendar period's last day.
- The user chose to retain currency columns with zero amounts when matching Accounts use that currency but have no entries in the report range. Currency membership therefore follows matching Accounts, not only matching in-range entries.

### 2026-11-17 — Rate fallback confirmed; rounding discussion paused

- The user confirmed clarification item 4: use the latest available Currency rate on or before the target period-end date, with the existing initial-rate fallback. For example, a monthly report run on November 17 has no November 30 rate yet and uses the latest available rate (November 17 in the user's example). Apply the same lookup rule to the opening conversion date. Later available rates can change recalculated report values without changing the selected transaction entries.
- Clarification item 5 remains open: the user will revise the Excel example and consider rounding and combined-table calculation. The proposal to round each classification/period currency conversion and sum classification Turnovers into the combined table is not approved.
- Clarification item 6 remains unanswered: showing a Total-only table for a classification with an opening balance but no in-range entries, and its combined-table contribution, are proposals only.
- The user requested pausing the discussion until the next day. Await the revised Excel and further direction; no new report calculation or presentation decisions are inferred.

### 2026-11-18 — Balance report model under clarification

- Sources: the user's explanation in this conversation and the updated `../sources/Reports/Examples.xlsx`, sheets Example and Balances. The user distinguishes Turnover calculated from historical entry BaseAmounts from Balance valued using currency balances and rates at the reporting date. The two report types and their detailed contracts remain under discussion; the previous carried base Before/After formula is not an independent date-valued Balance calculation.
- Balance layout: one table per selected classification element, a date column (user label: Data), report-wide currency columns and All (Base). Include an opening balance row and a row at each reporting period end, followed by the combined All Categories/Correspondents/Projects table and a final Rates table. The example includes rates for the opening date as well as period ends.
- For each reporting date, obtain each matching Account's preceding cumulative balance independently, including history before the report range. An Account without an eligible predecessor contributes zero. Sum account balances by currency and classification; multiply currency totals by rates applicable at the reporting date and sum into All (Base). Opening balances use the boundary before the first selected period. Preserve matching-account filters and existing Confirmed/non-deleted accounting inclusion.
- The example retains period rows without movement: their currency balances carry forward while All (Base) can change with rates. Do not apply the former Turnover no-movement-row omission rule to this example without clarification.
- Balance rounding and combined All (Base) aggregation were resolved on November 19 as recorded below. The Example sheet demonstrates USD opening 70, movement 147 and closing 217; historical base movement is 6151 UAH, opening valuation 2800 UAH and closing valuation 9331 UAH, leaving a 380 UAH valuation difference. This difference does not authorize automatic accounting entries.
- Confirmed by the user: take exactly the last eligible entry for each Account, including the last occurrence when an Account appears multiple times in a transaction. Use the established accounting order. Use the exclusive next device-local midnight boundary for an inclusive balance date, converted to UTC; do not use a strict 23:59:59 cutoff. Balance historical lookup must not be restricted to in-range entries.
- Confirmed partial-period boundaries: preserve the selected From/To range without expanding it to full calendar periods. For monthly balances from July 15, 2026 through December 15, 2026, the opening balance and its rate date are July 14; intermediate rows use calendar month ends; the final balance and its rate date are December 15. Apply the existing latest-rate-on-or-before-date lookup with initial-rate fallback. This supersedes the November 17 calendar-period-end rate rule for Balance reporting's partial final period.
- Confirmed date labels: period rows show only the actual balance date, not month names, week labels or year labels. This applies to Week, Month and Year grouping; for a partial final period, display the selected To date. Without period grouping, show a balance row for every day in the selected range. For the monthly July 15–December 15 example, period-row dates are July 31, August 31, September 30, October 31, November 30 and December 15. The separate opening balance row remains applicable.

### 2026-11-18 — Turnover report calculation and supporting balances

- Source: the user's explanation in this conversation and `../sources/Reports/Examples.xlsx`, sheet Turnovers0. This supersedes the November 17 period-end currency conversion formula for Turnover reporting.
- Retain classification-first tables and matching-account filters. Within each classification/period, sum matching eligible entry Amounts separately by currency. All (Base) is the sum of those entries' historical rounded BaseAmounts across all currencies. Do not convert currency totals using current or period-end Currency rates. No Rates table is required for this report.
- Show an Opening Balance row in original currencies only. Use the same per-Account last eligible entry CumulativeAmount lookup before From as in Balance reporting, including the last occurrence of a repeated Account within a transaction; sum account balances by currency. Leave All (Base) blank for this row, not zero.
- Show Total Turnover for the entire selected range, summing period movements for each currency and All (Base). Opening and closing balances are supporting context, not movements, and must not contribute to Total Turnover.
- Show a final Closing Balance row in original currencies only, using the same balance lookup at the selected end boundary. The example calculates these balances as Opening Balance + Total Turnover in each currency; this is the expected reconciliation for the same accounts and boundaries. Leave All (Base) blank for this row.
- Follow classification tables with a combined All Categories/Correspondents/Projects table, summing corresponding currency balances and period movements. All (Base) sums corresponding historical base movements; its opening/closing cells remain blank.
- Use two period columns, Start and End, for Week/Month/Year grouping. Clip displayed boundaries to the actual From/To filter for partial periods. Daily mode uses a single Date column.
- Provide a Hide empty periods checkbox for Turnover reports. When disabled, show all periods as in Turnovers0; when enabled, omit periods without matching eligible entries within each classification as in Turnovers2. Preserve the distinction between an empty period and entries whose signed net sum is zero. Default the checkbox to off and save its value in the report definition.

### 2026-11-18 — Optional empty-period hiding and large-report warning

- The user confirmed two Turnover presentation variants controlled by Hide empty periods. The Turnovers2 example retains opening/closing balances and totals while omitting empty period rows.
- Introduce ReportMaxPeriods = 60 initially as a warning threshold, not a hard limit. For reports exceeding the threshold, explain that the report may be large and allow the user to proceed or decline. Hide empty periods may reduce the output but does not change this warning calculation.
- The user specified a simple approximate calculation: (end date - start date) / days per selected period. Do not inspect matching entries, count generated rows, multiply by classification count or account for Hide empty periods. This supersedes the earlier post-hiding count proposal. Apply the same threshold to Balance reports, without Hide empty periods: retain balance periods even without movement. Fixed day divisors for Month/Year and resolving unbounded From/To for this estimate remain technical details to settle; the approximation must not replace actual calendar grouping.
- Confirmed partial-period labels: Start/End show actual clipped boundaries, for example July 15–31 and December 1–15 for a July 15–December 15 monthly range. Daily mode has one date column, not duplicated Start/End dates.

### 2026-11-19 — Balance rounding, default end date and classifications without movement

- The user approved Balance rounding: for each classification/date, sum Account balances by currency, convert each currency total using the applicable Rate, round each converted total to AmountPrecision using the existing midpoint-to-even rule, then sum these rounded amounts into All (Base). The combined table's All (Base) sums the already-calculated classification All (Base) values rather than reconverting combined currency totals. Apply the same calculation to the opening valuation. Turnover continues to sum historical rounded entry BaseAmounts.
- The user chose today in the device-local timezone as the effective end date when To is blank. This supplies a finite report boundary for period generation and the large-report warning; it is not the last matching transaction date. It supersedes the earlier unlimited upper-bound execution rule. Blank From and no-matching-history behavior were subsequently confirmed below.
- The user approved showing classifications with an opening balance but no in-range entries: Balance shows all requested period rows and their date-specific valuations; Turnover with Hide empty periods off shows zero period movements plus opening/closing balances; Turnover with hiding on retains Opening Balance, zero Total Turnover and Closing Balance without period rows. Include these balances in the combined table. This supersedes earlier omission rules where they would lose such balances.

### 2026-11-19 — Effective dates and report editor selectors

- The user approved resolving blank From to the device-local date of the first Confirmed, non-deleted transaction containing entries for matching Accounts. Use one common effective start date across all report tables; the opening balance is zero. If no such matching entries exist anywhere in the eligible history, display No matching data without generating periods. This does not remove classifications with historical balances but no movement inside an explicitly selected range.
- The user approved editor selectors: Report type = Turnover or Balance; Group by = Category, Correspondent or Project; Period = Day, Week, Month or Year. Explicit Day replaces the earlier no-period-grouping option. Hide empty periods is available only for Turnover.
- New report defaults are Turnover, Category and Month. Existing confirmed defaults for other fields remain applicable; the former Currency-first grouping control and single classification-or-date grouping combo are superseded.
- Results and CSV display the effective concrete From/To dates used for calculation, including dates resolved from blank saved boundaries. Preserve blank values in the saved definition so each subsequent Run resolves them again. Do not persist resolved dates merely because they were used in calculation. This supersedes No lower bound / No upper bound display wording for generated results and CSV metadata.

### 2026-11-19 — Warning divisors, empty classifications and Rates table

- The user approved approximate warning divisors: Day = 1, Week = 7, Month = 30, Year = 365. Compare (effective End - effective Start).Days / divisor to ReportMaxPeriods = 60; warn only when the quotient is greater than 60. This is an approximate warning calculation, not calendar grouping, and ignores classification count and Hide empty periods.
- The user approved omitting a classification table when matching Accounts have no historical entries, or all opening currency balances are zero and there are no matching entries in the selected range. Evaluate balances in their original currencies, not by a possibly cancelling All (Base) valuation. Keep the table when matching entries exist in the range, even if their net total is zero. Previously confirmed retention of classifications with nonzero opening balances remains applicable.
- The user approved the Balance Rates table: Date first, followed by non-base currencies in report column order; rows cover the opening valuation date and every balance date. Omit the base currency column because its rate is always 1. Omit the entire Rates table when the report currency subset contains only the base currency.

### 2026-11-19 — Minimal report headers and Run boundary behavior

- The user's explicit corrected results/CSV header contains these fields in order: Type, Grouping, Period, From, To, Hide empty periods. Remove only the Report name line. From/To display the effective concrete calculation dates; Hide empty periods applies only to Turnover. The earlier assistant interpretation that only Period should remain was incorrect and is superseded by this correction.
- The user approved showing the large-report confirmation before saving selected dates or performing report calculation. If the user declines, keep the date-range popup open and leave saved dates unchanged; the user may adjust the range or Cancel.
- The user approved No matching data without period generation or a large-report warning when an automatically resolved From is later than To, for example first matching history on August 10 with To July 31. An explicitly entered From later than To remains a validation error that disables Run.

### 2026-11-19 — Empty output and date-only Run reconfirmed

- The user approved No matching data when no classification tables remain after filtering and applicable omission rules. Do not emit an empty combined classification table or a Rates table. Empty CSV contains the applicable report metadata (Type, Grouping, Period, From, To and, for Turnover, Hide empty periods) and column headers, without data rows or a No matching data row. If no matching history exists and saved From is blank, display an em dash (—) for From in results and an empty From field in CSV; do not invent a date. To still shows the effective end date. The results display No matching data.
- The user rejected changing Period in the Run popup: changing Day/Week/Month/Year is report editing. Run allows only the date filter to change and persists only those date fields. Keep Period and Hide empty periods in the editor, not the Run popup. Cancel preserves saved settings. The proposal to extend Run with non-date parameters is superseded.
- The user confirmed the label Opening Balance without an additional date. The effective From is already shown in the report header; the opening lookup and valuation date remain the day before effective From. This replaces the earlier proposal to append the opening date to the label.

### 2026-11-19 — Default CSV filename

- The user selected the default filename pattern `{Type}_{Grouping}_{Period}_{yyyy-MM-dd_HH-mm-ss}.csv`, using device-local export date/time. Example: `Turnover_Category_Month_2026-11-19_14-30-00.csv`. Do not derive the default filename from the saved report Name. The standard Save dialog still allows changing filename and destination.

### 2026-11-19 — CSV blocks, results scrolling and report-type changes

- The user approved CSV layout matching the workbook's table sequence: report metadata, classification tables, combined All Categories/Correspondents/Projects table, then Rates for Balance where applicable. Each table has its own title and column headers; separate tables with an empty row. Previously confirmed empty-result and base-currency-only Rates omissions remain applicable.
- The user approved displaying all result tables sequentially from top to bottom, without tabs or expand/collapse controls. Use a shared vertical scroll and horizontal scrolling when currency columns do not fit.
- The user approved preserving filters, classification grouping, period and dates when changing report Type in the editor. Hide and ignore Hide empty periods for Balance while retaining its value so switching back to Turnover restores the prior choice. Existing editor Save/Cancel persistence rules apply.
