# Setup / Databases business decisions

Review date 2026-12-29. Scope limited to this conversation and repository revision e34dcde.
Source: [BRD](../../BRD.md), Document Control and Approval. ROLE-002 approved 0.262 on 2026-12-24
for Setup, Databases and related synchronization and cleanup. The 0.263 amendment is a draft.
This review neither approves a new version nor changes the requirements.

## Covered decisions

| Area | BRD evidence | Expected user outcome |
| --- | --- | --- |
| Startup and accounts | BR-001/002/005, BC-002 | Reopen the last usable Local or offer selection. Standalone work is offline. Show saved accounts first and require explicit selection for an unlinked operation. |
| Navigation | Lines 503–514, FR-002 | Databases replaces Synchronization. Show names and accounts, Open, Sync now, results and Master actions. |
| Publication | BC-002 lines 844–849, Q-31 through Q-35 | Edit before installation without outgoing batches. The server issues the key. Equal edit time reuses Created, later edits replace it, stale attempts cannot overwrite it. Only the originator can activate it. Three days of inactivity makes Created eligible for cleanup on listing or creation. |
| Attach | BR-001, lines 419 and 506 | List Created and Active. Open a matching copy. Only an unmatched Active Master can receive a new attachment. After interrupted installation, a new attempt may leave an abandoned registration. |
| Disconnect and delete | BC-002 lines 830–835 | Confirm unsent edits, preserve local data and identity, send at most one notice. The Owner can delete from another device. A timeout alone preserves the link. |
| Replay and recovery | BR-034/035/038–040, lines 507–514 | Editing resumes after the attempt. Send retained and new batches, install a verified snapshot, show revision and acknowledge. No separate recovery action. |
| Retention | BR-032/041/045, Q-22 | Warn at registration. Exactly 90 days remains valid. An expired caller is rejected before applying edits and disconnects locally. Clean deletion markers and snapshots even on no-change synchronization. |

## Findings

| ID | Severity | Evidence and scope | Expected, observed and disposition |
| --- | --- | --- | --- |
| BRD-F-001 | Important | BR-001 line 269, BC-002 lines 830 and 833 | Local ownership must identify the external account. The text calls this OwnerId, the name of the internal registry FK. Use “linked account” in business wording and map it to OwnerKey in TRD. Preserve the SQL OwnerId FK. |
| BRD-F-002 | Minor | Document Control lines 7–9, BR-001, line 419 | Record the later interrupted-Attach decision in revision history. The behavior appears in the body but the amendment summary only names synchronization retry, offline use and revision display. |

Treat the earlier no-expiry discussion at line 1243 and the October synchronization discovery as history.
BR-041 governs registration retirement. A Local and its bookkeeping edits do not expire.
The warning for offline Disconnect concerns unsent work. Do not infer a new warning for every offline open.

Verdict for this review: Fail. Two findings, one Important and one Minor. No new business decision is needed
to identify the current behavior. Formal approval of changes after 0.262 is separate.
