# Technical Requirements Document: DoubleEntryHomeBookkeeping

## Setup Databases handoff

**TRD 0.322, 2027-01-01, Draft.** The requesting user approved [BRD 0.262](BRD.md#approval) on 2026-12-24 for Setup / Databases and related synchronization and cleanup. The retry changes in 0.263 and Attach clarification in 0.264 remain drafts. [BRD 0.268](BRD.md#initial-creation-from-a-standalone-local) includes recovery after expiry or Disconnect and retries for incomplete cleanup. [BRD 0.269](BRD.md#approval) updates diagnostic log cleanup. Architecture and contract review remain open.

### Where to resume

**Start with [TD-002](#td-002---consolidate-application-assets-under-assets).** Verify the WinUI installation layout and preservation of user settings. The seven migration steps are complete at backend commit `605741d`. WinUI still uses an in-process Master. The remaining work covers verification, review and remote client access.

| Boundary | Implemented at this revision | Remaining verification or work |
| --- | --- | --- |
| Contracts and persistence | The new POCOs, interfaces, SQLite v5 and Azure SQL scripts, DAL and business services are in place. Legacy Setup implementations and contracts were removed. The [exchange types](../../backend/Exchange.Models/Setups) and [client types](../../backend/Synchronization.Contracts/Services/LocalSetups) have moved out of the temporary Databases namespaces. | Review the implemented contracts against the approved scope and track draft amendments separately. |
| Windows | [BusinessHost](../../backend/Dehb.WinUi/Hosting/BusinessHost.cs) registers both Master services, the Databases flow and [LocalMasterAdapter](../../backend/Synchronization.Impl/Adapters/LocalMasterAdapter.cs). [LocalMasterOwnerContext](../../backend/Dehb.WinUi/Hosting/LocalMasterOwnerContext.cs) checks the selected account. Master calls run in process with a local SQLite registry. | Exercise the [Databases UI](../../backend/Dehb.WinUi/MainWindow.Databases.cs) in a published installation. WinUI has no remote IMasterAdapter yet. |
| Local API | [Dehb.WebApi](../../backend/Dehb.WebApi/WebApiDiConfiguration.cs) exposes the services for local Postman testing with a test Owner context and local storage. | Keep these results separate from authenticated Azure tests. |
| Azure | [Master.Azure](../../backend/Master.Azure/Program.cs) uses worker authentication. [AzureMasterDiConfiguration](../../backend/Master.Azure/AzureMasterDiConfiguration.cs) registers both Master services, Azure SQL and Blob Storage. [MasterFunctions](../../backend/Master.Azure/Functions/MasterFunctions.cs) exposes five administration and three synchronization operations. | Verify the deployed paths with the remote client, real identities and both stores. Earlier sign-in and storage smoke tests cover only those individual paths. |

**Verification at backend commit `605741d` on 2027-01-01.** The full solution built with zero errors and four existing analyzer warnings. All 3,463 tests selected by `TestCategory=Local` passed across 12 projects, with none skipped. [DatabasesTests](../../backend/UnitTests.EntityFramework.SqLite/Synchronization/DatabasesTests.cs) exercises publication, replay, concurrent edits and Owner locking. [SetupWorkflowTests](../../backend/UnitTests.EntityFramework.SqLite/Synchronization/SetupWorkflowTests.cs) covers schema validation before registration. [AzureMasterFunctionsTests](../../backend/UnitTests.Master/AzureMasterFunctionsTests.cs) covers host composition and function behavior locally. Manual WinUI acceptance and end-to-end cloud operation remain unverified.

**Verification for 0.317.** All 3,471 tests selected by `TestCategory=Local` passed across 12 test projects after reruns. An earlier run encountered a file sharing error in `NewDeletedCurrencyAndAllRatesPassThroughMasterAsOneBatch`. The cancellation assertion in `ConcurrentScopes_CancelledWaitDoesNotCancelSharedRead` failed once. Each passed on a full rerun of its project. The SQLite registry update preserved rows, indexes and foreign keys in an in-memory copy of the previous schema. The Azure SQL update and manual WinUI flows were not exercised.

**WinUI verification for 0.318.** Two automated UI checks used an isolated x64 Debug build and copies of the test database. With one file locked at startup, the other Local stayed visible. The panel identified the file, explained the restrictions and disabled Create Local and Browse Masters. After the lock was released, Retry restored both Locals and both commands. With the lock acquired after opening Create Local, the dialog identified the Local by name and file, retained the entered name and allowed another attempt.

**Expiry verification for 0.320.** In an isolated loopback Web API test, two Created Masters were past the cutoff. ListMasters purged the accessible database, left the locked one Expired and returned an empty list. After the lock was released, the next listing deleted the remaining database and recorded Purged. A third listing left both records Purged. The SQLite registry script preserved rows, indexes and foreign keys in copies of the three-state and four-state schemas. Live Azure SQL and Blob Storage were outside this test.

### Recommended next steps

1. **Verify TD-002.** Compare clean build and publish outputs with the [installation inventory](#boundaries-and-ownership). Launch the published app with fresh settings. Change the selected Local and appearance, then repeat build and publish into the respective existing test directories. Check that the edits and user databases survive. Record evidence before closing the item.
2. **Review Setup and synchronization against the BRD.** Match the [business review priorities](BRD.md#setup-review-priorities) to the [use cases](#databases-actions-and-manual-review-scenarios) and tests. Review [Reset](../../backend/DataAccess.EntityFramework.SqLite/Commands/ResetSynchronizationCommand.cs) for Local detach versus Master preparation. The command still serves both roles. No split has been decided. Check capture timing in OP-083, interrupted Attach, lost acknowledgements, batch replay, registration expiry, cleanup and one [lock per Owner](#one-exclusive-lock-per-owner) across different Masters. Record any uncovered cases and distinguish them from confirmed defects.
3. **Run WinUI end to end using the in-process adapter.** Exercise UC-001-04, UC-002-04 through UC-002-08, UC-009-06 and UC-010-04. Include restart, cancellation and offline edits. Record expected and observed outcomes separately, including any scenario that requires a controlled clock or fault injection and could only be exercised in tests.
4. **Implement and verify the remote [IMasterAdapter](../../backend/Synchronization.Contracts/Adapters/IMasterAdapter.cs).** Map the client calls to the existing Functions and resolve how CheckAuthorization uses the selected account. Preserve the local test path. Check sign-in recovery, cross-Owner isolation, cancellation and retry against a deployed test environment with Azure SQL and Blob Storage. Track deployment and remote test results separately.

The [December review](checklists/setup-databases/traceability.md) refers to `e34dcde`. The host registrations behind TRACE-F-001 have changed. Recheck that finding against the current hosts during step 2. BRD-F-001/002 and TRD-F-001 through TRD-F-005 have documented revisions. This handoff leaves the original review record intact. Billing, quotas and subscription policy remain separate discussions.

### Boundaries and ownership

| Component | State it owns | Responsibility |
| --- | --- | --- |
| Windows Databases panel | Current selection and progress | Replace Synchronization at the same left-navigation position. Show every other openable Local, its name and linked account when available. Open requires an explicit selection. Show the selected Owner's Created and Active Masters, their states and links to Locals on this installation. Show the installed snapshot revision. Keep the existing Sync now, progress, cancellation and Latest result behavior. |
| Local Setup (SVC-001) | Installed Locals in `Databases/` and the last-opened Local setting | Discover usable Local databases by their stable key. Create or open a standalone Local offline. Resolve a cloud selection against the pair (OwnerKey, MasterDatasetKey) before registering a new copy. Record the selected key after a successful open. |
| Local bookkeeping and synchronization (SVC-010) | LocalDatasetKey, optional OwnerKey / MasterDatasetKey, bookkeeping edits, installed revision, pending batches | Advance LastLocalEdit in the same transaction as a bookkeeping edit or a transition to standalone. Prepare and validate downloaded candidates, preserve local identity and make the new link durable on installation. Track outgoing JSON changes from that point. A standalone database stores accepted bookkeeping edits directly. Selections in Databases cannot change a Local's registered Owner. |
| Master (administrative registry) | Owner, MasterDatasetKey, OriginatorKey, lifecycle state, source edit time and originator contact | Derive OwnerKey from the validated account. Create or find its Owner entry, generate Master keys, guard concurrent lifecycle transitions and list Masters for that Owner. Find unfinished creations by OwnerKey and OriginatorKey without opening Master databases. The chosen administrative store must support conditional writes across service instances. Exclude expired records from the account's Master count. |
| Master (bookkeeping data and storage) | Master bookkeeping data, LocalRegistration, revision receipts, immutable published snapshots and in-progress transfers | Initialize from the submitted Local, create the originator registration, register later attachments, publish and serve complete revisions, accept acknowledgements and run cleanup per Master. Release obsolete snapshot storage only after its readers and publishers finish. |

A LocalDatasetKey identifies one Local across sessions and survives disconnection. OriginatorKey records that identity for initial creation. MasterDatasetKey comes from the service. An identity value or account label in an uploaded database confers no authority. Unlinked cloud actions start with the account picker, even for one saved account, and include sign-in with another account. Linked operations request the original Owner's authorization. A failed account selection, authorization or network call preserves the local link and work.

**Windows installation layout.** Store all installed Local databases in `Databases/`. Enumerate `local_{LocalDatasetKey}.db` files for the list. Temporary downloads, SQLite sidecar files and installation candidates do not qualify. Read `LocalConfig.DisplayName` and the link metadata from each usable Local. Apply installation-wide name uniqueness when creating or first attaching a Local.

Use a separate per-installation settings file to remember the last successfully opened Local. Use `Assets/settings.json` with the single key `lastOpenedLocalDatasetKey`. Its initial value is the empty string (`""`), meaning that no Local has been opened. Write the selected key atomically after a successful open. On first launch or if the key, file or referenced Local is unavailable, offer Local selection under BR-002. A failed open leaves the previous selection intact. Updates preserve this runtime file. The existing `Assets/uisettings.json` is user-authored appearance configuration.

**WinUI installation files.** Paths below are relative to the directory containing the executable.

| Path | Purpose and lifecycle |
| --- | --- |
| `Assets/currencies.json` | Bundled offline currency catalogue. |
| `Assets/Icons/*.svg` | Bundled WinUI icons, including enabled and disabled variants. |
| `Assets/UserGuide.md` | Bundled guide opened by Help. |
| `Assets/uisettings.json` | Active, user-editable appearance settings. Supply the initial file when missing and preserve existing edits on update. |
| `Assets/uisettings.default.json` | Distributed defaults for manual restoration of the appearance settings. |
| `Assets/dehb-template.db` | Bundled SQLite template for fresh initialization. This is the new name for `master-template.db`. The template generator, build/publish items and consumers must use the same filename. |
| `Assets/settings.json` | Ship the initial file with an empty last-opened key. Build and publish supply it only when the destination file is missing, preserving any saved selection. |
| `appsettings.json` | Required host configuration beside the executable. For redesigned Setup, set `DataAccess:LocalDirectory` to `Databases`. |

SQL schema and seed scripts are inputs for preparing the template. The window placement file is per-user runtime state in `%LOCALAPPDATA%/DoubleEntryHomeBookkeeping/window.json`. TD-002 tracks delivery of this layout.

### One exclusive lock per Owner

All calls to IMasterAdministrationService and IMasterService for the same Owner must run one at a time across all clients and service instances. This includes reads such as ListMasters and Download, even when calls target different Masters or Locals. Different Owners use independent locks and may proceed in parallel.

Use the canonical OwnerKey from the authenticated context as the sole lock key. Acquire the lock before the first registry or data storage access, including the first CreateMaster when no Owner row or Master exists yet. Reuse it for all work within the call, including reconciliation, publication and cleanup. Release it when the call finishes, including on failure or cancellation. For Download, finish copying the content to memory before releasing the lock.

Call `IStorageLockFactory.Acquire(objectName, cancellationToken)` with `locks/{OwnerKey}.lock`. If another call holds the lock, wait until release or cancellation. Cancelling a waiter must leave the current holder in control. The holder observes `IStorageLock.CancellationToken` for ownership loss and disposes the handle after cleanup. Azure Blob Storage creates an empty lock blob only when missing and reuses it across leases. This rule supersedes earlier per-Master locking and unlocked downloads. No additional application lock is taken for a Master or OriginatorKey.

### Create Local, publish and activate

| Step | Boundary and data | Durable outcome and failure handling |
| --- | --- | --- |
| 1. Create Local | Windows accepts a unique Local name, base currency and precisions. Local Setup assigns LocalDatasetKey and initializes the BR-004/017 content offline. | The usable standalone Local has six roots, the base currency at rate 1 and its permanent rebalancing account. It accepts bookkeeping edits without building outgoing JSON. Startup reopens the last used usable Local, otherwise offers available Locals and creation. |
| 2. Capture and submit | After account selection and the registration notice, call ICreateBackupCommand.CreateBackup to create a transactionally consistent SQLite backup of the selected Local. LocalSetupService reads LocalConfig before backup and retains LastLocalEdit for the installation guard. Send the selected LocalDatasetKey and backup under the selected account. Master validates the key against the uploaded LocalConfig and reads LastLocalEdit from that copy for LastOriginatorEdit. Both initial and repeat Create omit MasterDatasetKey. | LocalUnitOfWork.SaveChanges advances LastLocalEdit once per committed bookkeeping save or transition from linked to standalone. A failed save, other metadata changes and repeated backups leave it unchanged. Keep it strictly increasing per Local even if the system clock moves backwards. The user can continue editing during transfer. |
| 3. Decide Create | Use the unique pending-state indexes for the resolved Owner and OriginatorKey. Reclaim eligible unfinished work. Compare the submitted edit time with the existing Created publication. | With no pending publication, generate a Master key and stage New. Equal time returns the existing key without republishing. An older request leaves the publication intact and returns a stale-request outcome. A strictly later time permits replacement of Created. A repeat cannot remove Active. See TQ-19 for publication and key handling. |
| 4. Prepare and publish | In private storage, initialize Master from the snapshot's bookkeeping data and create its originator registration. Use authenticated ownership and service-controlled Master metadata. Publish only after confirming both the complete database and registration exist. | New is hidden. On failure remove the failed attempt's files and its New administrative row. After a crash reconcile that same attempt before reuse. An already published version stays readable until its successor is complete. For a newer replacement, switch the visible Created publication from M1 to the completed M2 in a conditional administrative transition, then retire M1. If preparation fails, M1 remains available. Return the published server key. Orphan cleanup targets only files belonging to the failed or superseded attempt. |
| 5. Install locally | Only the originator may bootstrap-download Created. Validate the candidate and, under a short local write exclusion, compare the still-current Local identity, standalone state and edit time with what was submitted. | If the Local changed, discard the candidate, preserve all edits and allow a fresh Create. Otherwise install while retaining the Local identity and settings. Durably bind the returned Master key and Owner and establish the tracking baseline as one recoverable local transition. Restart exposes either the original standalone Local or the installed linked Local. |
| 6. Activate | After durable installation, send Acknowledge for the installed publication and revision. Alternatively the first valid Synchronize from that installed originator proves installation. | Acknowledge records the installed revision in LocalRegistration.SyncRevision and the service time in SyncDateTime, including revision zero. After saving the updated database, the service changes the matching Created row to Active. Repeated acknowledgement is harmless. A lost acknowledgement or response leaves the installed Local linked and tracking subsequent edits. While the publication remains available, the next Synchronize can activate it and process pending work exactly once under BR-038–040. Confirmed expiry instead triggers disconnection. Another Local may attach only after activation. |

An upload, Create response or Download can be lost before installation. The Local can keep editing, close and reopen as standalone. A later Create uses its current backup and original LocalDatasetKey. After installation, restart uses the persisted link and installed revision. An Active Master previously created by a now-disconnected Local may coexist with a fresh Create from that standalone Local; only an unconfirmed Master is a replacement candidate. A delayed result must match both the published creation and the still-current local state before it can activate a Master or replace local data. Create, Acknowledge, Synchronize, Delete and cleanup recheck the expected state under the [Owner lock](#one-exclusive-lock-per-owner).

**Timing check for OP-083.** A save between reading LocalConfig and taking the backup may already appear in the upload. The installation guard still compares the current Local to the earlier timestamp. Reject a mismatch and keep the standalone Local intact. On retry the server compares the new backup to the previous upload, so equal times can reuse the existing Created publication. Verify this narrow interval separately from edits made during download.

### Client Synchronization contracts for Databases

**SVC-001, redesigned path.** Windows keeps the Synchronization domain. The interface `Synchronization.Contracts.Services.ILocalSetupService` owns the following user actions for UC-001-04 and UC-002-04 through UC-002-08. The notation shows caller inputs and successful results. The operations follow the existing asynchronous and cancellable convention, with progress for transfers.

| ILocalSetupService operation | Caller inputs and result | Contract behavior |
| --- | --- | --- |
| `GetCurrentLocal()` | Returns LocalInfo for the usable last-opened Local, null for selection or an access error. | Read-only check. On a usable key Windows calls OpenLocal. When selection is needed it calls GetLocals and offers Create Local once name checks are available. |
| `GetLocals()` | Returns `LocalDiscoveryInfo` offline. `Locals` contains all usable Locals sorted by display name, including the current Local. `Unavailable` contains each affected file's dataset key, file name and reason. `GET /local-setup/get-locals` returns a JSON object with both arrays, `locals` and `unavailable`, even when empty. The numeric `reason` values are 0 for ReadError, 1 for AccessDenied and 2 for InvalidOrIncompatible. | Omit the current Local from the picker. Show a persistent warning with the file name, any name known in this session and Retry. AccessDenied, ReadError or a failed directory listing disable Create Local and Browse Masters. Explain the name and link checks. InvalidOrIncompatible alone does not block these checks. Recheck access on submission and preserve the creation form on failure. |
| `OpenLocal(localDatasetKey)` | Takes the selected key and opens that Local as the current workspace. | Works offline for standalone and linked Locals. Preserve edits and pending batches. Persist the last-opened key on success. A failed switch preserves the previous workspace. |
| `CreateLocal(settings)` | Takes a unique display name, base currency and amount/rate precisions. Returns the new LocalDatasetKey for OpenLocal. | Creates a usable standalone Local offline. The service assigns its key. |
| `GetMasters(account)` | Returns a list of MasterInfo records. Each combines MasterPublicInfo with an optional MatchingLocal (LocalInfo). | Call ListMasters under the selected account. Match by OwnerKey and MasterDatasetKey. Windows offers OpenLocal for a match and ConnectLocal for an unmatched Active Master. |
| `CreateMaster(localDatasetKey, account)` | Takes the standalone Local and selected account. Completion indicates that the returned Master link was durably installed. | After the registration notice, orchestrate CreateMaster, Download, checked installation and Acknowledge. A failure before installation preserves standalone edits. A lost acknowledgement after installation leaves the Local linked and tracking changes. |
| `ConnectLocal(account, masterDatasetKey, localName)` | Takes an Active Master with no installed match and a unique new Local name. Returns the installed LocalDatasetKey for OpenLocal. | After the registration notice, register, download, install and acknowledge. Generate a fresh LocalDatasetKey for each new ConnectLocal attempt without an installed match. Recheck the match before registration. If another operation already installed it, return its existing key. |
| `DisconnectLocal(localDatasetKey)` | Takes the linked Local after the user confirms the unsent-edits warning. Completes on durable local disconnection. | Preserve its Local key, data and edits. The former link receives at most one best-effort UnregisterLocal notice, including when disconnection completes offline. |
| `DeleteMaster(account, masterDatasetKey)` | Takes a Master selected under its Owner, even on an installation without a linked Local. Completes on a definitive server deletion result. | Call DeleteMaster through the adapter. On confirmed deletion, detach any matching installed Local on this client while preserving its data. A timeout preserves any local link and edits. Other linked Locals handle definitive deletion on their next Synchronize. |

Here `account` denotes the account explicitly selected for the cloud operation. Windows obtains the picker entries from the existing `IAuthenticationAdapter.GetAccounts` and uses `SignIn` for interactive sign-in. Linked synchronization uses the Local's original Owner. The adapter carries the authenticated call to Master.

| Other Synchronization contracts | Windows use |
| --- | --- |
| `BusinessHost.ReadInstalledRevision()` (existing) | Read SystemConfig.CurrentRevision offline for the selected Local. Reuse this value for the Databases panel. |
| `ISynchronizationService.Synchronize(...)` (existing) | Run Sync now for the current linked Local, using the existing progress and cancellation contract. Definitive removal or Master deletion detaches the affected Local and preserves its data. |
| `IDiagnosticsService.GetLatestSyncReport(...)` (existing contract) | Supply Latest result when a report is available. |

The redesigned CreateLocal and ConnectLocal flows supersede the local-test Create and Connect entry points. `Synchronization.Contracts.Adapters.IMasterAdapter` is the client boundary for online operations. Download, Acknowledge and UnregisterLocal are steps inside user actions. Method and DTO signatures remain open for contract review.

### Synchronization retries (BRD 0.263, BR-034/035/038-040)

Use the existing ISynchronizationService.Synchronize overloads for every attempt. Block editing only while the attempt is running, waiting or finishing cancellation. Once the service returns, a usable Local permits ordinary work, reports and editing regardless of the previous result. Apply normal startup triggers.

1. Save pending edits. Capture new changes into a fresh batch and append it to the retained sequence. Persist the sequence and accept the captured changes together. Preserve previous SyncKey values and contents. Send all pending batches in order.
2. Master checks each receipt by registration and SyncKey. Skip an identical payload, reject a different payload under the same key and process each unseen batch once. Apply ordinary conflict rules to new edits. An interrupted attempt can publish a prefix of the sequence.
3. When a snapshot is needed, verify the dataset, revision and all submitted receipts before replacement. Failure before durable installation preserves the current Local and pending batches. On installation retain the validated SystemConfig.CurrentRevision and start with an empty batch list. LocalJson can hold an empty SyncContainer for the installed revision.
4. Acknowledge the installed revision even when no download is needed. A failure or cancellation between installation and acknowledgement leaves that revision usable. The next ordinary attempt captures subsequent edits, obtains any newer snapshot and acknowledges the revision then installed. Checkpoints describe an individual attempt only.

### Databases actions and manual review scenarios

All cases use ROLE-001. Each row specifies the trigger and precondition, expected outcome and a failure or boundary scenario. Operation IDs below indicate responsibility at architecture review. Message fields, signatures and schema details belong to the subsequent contract review.

| Use case and approved source | Trigger and expected outcome | Alternative or manual check | Operations |
| --- | --- | --- | --- |
| UC-001-04 · Create standalone · BC-001/002, FR-001/002, BR-001–004/017 | With no network, create Travel from the chosen base currency and precisions. Save a transaction and reopen Travel. | A name already used in this installation is rejected before creating another Local. The same name on another installation is valid. | OP-080, OP-075 |
| UC-002-04 · Open or switch Local · BC-002, FR-002, BR-001/002 | With Personal open, select Family under another account or standalone Travel, and choose Open. A successful switch becomes the next startup selection. | Missing or unusable last-used Local offers selection among usable Locals. A failed switch preserves the prior usable workspace. A linked Local with retained batches opens offline. | OP-001, OP-081 |
| UC-002-05 · List or attach · BC-002, FR-002, BR-001/003/005/041 | Select an account. List its Created and Active Masters and show matching local names. For an unmatched Active Master collect a unique name, show the 90-day registration notice, register, download and install a fresh Local. | Offer Open for an existing match, preserving offline edits. On a second installation an unmatched Created Master is visible with Attach unavailable. After an interrupted Attach, reuse an installed match. Otherwise start a new registration with a fresh key. An abandoned registration expires under BR-041. | OP-081/082/079/046/047 |
| UC-002-06 · Enable synchronization · BC-002, FR-002, BR-001/005/041 | Choose Enable for a standalone Local and complete steps 2–6 above. The initial Master contains the Local's saved data. | Lose the Create response, restart and retry first without an edit, then with a later edit. Verify same-time reuse of M1, a fresh M2 for a later edit and rejection of a delayed Acknowledge(M1) after replacement. An older Create cannot overwrite M2. A write during download survives the installation check. | OP-083/046/047/043 |
| UC-002-07 · Disconnect · BC-002, FR-002, BR-001/005/041 | Warn that unsent edits stay in this Local and Disconnect will not send them. After explicit confirmation, clear OwnerKey and MasterDatasetKey and end synchronization. Retain the Local key, all bookkeeping data and pending edits for standalone use. | Cancel leaves the link intact. Offline confirmation completes immediately. Make at most one best-effort notification for the former link using the original Owner, without waiting, queuing or retrying. On delivery Master removes only that registration. Otherwise ordinary inactivity cleanup applies. An immediate Enable after Disconnect must create a new Master even with no bookkeeping edits, a lost notification and a prior Master still in Created. | OP-084/085 |
| UC-002-08 · Delete Master · BC-002, FR-002, BR-001/005/041 | The authenticated Owner selects a Master from their list and deletes it, including on an installation without a matching Local. Close access to the Master for all Locals before reclaiming its files. Once deleted, an in-flight publish must not restore it. | An offline linked Local with unsent work retains the link on timeout. On definitive owner-authorized confirmation at its next Synchronize, notify the user, disconnect and preserve its data and edits. Verify that a Local returning after more than 90 days can still receive the definitive owner-authorized deletion outcome under TQ-20. | OP-082/086/043 |
| UC-009-06 · Registration expiry and cleanup · BC-009, FR-009, BR-032/037/041/042/045 | On Synchronize for an authorized Master, evaluate inactivity before applying any changes or renewing the caller. Run marker and snapshot cleanup for that Master, including a no-change synchronization. | Run a no-change synchronization from another Local and verify that it retires the idle registration. At exactly 90 elapsed days a registration is valid. On day 91 an expired caller's batch is never applied. Even if that caller was the last registration, finish cleanup and return definitive registration removal. Notify and detach that Local, preserving its edits. | OP-043/047 |
| UC-010-04 · Restart after installation · BC-010, FR-010, BR-038–042 | Lose the originator's acknowledgement, restart, save an edit and synchronize. The matching Created Master becomes Active and the edit is applied once. | If a subsequent ordinary sync publication has an uncertain outcome, allow offline editing and resubmit retained batches with subsequent changes. Verify that acknowledged content is applied only once. A definitive removal ends the link without replaying an uncertain batch. | OP-043/046/047 |

### Lifetime and cleanup boundaries

| What expires | Trigger and evidence | Effect |
| --- | --- | --- |
| Unconfirmed Created Master | On the Owner's next Create or Master listing, reclaim a Created Master after three days without originator contact about that Master. Measure from entry into Created until the first contact, then from the most recent qualifying contact. Another Local viewing the list cannot renew it. | Conditionally mark the row Expired and reclaim the files. A concurrently activated Master survives. In both Expired and Purged, only the original Owner and originator may receive RegistrationRemoved for this key. An installed Local then disconnects with notice and retains offline edits. MasterUnavailable alone never authorizes disconnection. |
| Registration on an Active Master | Every authorized Synchronize for this Master compares service time with last successful synchronization activity, including no-change acknowledgement. Use registration time until the first acknowledgement. Remove all registrations inactive for more than 90 elapsed days, including the caller. | For an expired or previously removed caller, finish applicable cleanup and reject the batch before applying changes. A lost device follows this rule. Other registered Locals can continue. Registration time is a clock baseline only and never counts as acknowledging a revision. |
| Soft-deleted data | After pruning, use the remaining confirmed revision acknowledgements. With zero registrations purge all soft-deleted records. With registrations but no first acknowledgement retain all markers. Otherwise use the lowest acknowledged revision among registrations that have acknowledged at least once. | Purge each deletion at or below that threshold. For example, with acknowledgements 8 and 12 plus one unacknowledged registration, purge through revision 8. Re-evaluate after the successful sync advances acknowledgement. |
| Database snapshots | After each synchronization, including no-change, retain the current published revision and any revision still used by a publisher or downloader. Coordinate selection, use and reclamation of a revision across service instances. | Reclaim other snapshots. An old Local acknowledgement alone does not pin the intervening snapshots. A downloader already using the previous revision must still finish after a new revision is published. |

### Operation inventory and architecture decisions

| ID | Owner | Proposed responsibility |
| --- | --- | --- |
| OP-080 | Local Setup | Create and initialize standalone Local. |
| OP-081 | Local Setup | Enumerate, resolve and open installed Locals. |
| OP-082 | Master | List Created and Active Masters visible to the selected Owner after eligible cleanup. Windows correlates local links. |
| OP-083 | Master | Create or resume initial publication from a standalone snapshot. Return the authoritative Master key on success. |
| OP-084 | Local Setup | Disconnect a Local with user confirmation and preserve its data. |
| OP-085 | Master | Receive the single best-effort deregistration for the authenticated former link and remove its SQLite registration. |
| OP-086 | Master | Delete the selected Owner's Master and expose a definitive outcome to its linked Locals. |

Existing OP-046 Download, OP-047 Acknowledge and OP-043 Synchronize gain the state and authorization checks above. OP-079 registration for a new attachment requires Active. OP-003/078 and OP-076/077 describe creation and discovery in the local test release. For the redesigned cloud scope, this section governs startup, registration expiry, snapshot retention and recovery wherever earlier UC-001/002/009, PM-014/016 or integration notes give the local test behavior.

| Architecture decision | Status and decision | Consequence |
| --- | --- | --- |
| TQ-18 · Where does the Local display name live? | Resolved. Persist the user-entered name in `LocalConfig.DisplayName` in each Local database (PM-012). | Set it on Create Local or first Attach. Preserve it across snapshot installation and Disconnect. |
| TQ-19 · How is a newer replacement distinguished from its predecessor? | Resolved. Generate a fresh server MasterDatasetKey when a strictly newer snapshot replaces Created. For equal edit time, return the existing key. | A delayed Download, Acknowledge or Synchronize addressed to the retired key cannot activate the replacement. |
| TQ-20 · How does an offline Local learn that its Master was deleted? | Resolved. On Delete Master, durably record `(OwnerKey, MasterDatasetKey)` in the administrative store and retain that record indefinitely. Record deletion as part of the state transition that closes access, before physical cleanup. | Return confirmed deletion only to the verified original Owner. The record contains no bookkeeping data and is independent of the three-day and 90-day cleanup rules. A timeout, unavailable storage or failed Owner check preserves the Local link. |
| TQ-21 · Must Setup bring an existing test Local into the new layout? | Resolved. Initialize fresh databases for redesigned Setup. The legacy test database at `Assets/local.db` is outside discovery and migration. | On first launch with only that file present, show an empty Local list and offer Create Local. Later launches use the saved selection in `Databases/`. |

### Master administration database and contract boundary

**Architecture draft for BC-002 and the related synchronization flows.** TQ-18 through TQ-21 settled parts of Setup. The Master domain owns all server-side dataset management and synchronization. It uses two data access layers: the shared Azure SQL registry and the SQLite bookkeeping databases. Local and Master bookkeeping databases continue to use SQLite. Detailed contracts remain under review. The older PM-013 proposal combined Owner and Master metadata in one record. The current model must support several Masters for one Owner. The shared cloud database supersedes the older single-owner prototype layout.

| Proposed administrative model | Data and ownership | Required behavior |
| --- | --- | --- |
| Owner (PM-013, revised proposal) | One registry row per validated OwnerKey. | Find or create the account on Create. Count its Masters from their records. Listing an Owner with no Masters returns an empty list. |
| Master (PM-017, proposed) | MasterDatasetKey, owning account, OriginatorKey, New / Created / Active / Expired / Purged state, source Local edit time and last qualifying originator contact. | Find a pending creation by (OwnerKey, OriginatorKey). Multiple Active Masters may have the same originator after explicit Disconnect. Publish a replacement only if the expected Created entry is still current. |
| DeletedMaster (PM-018, accepted representation of TQ-20) | Permanent record containing OwnerKey and MasterDatasetKey. | In one administrative commit, remove the Master from discovery and persist proof of deletion. Physical file cleanup can resume after interruption. Return definitive deletion only for the verified Owner. |

LocalRegistration (PM-014), synchronization receipts and the bookkeeping revision remain with the Master. Administration metadata is server-only and is excluded from all Local downloads.

| Public server operation | Responsibility and observable result for contract review |
| --- | --- |
| ListMasters (OP-082) | For the authenticated Owner, reclaim abandoned Created entries and return the visible Master keys and states. Windows adds the matching Local name from its installation. |
| CreateMaster (OP-083) | Accept the originator identity and initial snapshot. Master checks the pending creation in Azure SQL and prepares the SQLite database and originator registration. Commit Created only after both are durable and return the server-issued key. |
| RegisterLocal (OP-079) | For a new attachment, Master verifies the Owner and Active state in Azure SQL, then creates or recognizes the SQLite registration and returns the minimum revision for a separate Download. |
| UnregisterLocal (OP-085) | For the one best-effort notice on explicit Disconnect, Master validates the former link under its Owner and removes the corresponding SQLite registration. An already removed registration requires no further mutation. |
| Download (OP-046), Acknowledge (OP-047), Synchronize (OP-043) | The public Master endpoints call IMasterService for bookkeeping and transfer. Server-side orchestration checks the registry under the authenticated Owner and coordinates with deletion and replacement. Download on Created is restricted to the originator and records qualifying contact. The first valid Acknowledge or Synchronize from the installed originator conditionally activates the matching Created Master. Activation and ordinary retry must remain safe after an interrupted request. |
| DeleteMaster (OP-086) | Take the selected Master key in the authenticated Owner context. Commit the deletion record and close further access before removing files. Repeating deletion for the same Owner and key must recognize a committed deletion after a lost response. |

**Administration architecture decisions**

- **TQ-22 – Scope and provider.** Resolved for v1. All accounts share one Azure SQL Database per environment. The Master service contracts describe ownership, lifecycle transitions, atomicity and domain outcomes independently of the SQL provider. Provider configuration and transaction details belong to the administrative data access implementation.
- **TQ-23 – Management boundary.** Resolved 2026-12-25. Master owns both public interfaces. IMasterService handles Synchronize, Download and Acknowledge. IMasterAdministrationService handles ListMasters, CreateMaster, RegisterLocal, UnregisterLocal and DeleteMaster. Both implementations live in Master.Impl and can use either DAL as required. The Administration application domain has no role in this redesign.
- **TQ-24 – Durable registry storage.** Closed by the Azure SQL Database decision. The database is the authoritative store for Owner, Master and DeletedMaster. Basic is the initial sizing discussed. Master publication still spans an administrative SQL transition and separate snapshot storage. Stage the snapshot before making it visible, and reconcile interrupted publication under the existing lifecycle rules.

**Calling boundary for the redesigned cloud path.** Windows calls the appropriate Master contract through its adapter and the authenticated endpoint. Both interfaces are defined in Master.Contracts. Master.Impl owns the lifecycle rules and references the DAL contracts. The server host composes the implementations.

| Server data access | Responsibility |
| --- | --- |
| Existing bookkeeping DAL (SQLite) | Master bookkeeping data, LocalRegistration, per-batch receipts and revisions. The existing Master storage operations handle database files and snapshots. |
| Administration.DataAccess.Contracts | IAdministrationUnitOfWork and repository contracts for the registry Owner, Master and DeletedMaster. |
| Administration.DataAccess.EntityFramework | Administrative DbContext, direct mappings for the Owner, Master and DeletedMaster business entities, repositories and unit of work. |
| Administration.DataAccess.EntityFramework.AzureSql | Azure SQL provider configuration and DI registration. |

The three Administration.DataAccess projects belong under the DataAccess solution folder. The Administration prefix describes the dataset. The existing Administration.Contracts and Administration.Impl projects are outside the change.

**First synchronization.** IMasterService validates the authenticated Owner and the matching creation in the registry, verifies the requesting Local against the SQLite registration, and conditionally advances Created to Active on the first valid Synchronize or Acknowledge from the installed originator. Retrying after an interruption must converge on the same registry state and reuse SQLite batch receipts. The two stores have separate commit boundaries. A successful response requires the applicable durable results from both. Download alone leaves the Master in Created.

**Setup contract transition.** IMasterAdministrationService handles listing, creation and registration for the in-process adapter and the Azure host. The legacy IMasterSetupService has been removed. Reading the creation snapshot, preparing the SQLite file and removing superseded files are internal implementation steps. Lifecycle cleanup stays on the operations that trigger it.

**Proposed management operation inputs and results.** The server takes OwnerKey from the validated caller context for each operation. Transfer objects do not grant ownership. All five operations follow the existing asynchronous, cancellable service convention.

| IMasterAdministrationService operation | Input from the client | Successful result |
| --- | --- | --- |
| ListMasters | No operation-specific input | A list of MasterPublicInfo for this Owner. Each item contains MasterDatasetKey and State (MasterPublicState.Created or MasterPublicState.Active). An empty list is valid. |
| CreateMaster | Originating LocalDatasetKey and a consistent initial Local snapshot | The authoritative MasterDatasetKey. Compare the edit time read from that snapshot to decide reuse or replacement. |
| RegisterLocal | MasterDatasetKey and LocalDatasetKey | The current revision to use as the minimum for Download. Repeating RegisterLocal with the same pair of keys recognizes the same registration. A new ConnectLocal attempt without an installed match uses a fresh LocalDatasetKey. |
| UnregisterLocal | MasterDatasetKey and LocalDatasetKey of the former link | Completion with no response data. The client's explicit Disconnect remains a single best-effort notification. |
| DeleteMaster | MasterDatasetKey | Completion with no response data once the owner-scoped deletion is durable. Repeats recognize an existing DeletedMaster record. |

Review 01 maps the proposed DTOs, domain outcomes and retry behavior to the initial schema. In particular, distinguish stale Create, definite deletion, missing registration and transient failure. The implemented local test contracts do not establish the cloud signatures.

The contract pass also covers Local discovery, install and restart durability, and the affected C# interfaces and DTOs. Existing Reporting and in-process approvals retain their original scope.

### Initial schema and DAL review 01

**Schema and DAL review.** Setup, synchronization and registry timestamps use UTC by default. Only local-time values require an explicit time-zone suffix. The following design for BC-001/002 and related synchronization flows remains under review. Compare it with the current declarations in the [backend solution](../../backend/DoubleEntryHomeBookkeeping.slnx).

**Contract review 02 (0.295).** Start with [IAdministrationUnitOfWork](../../backend/Administration.DataAccess.Contracts/IAdministrationUnitOfWork.cs), [registry models](../../backend/Business.Models/Entities/Administration), [Master repository](../../backend/Administration.DataAccess.Contracts/Repositories/IMasterRepository.cs), [IMasterAdministrationService](../../backend/Master.Contracts/Services/IMasterAdministrationService.cs), [exchange types](../../backend/Exchange.Models/Setups), [IMasterAdapter](../../backend/Synchronization.Contracts/Adapters/IMasterAdapter.cs), [ILocalSetupService](../../backend/Synchronization.Contracts/Services/ILocalSetupService.cs) and [client types](../../backend/Synchronization.Contracts/Services/LocalSetups). SQLite v5 maps the LocalConfig and LocalRegistration fields and cascades receipt deletion.

| Azure SQL table | Proposed columns and constraints | Lookup and lifecycle |
| --- | --- | --- |
| Owner (PM-013) | Id uniqueidentifier PK, OwnerKey varchar(36) required and unique. | Use the canonical validated oid. Resolve concurrent first creation by reading the winning account. Derive counts from visible Masters. |
| Master (PM-017) | Id uniqueidentifier PK represents MasterDatasetKey. OwnerId required FK to Owner, OriginatorKey varchar(36), State tinyint (1 New, 2 Created, 3 Active, 4 Expired, 5 Purged), LastOriginatorEdit datetime2(7) required, copied from LocalConfig.LastLocalEdit in the creation snapshot. LastOriginatorContact datetime2(7) nullable during New and required on publication. | Index (OwnerId, State, LastOriginatorContact). Separate unique filtered indexes on (OwnerId, OriginatorKey) for New and Created allow staging alongside the preceding publication. Active rows may share an originator. |
| DeletedMaster (PM-018) | Id uniqueidentifier PK retains the retired MasterDatasetKey. OwnerId required FK to Owner. | Query by Id and verify the owning account. Keep the record after physical cleanup. Only explicit deletion produces this permanent evidence. |

All columns are required except the contact timestamp as specified above. Maintain a single validated tenant per environment. Both Owner relationships restrict deletion. Map the registry business entities directly. Each lifecycle write compares OwnerId, Master Id and the applicable predicates in one SQL statement. The registry uses affected row counts for concurrency control. During replacement verify the expected predecessor and its state, remove it and promote the staged row in one registry transaction. Abort on a concurrent activation or deletion. Commit explicit removal and the deletion record together. Never hold a SQL transaction across upload or download.

**Conditional writes (OP-043/046/047/082/083/085/086).** Add stages an insert for SaveChanges. ExecuteUpdateAsync and ExecuteDeleteAsync run immediately inside the current transaction. Read detached rows. A result of true means exactly one affected row. On zero rows re-read the owner-scoped state before reporting success, retrying or reclaiming files. The registry requires no rowversion column or separate registry lock. Conditional writes still apply under the Owner lock.

| IMasterRepository operation | Additional predicate and effect |
| --- | --- |
| Publish | Change New to Created and initialize LastOriginatorContact to published. A unique-index conflict requires a fresh decision. |
| RecordOriginatorContact | For the matching OriginatorKey in Created, advance the contact time only when contact is later. |
| Activate | For the matching OriginatorKey change Created to Active. Repeated confirmation of the same installed publication can recognize Active. |
| Delete | Explicit authorized deletion by owner and key. Within one transaction delete a Created or Active row and save DeletedMaster. Check existing deletion evidence on retry. |
| DeleteIfCreated | Replace only the exact predecessor while still Created. |
| ExpireIfCreated | Change Created to Expired only if LastOriginatorContact is at or before the three-day cutoff. Keep this registry evidence outside the Master list and separate from DeletedMaster. A concurrent contact or activation protects the publication. Retry incomplete cleanup on each ListMasters and CreateMaster for that Owner. |
| MarkPurgedIfExpired | After successful storage cleanup, change only the matching Owner's Expired row to Purged. Retain the originator identity for offline recovery. Both states remain hidden and cannot be explicitly deleted or activated. |
| DeleteIfNew | Remove only the failed staging attempt while still New. |

For a replacement, roll back both conditional writes if either DeleteIfCreated or Publish fails. A new attempt must re-evaluate the current publication. The Owner lock covers both registry and storage work. Keep SQLite and snapshot transfers outside the registry transaction.

**DAL implementation (0.307).** Both DALs use UnitOfWork<TContext> in DataAccess.Core.EntityFramework. Each unit owns its DbContext, resolves a Func<TContext, TRepository> on first access and caches the result by repository type. IEntityFrameworkUnitOfWork exposes the Database facade for EF commands. Synchronous disposal, asynchronous disposal and rollback share one disposal guard. The SQLite factory caches units by role, path and revision and disposes the units on close. Neither provider registers an independently disposable DbContext in DI.

WinUI, WebApi and Master.Azure use AddEntityFrameworkSqLiteModule. The host supplies IConfiguration. Tests can use ConfigurationBuilder with AddInMemoryCollection. The scoped IUnitOfWorkFactory resolves DataAccess:LocalDirectory on the first Local or Candidate operation. Master and Snapshot operations do not require this setting. Business and Reporting call CreateLocal() inline at the point of use. They retain only the factory across calls so that closing and reopening a Local in the same scope replaces the repositories. SQLite registers repository factories only. IAppUnitOfWork remains the shared role contract without a default DI binding.

The scoped factory pins the selected Local key on first implicit use. Setup uses explicit keys for discovery and candidate installation without changing that selection. OpenLocal atomically updates Assets/settings.json for subsequent scopes. Implicit Local and Candidate creation requires a selected key. The legacy single-file fallback has been removed.

AddDatabaseSynchronization registers the Databases setup contract and synchronization operations. Offline creation and discovery use the SQLite template and currency catalog. AddMasterAdministration complements AddMasterModule and requires the Administration DAL and a scoped IMasterOwnerContext. Both Master services use the [Owner lock](#one-exclusive-lock-per-owner), including during Download. See the [host registrations](#where-to-resume).

#### Contracts and operations in the current backend

| Contract | Scope and responsibility |
| --- | --- |
| ILocalSettings | GetCurrentKey reads the last selection. SetCurrentKey writes it atomically after a successful open. The settings file contains no Master key. Resolve the link from SystemConfig.OwnerKey and MasterDatasetKey. |
| IDatabaseFiles | GetLocalKeys discovers installed copies. GetLocalPath and GetCandidatePath resolve keyed files. Both paths require a Local key. No IPendingAttachment service or pending identity file is required. |
| IUnitOfWorkFactory | Use ISharedContext in the factory and LocalUnitOfWork. Setup can inspect an explicit key without changing the selection. Keep the explicit directory overloads for isolated Master downloads under TD-003. |
| ICreateBackupCommand.CreateBackup | Return a consistent Local upload stream. Disposing it removes the temporary backup. The client supplies the Local unit. |
| ICreateSnapshotCommand.CreateSnapshot | Create the revision-named SQLite snapshot of committed Master data for publication. A Candidate is the separate client database prepared for installation. |
| IValidateCandidateCommand and IPrepareCandidateCommand | Validate and Prepare require an explicit unit. During snapshot installation preserve the Local configuration, start a clean batch sequence and rebuild cumulative amounts. |
| IInstallCandidateCommand | InstallNewLocal moves the prepared file without overwriting an existing Local. InstallAfterPublication checks the key, standalone state and required expectedEdit under write exclusion. InstallAfterSynchronization replaces the current Local after synchronization. The command receives the factory through DI. |
| ILocalDatasetOperation.Detach | Clear OwnerKey and MasterDatasetKey, reset CurrentRevision, accept local edits and advance LastLocalEdit in one transaction. Preserve LocalDatasetKey, display name and bookkeeping data. Explicit Disconnect sends one best-effort notice. A definitive server removal needs no notice. |
| IResetSynchronizationCommand.Reset | Clear LocalJson and LocalRegistration, purge deleted rows and reset edit tracking. Preserve LocalConfig on detach. Remove it only when preparing the uploaded copy as Master, before adding the originator registration. |
| IPurgeDeletedCommand.Purge | Delete soft-deleted rows through the inclusive revision calculated by Master cleanup. Return the affected row count. The DAL does not decide the acknowledgement threshold. |

**Server registry.** Both Master services consume the internal [IMasterRegistryOperation](../../backend/Master.Impl/Operations/MasterRegistry/IMasterRegistryOperation.cs) on the redesigned path. GetOwnerKey and FindOwner use the authenticated caller through Master.Contracts.Services.Security.IMasterOwnerContext.GetOwnerKey(). OwnerKey is the external string. OwnerId is the internal Guid foreign key in the administrative tables. Acquire and Require guard storage access and publication state. Contact records originator activity or activates Created. Cleanup retires registrations and calculates the purge threshold. Reclaim reports whether storage cleanup succeeded. Under the Owner lock, ListMasters and CreateMaster retry previously Expired rows and attempt cleanup once for each newly expired Master. Remove its revision snapshots and master.db before recording Purged. Already missing files count as removed. A failed listing, failed deletion or interruption before recording completion leaves the row Expired for retry. Purged rows require no further storage access. MasterKeyHelper owns Parse, Unavailable and Removed. MasterOperationException and MasterFailure remain shared in Exchange.Models.Setups.

**Client exclusion.** The singleton [SynchronizationGate](../../backend/Synchronization.Impl/Services/SynchronizationGate.cs) serializes Synchronize, OpenLocal, CreateLocal, CreateMaster, ConnectLocal, DisconnectLocal and DeleteMaster across scopes. Enter waits on a private semaphore. Cancellation while waiting leaves the current holder alone. Each successful acquisition returns an idempotent disposable Releaser. Synchronize closes its Local before releasing ownership, even on failure. Reads and independent business writes are outside this gate. The host still blocks editing during synchronization. Publication uses the final write exclusion and edit check in step 5.

The host supplies the connection string to AddAdministrationAzureSqlModule. The module creates one AdministrationUnitOfWork per scope with its own AdministrationDbContext. DI registers only repository factories. Consumers access registry repositories through IAdministrationUnitOfWork. The service must explicitly begin a registry transaction before combining conditional writes or saving deletion evidence. After rollback, use a fresh scope because the shared unit of work disposes the context. Registration does not create or migrate a database.

LocalUnitOfWork.SaveChanges uses the current transaction or starts one before reading the stored LastLocalEdit. For tracked bookkeeping rows, transaction or template entries, or a transition from linked to standalone, it saves the later of the UTC clock and the previous timestamp plus one tick. Repeated Disconnect on an already standalone Local does nothing. Other metadata updates cannot overwrite the stored timestamp. Master, Candidate and Snapshot units do not advance it.

**Fresh database scripts (0.304).** Apply [Azure SQL 001-schema.sql](../../backend/Administration.DataAccess.EntityFramework.AzureSql/Assets/001-schema.sql) once to an empty administration database. Run [verify.sql](../../backend/Administration.DataAccess.EntityFramework.AzureSql/Assets/verify.sql) separately in a test database. It rolls back the sample lifecycle.

**Existing administration registries.** Use the [registry update](../implementation/registry-expiry.md) before running against an existing three-state or four-state SQLite or Azure SQL registry. CK_Master_Publication must allow both Expired and Purged. Leave pre-existing Expired rows eligible for retry. EnsureCreatedAsync initializes an empty registry only. No bookkeeping schema change is required.

From the repository root run `node backend/tools/build-master-template.mjs --test` to rebuild the empty template and the 500-transaction Local test database. Omit `--test` to rebuild only the template. [SQLite scripts](../../backend/DataAccess.EntityFramework.SqLite/Assets) 001 and 002 create schema v5 and root groups. Apply either 003 for Master or 004 for Local. The [small unit test fixtures](../../backend/UnitTests.EntityFramework.SqLite/SqlAssets) follow 001 directly. Existing bookkeeping databases have no migration in this release.

| SQLite table in the fresh template | Change and writer |
| --- | --- |
| LocalConfig (PM-012) | Add required DisplayName TEXT and LastLocalEdit TEXT. Initialize edit time on Local creation. Use UTC with seven fractional digits throughout backup and registry comparison. Preserve local metadata on installation. Read the installed revision from SystemConfig.CurrentRevision. |
| SystemConfig | Use nullable OwnerKey and MasterDatasetKey. Both are present for a linked cloud Local and absent for standalone use. |
| LocalRegistration (PM-014) | Add required Registered TEXT from the service clock, including for the originator. A registration retry preserves this time. Keep the unique LocalDatasetKey index. Use SyncDateTime when present and Registered otherwise for inactivity. Only a confirmed SyncDateTime makes SyncRevision eligible for marker cleanup. |
| LocalSyncBatch | Change the LocalRegistrationId FK from RESTRICT to ON DELETE CASCADE in the fresh template. Removing a registration deletes only its receipts. Preserve the unique (LocalRegistrationId, SyncKey) index. |

For Attach, first check for an installed match by Owner and Master. Otherwise generate a LocalDatasetKey in memory before RegisterLocal and use it throughout that call. Do not persist a pending key. If installation fails, leave any registration on Master for normal 90-day inactivity cleanup. A new ConnectLocal call repeats the match check before generating a new key. Keep LocalConfig out of published Master data and registration receipts out of installed Locals.

Review checks include concurrent creation for one originator, activation racing replacement, deletion while publishing, restart after registration, receipt removal with foreign keys enabled, and a first acknowledgement at revision zero. These are proposed checks for the implementation phase.

## Cloud authentication and subscription discussion

**Status** Draft. See the architecture above for cloud Setup and registration and snapshot cleanup. Subscription billing, quotas and retention after subscription expiry remain separate discussions.

**Source and scope.** The requesting user confirmed the cloud decisions recorded in BRD 0.244, BR-001, BR-005 and BC-002. They supersede earlier remote password and per-Local token decisions, including historical token-store proposals. The Windows authentication adapter was exercised against External ID. WinUI now uses account selection with an in-process Master. The remote client transport and end-to-end cloud checks remain open.

### 1. User authentication and Master authorization — current review

**Agreed direction.** Local accounting works without an account, connectivity or a subscription. Cloud users must have a verified email address. For v1, Microsoft Entra External ID uses email one-time passcodes (Email OTP) as the sole customer sign-up and sign-in method. Additional methods and MFA are deferred. Registration alone neither provisions a Master nor grants access to one. A DEHB Owner is an application identity, independent of Azure subscription roles.

**Cloud flow and trust boundary**

1. When a cloud operation requires a user, WinUI tries silent token acquisition for the correct account and API. If interaction is needed, wait for an explicit sign-in request and use MSAL with a system browser, OpenID Connect and OAuth 2.0 authorization code flow with PKCE. Use a public desktop client and a separate protected API registration in an external tenant. Do not embed a client secret or Function Key in WinUI.
2. When interactive authentication is required, the user enters their email address and verifies the code sent to that address through External ID. DEHB does not collect or store a password. A successful sign-in alone grants no storage rights.
3. WinUI sends an access token intended for the DEHB API over HTTPS. The API validates the signature, issuer, audience, lifetime, expected tenant, delegated scope and user identity. Easy Auth requires authentication and returns HTTP 401 for anonymous requests. The shared HTTP middleware independently validates the bearer token, including version 2.0, and requires the Desktop client ID in azp and Master.Access in scp. The middleware returns 401 for failed authentication and 403 for a valid identity without the required client or scope. Easy Auth can reject a request earlier. The API must enforce the same checks on all protected routes.
4. Require tid to match the configured DEHB Customers tenant before using the validated oid directly as OwnerKey (string, the canonical text of the validated Entra object ID). Look up Owner by OwnerKey. Owner.Id is the internal Guid referenced by Master.OwnerId and DeletedMaster.OwnerId. The same email on a recreated account does not recover ownership. Revisit the key before accepting another tenant or migrating providers. Never derive ownership from email or a client-supplied Owner ID. Check entitlement and Master ownership, then check Local registration for operations that require an existing Local. A new attachment requires a separate authorized registration step.
5. The Function App accesses Blob Storage using its managed identity. Storage RBAC cannot distinguish DEHB users sharing that identity. Enforce ownership before opening any database. StorageSmokeTest uses an anonymous HTTP trigger behind both bearer checks. It requires no Function Key and does not test dataset ownership or subscription enforcement.
6. On cancellation, network failure or rejected credentials, preserve the Local database and pending changes. A connectivity failure alone must not revoke a registration. Reauthentication must resolve to the original Owner before an existing Local resumes synchronization. Never forward credentials to a changed Master URL.

**Confirmed authorization boundary for cloud v1**

- Microsoft manages session and token lifetimes. Require a valid Entra access token for the DEHB API. DEHB issues no separate synchronization token, requires no per-Local secret and imposes no 90-day reauthentication deadline. Local registration persists independently of the Entra session.
- Resolve OwnerKey from the validated identity on the server. Ignore client assertions of ownership. Scope Master discovery to that Owner. For existing Masters check ownership before database access. For Synchronize, Download and Acknowledge, resolve LocalDatasetKey only within the authorized Master and require an active registration. Bind every batch to that registration. Check entitlement for each operation. Setup attachment must authorize the target Master before registration.
- LocalDatasetKey cannot authenticate a device. A modified client operating as the Owner can impersonate another active registration of that same Master. This can change same-Local conflict resolution on Master and advance another registration’s SyncRevision and SyncDateTime. This risk is accepted within the same Owner and Master only. Revoking a registration blocks that key but does not guarantee device isolation.

**Desktop account selection (option C)**

- Use one persistent multi-account MSAL cache per installation under the current Windows user. Protect it with Windows DPAPI outside the databases, installation files and settings JSON. Do not introduce InstallationId. Partition the cache by installation and service configuration as recorded below. Do not reuse the historical per-copy token store as an authentication contract.
- Opening a Local offline requires no token. For a linked cloud action, enumerate cached accounts with GetAccountsAsync and inspect GetTenantProfiles(). Match both TenantProfile.TenantId to the configured tenant and TenantProfile.Oid to SystemConfig.OwnerKey. Use only a unique match. Never default to the first account or infer the Owner from email. HomeOwnerId identifies the home account and may differ from the tenant profile. See [MSAL tenant profiles](https://learn.microsoft.com/en-us/dotnet/api/microsoft.identity.client.tenantprofile?view=msal-dotnet-latest).
- Call AcquireTokenSilent for the matched account and API scope. MSAL handles renewal without a user-facing Refresh button. When interaction is required or no unique account is available, wait for the user to request SignIn before resuming. Do not prompt merely because the network is unavailable. Use cached Username for display when available. It can be missing and need not be an email address. Do not duplicate it in configuration.
- Cache loss, corruption or cancellation must leave OwnerKey, MasterDatasetKey, LocalDatasetKey and pending changes intact. Recover with the original Owner without registering a new copy. A different account must not rebind the Local. Switching databases does not sign out other accounts. No Sign Out action in v1.
- [Microsoft's refresh token reference](https://learn.microsoft.com/en-us/entra/identity-platform/refresh-tokens) lists 24 hours for Email OTP. This is separate from access token expiry and browser session lifetime. A manual Postman Refresh succeeded without OTP. That observation does not establish a guaranteed 30- or 90-day silent session. The usability target is 90 days if possible, with 30 days preferred over shorter intervals.

#### Windows authentication implementation — 2026-12-23

BR-005 and BC-002 cover customer identity. PM-011 holds nullable `OwnerKey` and `MasterDatasetKey` as strings shared by linked copies. PM-012 holds the required `LocalDatasetKey` string. The Windows adapter treats the Entra object ID as canonical GUID text. It never writes the Local link. The server must independently verify the Owner for each operation.

| Boundary | Input | Result and behavior |
| --- | --- | --- |
| `IAuthenticationAdapter.GetAccounts` | Cancellation only | Read cached tenant profiles without network or UI. Return only unambiguous accounts with required string `OwnerKey` and optional display string `Username`. |
| `IAuthenticationAdapter.SignIn` | Nullable string `expectedOwnerKey` | Explicit user action opens the system browser with account selection. Null permits new selection. A linked Local must supply its original Owner. Return the verified account, without credentials. |
| `IAccessTokenProvider.AcquireAccessToken` | Required string `ownerKey` | Select one matching profile and call `AcquireTokenSilent`. Return a nonempty access token without the Bearer prefix to the Master transport only. No UI, manual refresh button or application-managed expiry timer. |

Both interfaces live in `Security.Contracts.Authentication`. Windows DI resolves both to the same singleton `AuthenticationAdapter` in `Adapter.WinUi`. The internal `IAuthenticationSettingsLoader` reads and validates configuration on demand. `AuthenticationSettings` contains data only. The previous `ITokenStoreAdapter`, `TokenStoreScope`, Windows implementation and DI registration were removed. Earlier token-store entries are historical.

- Missing or ambiguous account, or an MSAL interaction requirement, raises `AuthenticationRequiredException`. A conflicting verified identity raises `OwnerMismatchException`. Cancellation propagates as `OperationCanceledException`. Do not automatically start a browser on any of these paths.
- MSAL.NET and Microsoft.Identity.Client.Extensions.Msal 4.94.0 manage renewal and persistence. The adapter verifies persistence and registers the user cache lazily. Windows DPAPI protects it under the current Windows user. No plaintext fallback or per-Local credential file.
- Cache file `%LOCALAPPDATA%\DoubleEntryHomeBookkeeping\Authentication\<partition>\accounts.cache`. The partition is the uppercase hex SHA-256 digest of UTF-8 fields separated by LF in this order, starting with the normalized uppercase installation directory, absolute Master URL, authority, desktop client ID, delegated scope. A different destination uses a different cache. The hash separates configurations. DPAPI supplies protection.
- [Windows host configuration](../../backend/Dehb.WinUi/appsettings.json) supplies `Master:Address` (the Function App base HTTPS URL below, with trailing slash), `Entra:AuthorityHost` = `dehbcustomers.ciamlogin.com`, `Entra:TenantId`, `Entra:DesktopClientId` and `Entra:Scope` (full delegated URI below). No password, client secret, Function Key, user email or token belongs in configuration.
- WinUI uses the registered authentication adapter for account selection and silent token acquisition. Its Master adapter still invokes the services in process. Azure Functions validate the caller separately. Remote client integration and entitlement policy remain separate work.

#### Azure development configuration — 2026-12-23

This is a dev snapshot. Sources are the user's portal screenshots, deployment output and Postman results, the repository and read-only Azure CLI inspection under DEHB Developer. The CLI confirmed the dev resources, permissions, app settings and Easy Auth policy. It could not read `rg-dehb-identity`. External tenant creation and portal choices below come from the supplied setup evidence. The two successful live logins independently exercised the resulting registration and delegated grant. No secrets or personal source IPs are recorded.

**Directories and administration**

| Item | Recorded configuration |
| --- | --- |
| Resource directory | Workforce, Default Directory, `genavlgmail.onmicrosoft.com`, tenant `e2dfc11e-3d11-41e6-8794-29f5721d1f67` |
| Azure subscription | `Azure subscription 1`, `d7c9d693-b7a8-430d-91fe-345891a58f79`. The existing subscription remains associated with the Workforce directory. |
| Dev resources | `rg-dehb-dev`, Poland Central. Main account has subscription Owner. DEHB Developer has Contributor on the resource group and Storage Blob Data Contributor on `stdehbdev`. |
| Customer directory | Microsoft Entra External ID, External tenant `DEHB Customers`, `dehbcustomers.onmicrosoft.com`, tenant `2daae58b-53f2-4a9c-8fda-4d570cbaaa9a`, country Poland |
| External ID billing link | Existing subscription selected with `rg-dehb-identity` in Poland Central, monthly active users (MAU). No second subscription was created. Pricing and DEHB customer subscriptions remain separate under Q-18. |
| Administrative split | Main account on the host handles tenant administration, admin consent and RBAC grants. Developer on the VM handles dev resources and deployment. Contributor alone did not authorize `Microsoft.Authorization/roleAssignments/write`. The legacy Azure AD B2C directory `GenaAdDir` is outside DEHB. |

**External ID and application registrations**

| Setting | Value |
| --- | --- |
| User flow | `DEHBSignUpSignIn`, self-service sign-up enabled, Email one-time passcode, collect and verify Email Address, register member, no extra attributes required. Associate DEHB Desktop with this flow. |
| DEHB Master API | Single tenant, Application (client) ID `4f79dad8-9931-433b-8aaf-a6a5b2fdf795`. Application ID URI `api://4f79dad8-9931-433b-8aaf-a6a5b2fdf795`. No interactive redirect required for the resource API. |
| Expose an API | Enabled delegated scope `api://4f79dad8-9931-433b-8aaf-a6a5b2fdf795/Master.Access`, Admins only, display name `Access DEHB Master API` |
| DEHB Desktop | Single tenant public client, Application (client) ID `13de385e-53a5-47e2-990d-3da75510ba28`. Mobile and desktop applications, redirect `http://localhost`, system browser, authorization code with PKCE S256. |
| Desktop API permissions | DEHB Master API → delegated `Master.Access`, admin consent granted for DEHB Customers. The default Microsoft Graph `User.Read` was removed from the configured Desktop permissions. |
| Desktop authority | `https://dehbcustomers.ciamlogin.com/2daae58b-53f2-4a9c-8fda-4d570cbaaa9a`. Discovery appends `/v2.0/.well-known/openid-configuration`. |
| Expected v2 issuer | `https://2daae58b-53f2-4a9c-8fda-4d570cbaaa9a.ciamlogin.com/2daae58b-53f2-4a9c-8fda-4d570cbaaa9a/v2.0` |

The portal's Run user flow test returned an authorization code to localhost. Without a listening desktop process the browser reported a refused connection. That test demonstrated registration and redirect only. The subsequent MSAL tests completed the code exchange. A generated UPN or display name such as `unknown` is not an Owner identifier.

**Function App and network**

- `func-dehb-master-dev` runs on Linux Flex Consumption FC1, plan `ASP-rgdehbdev-8036`, .NET isolated 10.0, 2048 MB per instance, maximum 100 instances. Base URL is `https://func-dehb-master-dev-c6fjdfb2dbgycveu.polandcentral-01.azurewebsites.net/`.
- Public network access enabled. Main site and SCM each have an Allow Any IP rule. The HTTP endpoint is reachable beyond the developer's IP. HTTPS only, minimum TLS 1.2, FTPS only. VNet integration controls outbound connectivity to storage.
- `vnet-dehb-dev` uses `10.0.0.0/16`. Integrated subnet `snet-functions` uses `10.0.0.0/24`, delegation `Microsoft.App/environments` and service endpoint `Microsoft.Storage`.
- Both storage accounts use StorageV2, Standard_LRS, HTTPS only, TLS 1.2 minimum and anonymous Blob access disabled. Public network access is enabled with firewall default Deny, AzureServices bypass, the integrated subnet, one explicit IP rule per account and no private endpoints. Consult Azure for the current IP values. Network access does not confer Blob data permissions.

**Storage and deployment**

The Function App uses a system-assigned managed identity in the Workforce tenant, principal ID `616c0417-972d-46a8-9840-56c54b01e5ce`. This identity is separate from the Desktop registration, API registration and customer Owner.

| Purpose | Resource and scope | Verified settings |
| --- | --- | --- |
| Functions host and deployment | `stdehbfuncdev`, Storage Blob Data Owner at storage-account scope | Shared Key remains enabled at account level. Host and deployment use identity. Blob soft delete disabled. |
| Deployment package | `https://stdehbfuncdev.blob.core.windows.net/app-package-func-dehb-master-dev-92eb4f8` | `functionAppConfig.deployment.storage.type = blobContainer`, authentication `SystemAssignedIdentity`, no connection-string setting reference |
| Application data | `stdehbdev` → `dehb-databases`, Storage Blob Data Contributor at this container only | Private container, Shared Key disabled, Blob and container soft delete enabled for seven days. The developer's separate account-wide data role does not extend the Function App's scope. |

The initial deployment configuration command reported an RBAC write failure. Subsequent resource inspection confirmed the identity setting and the separately granted role. The host key-list check exited with code 0 without printing keys. The final settings exclude `AzureWebJobsStorage` and `DEPLOYMENT_STORAGE_CONNECTION_STRING`. Keep local development settings out of Azure publishing.

**Function App environment variables**

| Name | Verified dev value |
| --- | --- |
| `AZURE_TOKEN_CREDENTIALS` | `ManagedIdentityCredential` |
| `AzureWebJobsStorage__accountName` | `stdehbfuncdev` |
| `blobStorage__StorageUri` | `https://stdehbdev.blob.core.windows.net/dehb-databases` |
| `Entra__TenantId` | `2daae58b-53f2-4a9c-8fda-4d570cbaaa9a` |
| `Entra__ApiClientId` | `4f79dad8-9931-433b-8aaf-a6a5b2fdf795` |
| `Entra__DesktopClientId` | `13de385e-53a5-47e2-990d-3da75510ba28` |
| `WEBSITE_AUTH_AAD_ALLOWED_TENANTS` | `2daae58b-53f2-4a9c-8fda-4d570cbaaa9a` |


**Function App Authentication and HTTP authorization**

| Layer | Effective configuration |
| --- | --- |
| App Service Authentication (Easy Auth) | Enabled, runtime `~1`, HTTPS required. Microsoft provider, External configuration. Require authentication, return HTTP 401, no excluded paths. Token store disabled. No client secret setting. |
| Microsoft identity provider | Client ID and sole allowed audience both equal `Entra__ApiClientId` (API GUID). Issuer is the Expected v2 issuer above. Allowed tenant is DEHB Customers. |
| Additional checks | `defaultAuthorizationPolicy.allowedApplications` contains only the DEHB Desktop client ID. No user or group allowlist in `allowedPrincipals`. This client restriction does not establish dataset ownership. |
| Functions worker | `UseWhen` selects HTTP triggers. [MasterAuthentication](../../backend/Master.Azure/Authentication/MasterAuthentication.cs) independently verifies the Bearer JWT against trusted signing keys (RS256), issuer, audience, lifetime with zero clock skew, `ver = 2.0`, expected `tid` and nonempty GUID `oid`. Require `azp` equal to the Desktop client ID and an exact `Master.Access` entry in the space-separated `scp` list. |
| Smoke endpoint | `POST /api/storagesmoketest`, `AuthorizationLevel.Anonymous` removes the Functions key requirement. Both authentication layers remain active. Write a unique `test/{Guid:N}.txt` without overwrite, read and compare, then attempt deletion in `finally`. Success reports `success` and the generated `blob` name. |

#### Verification record

| Test | Result | Limits |
| --- | --- | --- |
| Azure deployment and Postman, 2026-12-22 | Earlier deployment required Bearer plus Function Key. After redeployment without a key requirement, OAuth 2.0 returned 200 and No Auth returned 401. The same pair passed while Easy Auth temporarily allowed anonymous requests, exercising worker enforcement. CLI confirmed restoration of Require authentication. | Tests authenticated Blob access. Master ownership, paid entitlements and cross-Owner isolation remain untested here. |
| Windows local tests, 2026-12-23 | 20 tests passed across `UnitTests.WinUi`. Authentication coverage with a simulated provider and real MSAL and DPAPI included account selection, differing home and tenant IDs, mismatch, cancellation, offline behavior, near-expiry renewal, rejected refresh, cache loss or corruption and destination changes. | Local tests establish adapter behavior independently of External ID session policy. |
| Remote `SignInAccount`, 2026-12-23 | Two separate Windows processes completed interactive sign-in against DEHB Customers. The persistent test cache grew from zero accounts to one and then two. | The test host uses its own installation path and cache partition. |
| Remote `VerifyTwoOwners` | After restart, silent acquisition succeeded in order A → B → A. The test validated signature, issuer, tenant, audience, version, client, scope and Owner. For both accounts `HomeOwnerId.ObjectId`, `TenantProfile.Oid` and validated `oid` matched. | Equality was observed for these two accounts only. Keep tenant-profile matching. The test validates tokens locally without calling the deployed API. |
| Remote forced renewal | A separate MSAL client using the same test cache called `WithForceRefresh(true)` for each account. Both reported `TokenSource.IdentityProvider`. The adapter then silently acquired valid tokens for both without browser interaction or OTP. | This establishes renewal while the session was recent. It does not measure idle lifetime. |
| Remote `VerifyCacheLoss` | A temporary copy yielded both accounts. Removing only that copy produced an empty account list and `AuthenticationRequiredException` on silent acquisition. The original cache was retained. | Recovery of a linked Local through Setup remains untested. |

**Pending 48-hour idle check**

The last recorded `VerifyTwoOwners` log write was 2026-12-23 00:50:36 UTC. Use 2026-12-25 00:51 UTC or later for the first retry, assuming no intervening renewal. This idle check supersedes the proposed intermediate refreshes for these accounts. Preserve the same Windows user, Debug output path, configuration and test cache. Avoid sign-in, refresh or cache cleanup during the interval.

Run the explicit Remote test from `backend/` in PowerShell.

```powershell
dotnet test IntegrationTests.WinUi --artifacts-path "$env:LOCALAPPDATA/DEHB/MsalAuth" --filter "FullyQualifiedName=IntegrationTests.WinUi.Authentication.DesktopAuthenticationTests.VerifyTwoOwners" --logger "console;verbosity=normal"
```

Record the first silent result per Owner separately from forced refresh. Distinguish a cache hit, successful renewal, interaction required and connectivity failure. Mark any account the test did not reach as untested. Record any later user-initiated browser sign-in and OTP prompt separately. Never record authorization codes, tokens or cache contents.

**Acceptance scenarios for review**

- A valid token for Owner A plus valid Master and Local keys for Owner B must disclose no B data and cause no changes. Reject a Local key from another Master of A, or an inactive or unknown key, without changing batches or acknowledgements.
- Reject invalid API tokens. If silent acquisition fails and sign-in is cancelled, preserve pending work. A different account, even with a reused email, cannot resume the original registration. Account authentication has no separate 90-day DEHB renewal. Synchronization also requires a valid Local registration under BR-041.

### 2. Subscription lifecycle - deferred review

**Billing discussion (Q-18) — deferred.** Customer subscription management is planned for v2. The dev tenant uses the existing subscription link recorded above. Review MAU pricing, how usage and costs are attributed across environments, and how DEHB customer payment status would drive cloud entitlements. No billing integration or subscription change is specified.

**Agreed product direction.** Freemium without a trial. All local operations are free. Normal Master operations require a paid subscription. Preserve existing local data when cloud access ends.

The [Setup / Databases architecture](#setup-databases-handoff) covers the approved Local and Master lifecycles, including offline Disconnect and discovery of deletion at the next synchronization.

**Subscription expiry proposal.** Suspend synchronization and new Masters immediately. Keep local work available. During a proposed 30-day retention period allow renewal, final download and deletion by the verified Owner. Afterward schedule automatic Master deletion. Confirm timing, notification, recovery, snapshot and soft-delete policy separately. This proposal is distinct from per-Local authorization expiry.

**Candidate named constants.** Values are discussion defaults pending subscription and quota review. No trial limits apply.

| Limit | Candidate value |
| --- | --- |
| Active Masters per paid Owner | 7 |
| Local registrations per Master | 10 |
| Single Master database size | 100 MB |
| Total storage per Owner | 500 MB |
| Synchronization requests per Owner | 10 per minute |
| Master creation attempts per Owner | 10 per day, revised from 10 per hour |
| DEHB registration attempts per IP | 5 per hour and 20 per day |
| Retention after subscription expiry | 30 days |

Separate concurrent resource quotas from request limits. Decide counting windows, retry deduplication, storage accounting and exceptions for shared IP addresses. DEHB limits cover only requests that reach DEHB. External ID sign-up has separate controls. Consider per-Owner metadata in Blob Storage with concurrency control, reservations and failure recovery. The storage layout, billing integration, limits and enforcement mechanisms remain open.

## Diagnostic logging — 2027-01-01

[DEHB diagnostic logging](../implementation/roslyn-logging.md) records the version 1 decisions for Roslyn instrumentation, severity, correlation, runtime configuration and host-specific destinations under BR-043 and NFR-005.

WinUI, the local Web API and Master.Azure use [manual logging at entry points](../implementation/roslyn-logging.md#manual-logging-in-entry-points). Automatic Roslyn instrumentation of the Business layer and DAL is deferred to the final implementation stage.

WinUI and the local Web API write application diagnostics to daily JSON Lines files. Each host reads its log directory and explicitly runs cleanup once at startup. Severity thresholds default to Warn and reload without restarting the host or repeating cleanup.

## Setup contracts — local Windows release, 2026-12-13

**Legacy reference only.** This section describes the earlier local-test host, including its session key, retry and locking rules. For redesigned Setup use the opening Databases contracts, UC-002-05 and Client exclusion above. A new ConnectLocal call does not reuse an uninstalled identity.

- Draft 0.277 consolidates the Setup decisions for BRD 0.242 (BR-001–004, BR-017, BC-001/002 and FR-001/002). Earlier credentials-first flows and proposed Setup payloads are historical. The user authorized implementation of local Setup on 2026-12-13.

### Scope and startup behavior

- Confirmed 2026-12-12 — Business.Impl implements ICurrencyCatalogService with independent DI registration. The future Azure Functions host can register the catalog without LocalDb or other Business services.
- Confirmed 2026-12-13 — Under BR-003, if CreateMaster succeeds but RegisterLocal or Download fails, preserve the Master and reopen Setup without preselection or automatic retry. The user selects a Master manually. Pass MasterId through operation parameters only until Download succeeds. Do not retain it in client settings or session state or expose CreatedMasterId on ILocalSetupService. After installation, read the identity from SystemConfig.MasterDatasetKey.
- Future scope, recorded 2026-12-13 — Extend MasterInfo and the Setup list with the Master creation date in a future release. The current contract exposes only Id.
- Confirmed 2026-12-13 — Business.Models.Exceptions owns IncompatibleSchemaException alongside MasterBusyException and InvalidSyncBatchException.
- Confirmed 2026-12-13 — If the selected Master has an incompatible schema, prompt the user to update the application and return to the Master list. Setup does not initiate an update.
- Confirmed 2026-12-13 — RegisterLocal checks Master schema compatibility before registration. On mismatch, throw IncompatibleSchemaException and leave Master unchanged, including registration metadata.
- Confirmed 2026-12-13 — Setup and Synchronization share IncompatibleSchemaException. ExpectedVersion (required int32) is the schema version supported by the running component. ActualVersion (required int32) is the schema version read from the database.
- Confirmed 2026-12-12 — Under BR-002, GetStartupState throws IncompatibleSchemaException for an unsupported LocalDb schema before interpreting version-specific configuration. Preserve LocalDb, display an incompatibility message and block startup without entering Setup. This exception leaves StartupState unchanged. The fixed-schema release performs no migration or Update.
- Current scope: shared Setup business behavior and Windows UI; unauthenticated local Master testing under `C:\Server`, fixed schema, independent installations. Azure Setup, Update (owned by Setup) and Diagnostics (owned by Synchronization) are future scope.
- Existing reusable technical context: Master folder layout `Master_<MasterDatasetKey>/master.db` with revision snapshots; lowercase database filenames; installation-specific `DataAccess:LocalDirectory` with `local.db` and `candidate.db`; existing registration/download/installation/acknowledgement concepts. This clarification does not change those established storage contracts.

### Service boundaries and session identity

- Confirmed 2026-12-13 — At the start of a Setup session the client generates one nonempty LocalDatasetKey (string). Pass that same key to every Create and Connect attempt, including retries after failure or cancellation and selection of a different Master. No per-Master mapping or persistent Setup-resume file is needed. After an application restart, generate a fresh key only if LocalMissing or LocalCorrupted starts a new Setup session. An installed LocalDb retains its LocalConfig.LocalDatasetKey.
- Confirmed module boundaries, 2026-12-12 — Combine client Setup and synchronization in Synchronization.Contracts and Synchronization.Impl. Keep ILocalSetupService and ISynchronizationService separate. Both flows reuse internal download, candidate installation and acknowledgement logic. Setup initializes fresh Local settings without requiring a healthy existing LocalDb. No separate public ILocalDownloadService or IMasterSetupAdapter is required.
- Extend the existing IMasterAdapter in Synchronization.Contracts with GetMasters, CreateMaster and RegisterLocal. The in-process LocalMasterAdapter routes those operations to IMasterSetupService and retains Synchronize, Download and Acknowledge on IMasterService. Keep both Master services in Master.Contracts and Master.Impl with distinct responsibilities. The client calls through the adapter. Azure Functions transport remains deferred. Existing authorization checks for synchronization remain unchanged.
- Confirmed 2026-12-12 — During implementation, retire the obsolete IStartupService and startup DTOs and remove Setup.Contracts and Setup.Impl. Retire the separate ILocalConfigService and ISystemConfigService contracts. Business owns Settings. Implement ISettingsService in a separate iteration after Setup. GetSettings (OP-071) returns the existing ConfigurationInfo (DTO-035). SaveSettings (OP-072) saves only editable Local settings atomically. Administration is reserved for future user and dataset management. This requirements revision does not remove source files.
- Confirmed 2026-12-12 — Extend the internal IDownloadOperation with a separate initial Setup method. Keep the existing synchronization entry point and share the download, validation, preparation and installation logic within one implementation. Initial Setup must work without reading a healthy existing LocalDb. The caller acknowledges the actual installed revision after successful installation.
- SVC-001 (ILocalSetupService) coordinates Create and Connect through installation and acknowledgement. SVC-014 (IMasterSetupService) owns discovery, creation and registration. The existing IMasterService retains Download and Acknowledge. See the operation table for OP-001, OP-003/004 and OP-076–079.
- Confirmed 2026-12-12 — Exchange.Models owns MasterInfo and CreateMasterParam. IMasterAdapter and IMasterSetupService share these definitions directly. This agreement is specific to these Setup DTOs and leaves the existing synchronization DTO mappings unchanged. Synchronization.Contracts owns the client-only CreateLocalParam, StartupState and SetupStage.
- Confirmed 2026-12-12 — Business.Contracts owns CurrencyProfile and ICurrencyCatalogService. Master.Impl references Business.Contracts to resolve base currency details from the catalog.
- Confirmed 2026-12-13 — IMasterStorageOperation uses `IStorageProcessor.List` with the search pattern `Master_*/master.db` for folder and Azure storage. The Master module accepts only names with exactly two path segments matching `Master_<MasterDatasetKey>/master.db`, validates the identity and maps it to MasterInfo. Snapshot files do not match the pattern.
- Confirmed 2026-12-13 — Use IStorageProcessor.Write with a caller-owned Stream for all publication. CreateMaster uses overwrite = false. RegisterLocal, Synchronize and Acknowledge use overwrite = true for master.db. Synchronize also uses overwrite = true for snapshots. MasterStorageOperation owns the working file path and opens the source stream. Both storage providers must publish each object atomically.

### Startup checks and local workflow

- Confirmed startup result: GetStartupState returns an enum with LocalAvailable, LocalMissing and LocalCorrupted. Open an existing LocalDb in SQLite ReadWrite mode without automatic file creation. A missing file yields LocalMissing. GetStartupState checks only the local file and required configuration, without changing data, contacting Master or starting synchronization. For a readable LocalDb, require exactly one SystemConfig row and exactly one LocalConfig row. LocalDatasetKey is required. Standalone Locals may omit both MasterDatasetKey and OwnerKey. An OwnerKey requires a MasterDatasetKey. Reject empty or whitespace-only identifiers. A missing or duplicate configuration row or an invalid key yields LocalCorrupted. File-lock and permission failures propagate as exceptions rather than LocalCorrupted. Retained synchronization batches allow ordinary startup. Enum numeric values remain unspecified; these states are not persisted by this decision.
- Confirmed execution model: all operations on both Setup service contracts are asynchronous and accept CancellationToken, including GetStartupState. This supersedes the earlier synchronous-startup-check proposal. This decision applies to Setup and does not change ordinary Business catalog operation contracts. Cancellation remains cooperative and UI waits for operation completion before closing progress.
- Confirmed progress contract: Local Create and Connect receive IProgress<SetupStage>. Stages are CreatingMaster, RegisteringLocal, Downloading, PreparingLocal, InstallingLocal and Acknowledging; Connect skips CreatingMaster. These are service-originated progress notifications; actual operation completion determines the result. Enum numeric values remain unspecified. Preserve the existing UI-blocking and handled-cancellation behavior.
- Confirmed separation: CreateMaster receives MasterId, BaseCurrencyId, AmountPrecision and RatePrecision; it does not receive LocalDatasetKey or register a Local. BaseCurrencyId identifies the permanent currency catalog entry; Name/Symbol are not passed. RegisterLocal receives MasterId and LocalDatasetKey. ILocalSetupService uses the caller-supplied LocalDatasetKey, generates MasterId only for Create and coordinates CreateMaster -> RegisterLocal -> Download -> preparation -> installation -> acknowledgement; Connect skips CreateMaster.
- Confirmed operation results, 2026-12-09: Both GetMasters operations return IReadOnlyList<MasterInfo> sorted by Id in ascending order. MasterInfo contains only Id. Successful enumeration with no matching Masters returns an empty list. Root-access failures still raise exceptions. CreateMaster returns no data; normal completion means Master creation/publication succeeded, and errors propagate as exceptions. RegisterLocal returns the current Master revision observed after registration or recognition of an idempotent repeat; the latter does not increase revision. The Local flow supplies this returned revision as Download.MinimumRevision. Download may return a newer revision; installation and acknowledgement use the actual downloaded revision, following the existing Download contract. RegisterLocal returns canonical int64 directly, without a result wrapper; remaining DTO field types are specified separately.
- Setup identity types (2026-12-23). MasterInfo.Id, MasterId and LocalDatasetKey are required strings. BaseCurrencyId remains a Guid. Newly generated keys default to UUID strings. Accept composite keys without parsing them as UUIDs. A Master key must fit a single safe directory name component.
- Confirmed 2026-12-12 — At the start of each Create or Connect, repeat GetStartupState before any setup side effects. Reject LocalAvailable and preserve the existing LocalDb. A failed access check does not authorize replacement.
- Confirmed 2026-12-12 — If Download fails or is cancelled after RegisterLocal succeeds, retain the registration on Master without automatic removal. It remains unacknowledged until successful installation and Acknowledge. Before installation, return to Setup as specified in BR-003.
- Confirmed 2026-12-12 — The Windows Master list and creation popups use fixed dimensions from the appearance JSON sections setupMasterList and setupMasterCreate respectively. Each section contains width and height.
- Create and Connect return Task without a result DTO. Successful completion includes Acknowledge. On an exception from either operation, the Windows UI calls GetStartupState again after the operation finishes. LocalMissing or LocalCorrupted returns to Setup for manual selection. For LocalAvailable, open the workspace and display any post-installation error. The next ordinary synchronization acknowledges the installed revision. Never repeat registration or discard an installed LocalDb because a call failed. If the check itself fails, apply the startup access or incompatibility rules.
- Confirmed 2026-12-13 — ILocalSetupService.Create accepts CreateLocalParam with LocalDatasetKey, BaseCurrencyId, AmountPrecision and RatePrecision. ILocalSetupService.Connect takes MasterId and LocalDatasetKey as separate arguments. Both operations also take progress and cancellation as separate arguments. CreateMasterParam contains MasterId, BaseCurrencyId, AmountPrecision and RatePrecision only. All identity and precision fields are required. AmountPrecision and RatePrecision are integers from 0 to 4 inclusive with defaults of 2 and 4 respectively.
- Confirmed 2026-12-13 — Both flows pass MasterId and the session LocalDatasetKey directly to RegisterLocal before Download. Registration is scoped to the selected Master. A repeat on the same Master reuses its registration. A different Master maintains its own registration for that key.

### Master creation and publication

- Confirmed initialization strategy, 2026-12-09: generate a template database from schema/initial-data SQL scripts during release preparation; create each Master by copying that template and customizing its data. Scripts remain the source of the template; do not manually maintain a divergent template schema. The template belongs to and is distributed with the Master component: in-process for folder testing, with Azure Functions in the future production version.
- Confirmed template contents, 2026-12-10: schema and the six root groups only. After copying, create SystemConfig, the selected base currency, its initial CurrencyRate and the rebalancing account in one transaction, using the requested Master identity and precisions. Resolve BaseCurrencyId in the bundled catalog. Copy Id, Code, EnglishName and Symbol, set Name to Code and set the initial rate to 1 under PM-004 (confirmed 2026-12-12). Do not include a placeholder currency, test data, Local registrations or synchronization history in the template. Preserve established fixed root/currency/account identities. For both the initial base Currency and the Rebalancing account, set Order = 0, IsFavorite = true, EditRevision = 0, DeleteRevision = null and ModificationType = None (confirmed 2026-12-12). These defaults apply to Master initialization only.
- Local test release template location, 2026-12-10 (see the Windows installation layout for the redesigned Setup filename): `Assets/master-template.db` in the Master component deployment, resolved relative to the application directory, not the process working directory. If the template is absent, corrupted or has an incorrect schema version, CreateMaster fails without executing SQL scripts as a fallback and without publishing a new Master. SQL scripts are release-preparation input, not a runtime recovery path.
- Confirmed retry contract: CreateMaster and RegisterLocal are idempotent for the same identities and parameters. Repeating an already completed operation returns success without duplicate creation or registration. Reusing the same identity with different parameters returns an error. This does not authorize overwriting existing Master content or resetting registration acknowledgement state.
- Confirmed CreateMaster retry evidence, 2026-12-10: locate the existing Master by MasterId and compare its immutable configuration BaseCurrencyId, AmountPrecision and RatePrecision with the request. A matching existing Master satisfies the idempotent call; a mismatch fails without mutation. Do not store a separate creation receipt. An unreadable existing Master cannot establish a matching successful creation and must not be overwritten as a retry.
- Confirmed CreateMaster locking, 2026-12-10: acquire the Master lock keyed by MasterId before checking destination existence and retain it through creation/publication, preventing duplicate concurrent creation for the same identity within the configured lock provider's coordination scope. Release it after reaching a consistent completion/failure state. Reuse the same provider as the existing Master operations; this does not change the recorded in-process versus cross-process limitations.
- Confirmed Master discovery, 2026-12-10: GetMasters includes only folders matching `Master_<MasterDatasetKey>` that contain `master.db`. Do not open/validate each database while listing; usability is checked by Connect. A final folder without master.db is not yet a listed Master. If a selected database disappears or is found unusable later, preserve the existing Connect error behavior.
- Confirmed existing-destination handling, 2026-12-10: if the target Master folder already exists but master.db is absent or unusable, fail CreateMaster without automatically deleting or overwriting that folder. Successful existing Masters use the idempotency check above. Cleanup of newly created resources remains limited to the failed attempt's own incomplete resources.
- Confirmed 2026-12-13 — Setup and Synchronization share the Master working path `<GetTempDirectory()>\Master_<MasterDatasetKey>\master.db`. CreateMaster copies the template there. RegisterLocal, Synchronize and Acknowledge download the existing Master there. All use the single-key CreateMaster / CloseMaster pair on IUnitOfWorkFactory. Master-side Download retains its isolated `<GetTempDirectory()>\Download_<RequestGuid>\master.db` copy and the directory overloads for both flows. Local uses CreateLocal and CreateCandidate. Neither Master overload opens persistent storage directly.
- Close the initialized working copy before publishing it to `C:\Server\Master_<MasterId>\master.db` without overwrite. If the working directory is on another volume, stage the complete file under a unique temporary name on the destination volume before the final atomic move. Only the completed destination is discoverable.
- Confirmed identity mapping, 2026-12-10: name the Setup argument LocalDatasetKey (formerly called LocalId in this discussion); it remains a client-generated string in the new contract. Use the same string in LocalConfig and LocalRegistration. Keep LocalConfig.Id and LocalRegistration.Id as separate row Guid identities under PM-012/014; neither primary key is replaced by the shared LocalDatasetKey.

### Registration, download and recovery

- Confirmed initial Local download: reuse the existing candidate download, validation/preparation, installation and acknowledgement flow: `candidate.db -> validation/preparation -> local.db -> acknowledgement`. Before a new Setup download, use ICleanDataFilesCommand to remove any stale candidate.db and its SQLite auxiliary files from a previous failed attempt. This cleanup applies only to the candidate. Do not introduce a separate Setup file-copy mechanism. For a new Local, initialize LocalConfig with its defaults and the generated LocalDatasetKey, including after corruption; do not read configuration from the damaged LocalDb. The ordinary synchronization rule that preserves an existing healthy LocalConfig remains unchanged.
- Confirmed 2026-12-12 — RegisterLocal publishes registration metadata only in master.db. A new LocalRegistration starts with SyncRevision = 0 and SyncDateTime = null. After successful Local installation, Acknowledge records the installed revision and UTC acknowledgement time under PM-014. Acknowledging revision zero sets the timestamp even though SyncRevision remains zero. Neither a new registration nor an idempotent retry increments CurrentRevision or creates or rewrites a snapshot. The first registration leaves a new Master at revision zero. This supersedes the earlier registration-driven revision rule.
- RegisterLocal holds the synchronization Master lock from the registration check through the update and publication of master.db. The configured provider retains its existing coordination scope.
- Confirmed registration result type: RegisterLocal returns the revision directly as long (canonical int64), without a separate result DTO. The value is the current Master revision observed after registration or idempotent recognition, used as Download.MinimumRevision.
- Confirmed 2026-12-12 — Initial Setup and ordinary synchronization follow the same Download and Acknowledge rule. Download selects the latest published revision observed when reading Master, subject to MinimumRevision. A newer publication during transfer does not invalidate the selected snapshot. Acknowledge the actual installed revision even when Master has advanced. Preserve the existing upper-bound and monotonic acknowledgement checks. No forced repeat Download solely because Master advanced.
- Existing filesystem convention for folder-based GetMasters: use ISharedContext.DirectoryService for directory operations and ISharedContext.FileService for file operations, following GL Dev CSharp Shared. Keep folder enumeration on the Master side.
- On acknowledgement failure after installation, preserve the installed LocalDb, show the error and open Ledger. The next ordinary synchronization uses the existing registration and installed revision.
- Confirmed 2026-12-12 — Use the existing IInstallCandidateCommand for Setup installation. After successful candidate preparation, Move candidate.db to local.db when the destination is absent. Use Replace when the existing LocalDb is critically corrupted. Preserve the guard against overwriting a healthy LocalDb.
- Confirmed 2026-12-12 — After successful Setup, continue into the application without a restart. Dispose the Setup DI scope and create a fresh DI scope for access to the installed LocalDb. Skip automatic startup synchronization for this launch because Setup has just installed the current download. Subsequent ordinary launches follow the configured trigger.

### UI coordination, validation and cancellation

- Confirmed 2026-12-12 — The Windows UI prevents overlapping Setup operations and starts normal synchronization only after Setup has completed. Only the legacy Setup path bypasses SynchronizationGate. The redesigned client shares the gate with Synchronize. The Master publication and registration locks still apply.
- Confirmed 2026-12-13 — Register ICurrencyCatalogService as scoped in Business.Impl and use ISharedContext for file and JSON access. Business, Setup and Master use this catalog without a LocalDb. Load and validate Assets/currencies.json lazily once per application lifetime. Share only immutable catalog data across scopes. Never retain ISharedContext or a scoped service in the application cache.
- Use the public Business.Contracts CurrencyProfile record for both JSON deserialization and catalog results. Map the camelCase JSON names during deserialization. GetAll() returns IReadOnlyList<CurrencyProfile>. GetById(Guid id) returns CurrencyProfile, rejects Guid.Empty with ArgumentException and throws CurrencyNotFoundException for an unknown Id.
- During implementation, replace ICurrencyOperation and CurrencyOperation with CurrencyCatalogService. Preserve catalog validation, remove the duplicate internal CurrencyProfile and retire ISO code lookup. Remove CurrencyService.GetAvailableCurrencies and migrate callers to ICurrencyCatalogService.GetAll(). ICurrencyService.Add accepts Guid currencyId and decimal initialRate and resolves the selected profile through GetById. OP-015 continues to list currencies stored in the current dataset.
- Confirmed 2026-12-12 — Once InstallingLocal starts, Create and Connect ignore user cancellation through completion of installation and Acknowledge. The Windows progress popup disables Cancel throughout InstallingLocal and Acknowledging. A cancellation request during this interval must not interrupt either step or turn successful completion into a cancellation result. Actual installation and acknowledgement failures still follow their respective error and recovery rules.
- Confirmed Master-side input validation, 2026-12-10: reject Guid.Empty for supplied identities, require BaseCurrencyId to exist in the permanent currency catalog, and require AmountPrecision and RatePrecision to be integers in 0–4 inclusive. Perform input validation before creating files or changing database state. Master validates independently of UI validation. Invalid arguments follow the existing exception conventions.
- Confirmed publication cancellation, 2026-12-10: once publication begins, defer cooperative cancellation until the publication sequence reaches a consistent state and the operation releases its lock. Do not delete an already published Master or registration when cancellation is then observed. Process termination and I/O failure are subject to the destination and orphan-file rules.
- Leave orphaned working and staging files after a crash. A new Setup session uses its own temporary directory. Normal cleanup of the current attempt on a handled failure remains unchanged.
- Confirmed 2026-12-12 — Use existing exception conventions for invalid input, missing Master, conflicting parameters, file access and database corruption. Cancellation uses OperationCanceledException. Do not introduce a universal SetupError enum. GetStartupState retains its LocalCorrupted result for detected critical LocalDb corruption.
- Confirmed 2026-12-12 — Master validates registration in master.db before Download. Local looks up LocalRegistration in the candidate only when pending batches require receipt validation. Initial Setup has no pending batches and may install an otherwise valid snapshot predating registration. At revision zero, Download uses master.db. Acknowledge only after successful installation.

### Local Setup service signatures

The following signatures define the client contract in Synchronization.Contracts. The Windows UI uses the progress overloads. Both overloads have identical completion, failure and cancellation semantics.

```csharp
public interface ILocalSetupService
{
    Task<StartupState> GetStartupState(CancellationToken cancellationToken);
    Task<IReadOnlyList<MasterInfo>> GetMasters(CancellationToken cancellationToken);
    Task Create(CreateLocalParam param, CancellationToken cancellationToken);
    Task Create(CreateLocalParam param, IProgress<SetupStage> progress, CancellationToken cancellationToken);
    Task Connect(string masterId, string localDatasetKey, CancellationToken cancellationToken);
    Task Connect(string masterId, string localDatasetKey, IProgress<SetupStage> progress, CancellationToken cancellationToken);
}
```

IMasterAdapter and IMasterSetupService share the following Setup operations. The adapter also retains the existing synchronization operations.

```csharp
Task<IReadOnlyList<MasterInfo>> GetMasters(CancellationToken cancellationToken);
Task CreateMaster(CreateMasterParam param, CancellationToken cancellationToken);
Task<long> RegisterLocal(string masterId, string localDatasetKey, CancellationToken cancellationToken);
```

The current scope covers local folder storage. Azure transport, Update, Diagnostics and Master creation date remain deferred. Existing partial publication and crash handling rules apply.

### Local implementation notes — 2026-12-13

- The Windows host registers AddMasterSetup alongside AddMasterModule. AddBusinessModule includes AddCurrencyCatalog. The Local service and adapter use the existing synchronization registrations.
- Setup calls IInstallCandidateCommand.InstallInitial(bool replaceCorrupted) after a second eligibility check. It never opens the damaged Local to complete a journal. Ordinary synchronization continues to use Install with both databases available.
- The database version comes from SQLite user_version (5). The synchronization envelope retains its existing SchemaVersion (1) and FormatVersion (2).
- Regenerate the packaged template from the repository root with `node backend/tools/build-master-template.mjs` using Node.js 24 when the schema or root seed changes. A fresh Windows distribution includes the template and currency catalog without local.db.

**Local test decision, 2026-10-22.** The in-process baseline retained registrations indefinitely. For redesigned Setup, BRD 0.262 BR-041 expires a registration after more than 90 days of inactivity. BR-042 preserves the Local and its edits. Microsoft Entra External ID separately manages cloud token lifetimes under BR-005.

## Document Control and BRD Reference

- Revision 0.322, 2027-01-01 (Draft) - Apply the seven-day local log window once at startup as requested in BRD 0.269. Daily file rotation continues during long sessions.

- Revision 0.321, 2027-01-01 (Draft) - Record the configurable diagnostic directory for both local hosts. The requesting user selected local file logging with a default Logs subdirectory. BR-043 and NFR-005 remain unchanged.

- Revision 0.320, 2027-01-01 (Draft) - Retry storage cleanup for Expired Masters and record Purged only after all managed files have been removed.

- Revision 0.319, 2027-01-01 (Draft) - Use one GetLocals contract for WinUI and the local Web API. Return usable Locals and unavailable files together.

- Revision 0.318, 2027-01-01 (Draft) - Add per-file discovery results, access warnings, command availability and Retry in the Windows Databases panel.

- Revision 0.317, 2027-01-01 (Draft) - Record recovery after an unacknowledged installation expires, a new Enable after Disconnect and discovery with an inaccessible Local.

- Revision 0.316, 2027-01-01 (Draft) - Update the Setup handoff at backend commit `605741d`. Record the migration, local test results and recommended work order. Align traceability and recovery notes with the Databases flow, BR-041 and BR-045.
- Revision 0.315, 2027-01-01 (Draft) - Move ILocalSetupService and IMasterAdapter out of the temporary Databases namespaces. Place exchange types in Exchange.Models.Setups and client types, including SetupStage, in Synchronization.Contracts.Services.LocalSetups.
- Revision 0.314, 2027-01-01 (Draft) - Close TD-004. Both storage providers expose a single cancellable `Acquire` operation for the Owner lock.
- Revision 0.313, 2026-12-30 (Draft) - Track simplification of IStorageLockFactory after legacy Master support is removed (TD-004).

- Revision 0.312, 2026-12-29 (Draft) - Serialize all Master service calls per authenticated Owner, including reads and calls targeting different Masters.

- Revision 0.311, 2026-12-29 (Draft) - Align client and server contracts, Attach retry identity, capture timing, command ownership, the shared gate and host transition with the backend review. Record the remaining Reset decision and cloud integration gap.

- Revision 0.310, 2026-12-26 (Draft, DAL and Business) - Document keyed Local selection, Master registry composition and the Download isolation decision in TD-003.
- Revision 0.309, 2026-12-26 (Draft, DAL) - Align Administration and SQLite repository registration.

- Revision 0.308, 2026-12-26 (Draft, DAL) - Resolve Local inline in Business and Reporting. Record the Download directory overload review as TD-003.

- Revision 0.307, 2026-12-26 (Draft, DAL) - Use one SQLite registration for all hosts and resolve the current Local via IUnitOfWorkFactory in Business and Reporting.

- Revision 0.306, 2026-12-25 (Draft, DAL) - Centralize repository creation, caching, EF access and context disposal in UnitOfWork<TContext>.

- Revision 0.305, 2026-12-25 (Draft, DAL) - Implement the administration registry repositories and scoped Azure SQL provider. Advance Local edit time atomically with bookkeeping saves.

- Revision 0.304, 2026-12-25 (Draft, SQL) - Define the fresh SQLite v5 and Azure SQL scripts. Use SystemConfig.CurrentRevision for the installed revision. Complete the database template portion of TD-002.

- Revision 0.303, 2026-12-25 (Draft, Contract review) - Name the client projection returned by GetMasters MasterInfo.
- Revision 0.302, 2026-12-25 (Draft, Contract review) - Name the public Master discovery types MasterPublicInfo and MasterPublicState.
- Revision 0.301, 2026-12-25 (Draft, Contract review) - Rename the three Databases operations to GetCurrentLocal, CreateMaster and ConnectLocal.
- Revision 0.300, 2026-12-25 (Draft, Contract review) - Use installed revision and ordinary idempotent retry for all linked Locals. Remove the proposed status query and separate recovery action.

- Revision 0.299, 2026-12-25 (Draft, Contract review) - Name the edit timestamp captured from the originating Local snapshot LastOriginatorEdit.
- Revision 0.298, 2026-12-25 (Draft, Contract review) - Use UTC by default for Setup and registry timestamps and reserve an explicit suffix for local time.
- Revision 0.297, 2026-12-25 (Draft, Contract review) - Map registry business entities directly and guard lifecycle writes with conditional SQL predicates.
- Revision 0.296, 2026-12-25 (Draft, Contract review) - Rename the administrative Account to Owner. Use OwnerKey for the external string and OwnerId for the internal Guid foreign key.
- Revision 0.295, 2026-12-25 (Draft, Contract review) - Move iterative contract review into the solution. Reconcile the schema and operation details after the user edits the declarations.
- Revision 0.294, 2026-12-25 (Draft, Contract review) - Propose the initial registry and SQLite schema and the first editable model and contract set for iterative review.
- Revision 0.293, 2026-12-25 (Draft, Architecture) - Propose the client Synchronization operations for Local discovery, offline opening, cloud management and the Databases panel.
- Revision 0.292, 2026-12-25 (Draft, Architecture) - Consolidate server behavior in Master with separate SQLite and Azure SQL DALs. Assign both public contracts to Master.Contracts and retire the Setup interface after its callers move.
- Revision 0.291, 2026-12-24 (Draft, Architecture) - Record the two public server contracts and the internal SQLite Master Setup operations proposed for review. Cover initial activation, attachment, explicit deregistration and physical cleanup.
- Revision 0.290, 2026-12-24 (Draft, Architecture) - Select a shared Azure SQL Database for v1 Administration. Retain SQLite for bookkeeping and clarify the client adapter, application service and persistence boundaries (TQ-22 through TQ-24).
- Revision 0.289, 2026-12-24 (Draft, Architecture) - Confirm one shared SQLite registry for v1, provider-independent Administration contracts and the DeletedMaster record. Leave the physical primary and backup design open under TQ-24.
- Revision 0.288, 2026-12-24 (Draft, Architecture) - Open the administration database and service contract review. Propose the model split, map the existing logical operations and record TQ-22 and TQ-23.
- Revision 0.287, 2026-12-24 (Draft, Architecture) - Ship the initial Assets/settings.json with an empty lastOpenedLocalDatasetKey and preserve existing settings in build and publish output.
- Revision 0.286, 2026-12-24 (Draft, Architecture) - Specify the WinUI Assets inventory, the renamed database template and the host configuration location in the Setup deployment layout. TD-002 remains open for implementation.
- Revision 0.285, 2026-12-24 (Draft, Architecture) - Set the last-opened Local file to `Assets/settings.json`. Close TQ-18 with the display name in LocalConfig and TQ-21 with fresh initialization. No legacy database migration is required for this release.
- Revision 0.284, 2026-12-24 (Draft, Architecture) - Record the Windows folder layout, separate last-opened setting, fresh replacement Master key and indefinite owner-scoped deletion record. Track asset consolidation under TD-002. The display-name source and treatment of the existing test Local are open.
- Revision 0.283, 2026-12-24 (Draft, Architecture) - Map approved BRD 0.262 Setup / Databases, synchronization and cleanup to the Local and cloud lifecycles. TQ-18 through TQ-20 are open. Handoff pending architecture and contract review.
- Revision 0.282, 2026-12-23 (Draft) — Record Windows authentication, Azure dev configuration, two-account verification and the pending 48-hour idle test for BR-005 and BC-002.
- Revision 0.281, 2026-12-23 (Draft) — Use strings for OwnerId, MasterDatasetKey and LocalDatasetKey across Setup, storage and synchronization. This supersedes the identifier types in 0.280. SnapshotRevision remains technical debt.

- Revision 0.280, 2026-12-23 (Draft) — Record the user decision on shared OwnerId and Guid dataset keys in PM-011–014. Retain SnapshotRevision as technical debt.

- Revision 0.279, 2026-12-22 (Draft) — Record the requesting user's cloud identity decisions, dev verification and remaining MSAL checks against BRD 0.244 (BR-001, BR-005, BC-002). Discussion record only. Cloud Setup contracts and migration remain open.

- Revision 0.278 (Draft) — Align future cloud authentication with BRD 0.243, BR-005. The requesting user confirmed Owner isolation and accepted the same-Owner registration risk. No implementation or broader approval is implied.

- Revision 0.277, 2026-12-13 (Draft) — Consolidate local Setup against BRD 0.242 and the user’s confirmed service contracts. Retire OP-002 and DTO-016/017. Reserve DTO-018 for Diagnostics. Add SVC-014, OP-076–079 and DTO-039–041. Reporting approval remains scoped to 0.276.

- Revision 0.276, 2026-12-09 (**Approved for Reporting scope**): apply the user's explicit corrections to the reviewed 0.275 Reporting contract: map runner Enter to Run/Run anyway, update delivered UI status, and record user-confirmed native acceptance. Record the already accepted UI refinements. Exact business source: BRD 0.240, Reporting scope Approved on 2026-12-09. Approver: requesting user (ROLE-002), this chat; source: the instruction to fix review items 1/2, mark item 3 confirmed, and approve the current version. Approval covers these specified corrections and existing Reporting requirements, not unrelated Draft product scope or a claim that the missing Enter handler has been implemented.

- Revision 0.275, 2026-12-08 (Draft): reconcile the Reporting target against BRD 0.240 and the explicit cross-document review request. Update active source references, DTO-014 summary and report use-case/operation mappings; preserve older drafts and test results as historical evidence. No approval or implementation completion is asserted.

- Revision 0.274, 2026-12-07 (Draft): show both save and calculation failures when both occur; include the actual CSV filepath in write errors; result warnings exclude Prepare warnings. Reconcile active Reporting orchestration, filter summaries, metadata, layout and CSV prose against the accepted decisions. Historical implementation/test records remain provenance, not proof that the revised target is implemented.

- Revision 0.273, 2026-12-07 (Draft): confirm reportResult.borderColor with initial #606060 and fixed 1-logical-pixel border thickness. No border-thickness JSON property.

- Revision 0.272, 2026-12-07 (Draft): vertically center cell text; overflowing numeric values use ellipsis plus a full-value tooltip without resizing columns or fonts. Configure report table border color in JSON (proposed key borderColor); no exact default shade or final border thickness is inferred from the user's tentative color discussion.

- Revision 0.271, 2026-12-07 (Draft): rowHeight is the complete outer row height, including borders and padding. N rows occupy exactly N multiplied by rowHeight; borders/padding do not add to section height.

- Revision 0.270, 2026-12-07 (Draft): report tables always align to the left and retain configured column widths without stretching or centering. The Rates column-header row uses rowHeight, not the top-region headerHeight. Inclusion of borders/padding within rowHeight awaits clarification.

- Revision 0.269, 2026-12-07 (Draft): data tables use thin horizontal/vertical cell borders; metadata remains borderless and cannot widen the report tables. Overflow metadata values stay single-line with full text in a tooltip. Align dates/text left and numbers right; headers follow their data type.

- Revision 0.268, 2026-12-07 (Draft): each report section title occupies one rowHeight; adjacent sections are separated by one rowHeight. Metadata label width uses columns.date and the value column occupies the remaining content width.

- Revision 0.267, 2026-12-07 (Draft): reportResult defaults to rowHeight=28 and fontSize=14 logical pixels. Section titles and column headers use the same font size in bold; totals remain bold. Honor configured row height exactly; no font-fit autosizing or automatic JSON adjustment. Users tune the dimensions manually.

- Revision 0.266, 2026-12-07 (Draft): add reportResult.rowHeight and reportResult.fontSize to portable JSON appearance settings. Use a hardcoded sans-serif font; Arial is the stated initial choice from the user's example. Report row-height calculations use the report-specific setting. Initial numeric values and undersized-row validation remain to be clarified.

- Revision 0.265, 2026-12-07 (Draft): use one ItemsRepeater item per report section, with ordinary table controls inside each realized section. This supersedes building every report UI row up front and the prior blanket rejection of virtualization: virtualization is section-level, not row-level. Section sizes use the actual returned row counts after HideEmptyPeriods; no UI re-filtering or recalculation.

- Revision 0.264, 2026-12-07 (Draft): render all report rows without virtualization. During Prepare, runner close/Esc behave as Cancel and await cooperative cancellation. After accepted Run, one Calculating popup covers asynchronous best-effort date saving followed by Calculate. A save warning is retained for the result footer rather than interrupting calculation.

- Revision 0.263, 2026-12-07 (Draft): CSV filenames use yyyyMMdd_HHmmss timestamps. Resolve collisions with _1, _2, etc. without overwriting existing files. On write failure, retain any partial permanent file, report the error and keep results available for retry; no automatic deletion.

- Revision 0.262, 2026-12-07 (Draft): block result closing during active CSV export; write directly to the permanent timestamp-named destination without a temporary-file replacement workflow. Use a hyphen for unresolved From in CSV Range, for example from - to 2026-12-31. Filename collision and partial-file handling remain unresolved.

- Revision 0.261, 2026-12-07 (Draft): use light-gray fixed regions and very-light-gray content. Initial editable shades are #E0E0E0/#F5F5F5, chosen as a stated layout assumption rather than exact user-specified colors. During Prepare, disable dates/Run and let Cancel request cancellation, closing only after completion. Export generation/file writing is asynchronous with duplicate Export disabled.

- Revision 0.260, 2026-12-07 (Draft): invoke Prepare asynchronously to keep runner responsive. Set editable initial dimensions in logical pixels: reportEditor 640x720, reportRunner 480x240, reportResult 1120x800. Initial result header/footer heights are 32/64; date/amount column widths are 140/140. These are startup defaults for later layout verification, not immutable dimensions.

- Revision 0.259, 2026-12-07 (Draft): each Reporting host operation uses its own explicitly created/disposed service scope. Keep date-save failure feedback in UI state, separate from calculation warnings. Invoke Calculate asynchronously without blocking the UI message loop so the Calculating popup remains responsive.

- Revision 0.258, 2026-12-07 (Draft): accept reportResult columns.date/columns.amount, headerHeight/footerHeight, metadataBackgroundColor for the top/bottom regions and contentBackgroundColor for the middle. Show Report dates could not be saved in the result footer after successful calculation following a failed date save. Service-scope orchestration is being explained, not yet newly approved.

- Revision 0.257, 2026-12-07 (Draft): a failed Prepare leaves runner inputs available for manual retry. Remembering run dates is best effort: attempt Calculate with entered dates even if date persistence fails. Accept reportEditor/reportRunner/reportResult appearance sections; detailed key names remain proposed. The new best-effort behavior is a direct user scope change requiring later BRD alignment; BRD is not edited in this TRD clarification turn.

- Revision 0.256, 2026-12-07 (Draft): reject All=true with IncludeUnassigned=false or nonempty exclusions. Protect runner inputs through UI-only blocking, without Business-layer locks. Do not re-prepare or request renewed confirmation when the local date changes; Calculate captures the device-local date once at calculation start for automatic date resolution.

- Revision 0.255, 2026-12-07 (Draft): All=true represents complete tree plus Unassigned selection only. Partial/unchecked UI All maps to false with explicit hierarchy selections. Root inclusion plus descendant exclusions preserves inheritance. Compatibility with earlier report JSON semantics is not required; no migration is introduced or data deleted by this documentation change.

- Revision 0.254, 2026-12-07 (Draft): begin targeted Reporting UI revision against the user-confirmed BRD decisions through 0.239. Add required Name to the calculation result for UI/CSV and keep runner acknowledgment state only in RAM. The user requires All to mean tree plus Unassigned and rejects renaming it to IncludeRoot; persisted partial-selection mapping remains unresolved. This is an in-progress target contract revision, not a claim that existing implementation or all handoff prose is aligned.

- Revision 0.253, 2026-12-05 (Draft): align with BRD 0.221 and the user acceptance of generic empty-filter warnings. Close REP-REV-001 by requirement clarification; no production code change is needed.

- Revision 0.252, 2026-12-05 (Draft): scoped Reporting module review against BRD 0.220 and the user-approved contracts implemented through Calculate. [Current Reporting UI handoff](#reporting-ui-handoff--current-contract-2026-12-05) is the authoritative current mapping for Reporting and supersedes conflicting November 19 proposals and stale Reporting portions of TQ-06/13/16/17. The user explicitly requested documentation updates for UI implementation in a separate chat. This does not approve the entire BRD/TRD or close unrelated open questions.

- Revision 0.251, 2026-11-19 (Draft): Reporting alignment against consolidated BRD 0.219, BR-023–028 and FR-007/008. Source authority is the requesting user’s individual confirmations through November 19 and explicit instruction to clean BRD and proceed to TRD. This is targeted drafting authorization, not inferred full-document approval. New DTO shapes, JSON representation and preparation orchestration below are proposals pending review; no implementation handoff is authorized.

- Revision 0.250, 2026-11-13: implement manual WinUI inproc synchronization, per-call stage progress, cooperative popup cancellation, result summary and Local-backed UI invalidation/reload. Compose LocalMasterAdapter/Master in the host and use C:\Server. Independent Local paths now have distinct application-instance keys. Setup and LoadLastVersion remain deferred.

  Validation: WinUI x64 build passed (one existing CA1001 warning); all 48 Synchronization tests passed, including stage reporting and cancellation before installation/acknowledgement. An isolated native WinUI smoke run displayed progress and completed at installed revision 1; SQLite inspection confirmed Master merge, Local replacement, no pending batches and acknowledgement at revision 1. Native Cancel/Escape/Close interaction was not verified: automation could not target the owned result window; the completed smoke process was stopped separately. Existing active uisettings.json files must include the new SynchronizationProgressPopup and SynchronizationResultPopup settings from the source asset.

- Revision 0.249, 2026-11-13: implement separate Master/Local SQL test seeds with PLN base, four currencies, English catalogs/templates and 500 balanced transactions. Keep 002 dataset-independent; preserve old automated-test fixtures separately. Database deployment and UI integration are not performed in this change.

- Revision 0.248, 2026-11-13: confirm per-call IProgress<SynchronizationStage> alongside CancellationToken, seven stage identifiers and separation from final SynchronizationOutcome. Current manual WinUI behavior is clarified; test data remains a separate deferred discussion. Documentation only.

- Revision 0.247, 2026-11-13: confirm popup cancellation/dismissal, separate result summary and implementation-time selection of popup dimensions stored in uisettings.json. Explain the proposed Microsoft TAP progress pattern; the user requested clarification of that contract rather than approving it. Documentation only.

- Revision 0.246, 2026-11-13: defer LoadLastVersion and Setup/registration implementation. Restore the single Synchronize command against pre-provisioned Master and Local databases; allocate seed script 003 to Master and 004 to Local. Test-data contents and database generation will be discussed separately. Earlier two-command and bootstrap proposals are superseded for the current increment.

- Revision 0.245, 2026-11-13: accept sequential-only multi-Local testing as the inproc limitation; record proposed first attachment with registration, a new revision/snapshot and fresh Local initialization. Distinguish this proposal from existing-Local reload; registration semantics remain under discussion. Documentation only.

- Revision 0.244, 2026-11-13: record confirmed spinner/stages, shared C:\Server storage, two manual commands and LoadLastVersion with explicit discard confirmation. Preserve normal Synchronize semantics; record cross-process locking and initial registration prerequisites. Documentation only; prior inproc approval does not imply implementation or full-document approval of this extension.

- Revision 0.243, 2026-11-13: record the WinUI manual synchronization discussion, proposed Server storage and live progress. Initial Master provisioning and proposed UI details remain open; no application implementation or additional approval is inferred.

- Revision 0.242, 2026-11-12: complete the anemic Master merge boundary. IMergeSyncBatchOperation owns conflict resolution and invocation-local indexes; IMapSyncEntityOperation owns payload mapping and content snapshots. SyncEntityState carries only metadata and rows, while SyncBatchMergeState carries only per-invocation inputs/indexes. Remove rich SyncBatchMerge and SyncEntitySet, including repository callbacks; ApplySyncBatchOperation loads and persists through typed repositories and invokes all behavior through injected operations. No business-rule, protocol or transaction change.

- Revision 0.241, 2026-11-12: Master restoration and validation are independently replaceable stateless operations, IRestoreConsistencyOperation and IValidateSyncBatchOperation, registered through DI. Invocation data is supplied through Run parameters using a data-only SyncEntityState graph, SystemConfig and captured conflict priority. Traversal collections remain local to each call. ApplySyncBatchOperation explicitly invokes restoration before validation; neither operation owns persistence or transactions. No protocol or business-rule change.

- Revision 0.240, 2026-11-12: Master owns restoration of dependency consistency after each batch merge and before revision stamping, commit and snapshot publication. Every live dependent requires a live referenced parent, including unchanged CurrencyRate rows. Restore parent chains transitively and restore all retained rates whenever Currency is restored. Missing parents cannot be reconstructed and reject the batch. Candidate preparation consumes a consistent Master snapshot and only removes deletion markers; its duplicate dependency-validation UNION is removed. Restorations belong to the applied batch revision and do not allocate a separate revision.

- Revision 0.239, 2026-11-12: synchronization JSON uses PascalCase entity discriminators and property names derived through nameof, including envelope and owned-entry fields. FormatVersion is 2; SchemaVersion remains 1. Local and Master reject legacy FormatVersion 1 documents; pending batches are not rewritten automatically. Renaming a mapped CLR entity or property changes the wire contract and requires a compatibility decision.

- Revision 0.238, 2026-11-12: accept captured Local changes in the JSON transaction, hard-delete captured deletions, remove the Deletion flag, and restrict non-owned Currency/Account references. This supersedes snapshot-only Local cleanup and post-capture Local restore.

- Revision 0.237, 2026-11-12: include new deleted rows in normal synchronization batches; separate Local deletion tracking from Content/Order to preserve pre-capture restore states. This records the user-requested follow-up to the approved inproc scope.

- Alignment decision, 2026-11-11: apply review items 1-5 and 7-10 confirmed by the user. Item 6 (deletion timing) was resolved on 2026-11-11 and subsequently superseded by the final 2026-11-12 atomic capture/acceptance decision; item 11 is reconciled using current version 0.236 and the actual implementation status. Master/Synchronization inproc scope is approved below; full-product approval remains outstanding.

- Revision 0.236, 2026-11-11: record the synchronization review and implementation handoff: implemented in-process business flow, pending host/UI wiring, confirmed cancellation boundaries and UI editing exclusion, and deferred Azure integration and persistent snapshot retention cleanup. This is a status and decision record, not a claim that UI or Azure integration is implemented.

- Revision 0.235, 2026-11-02: implement the confirmed session-free Master lifecycle: temporary working copies for both storage backends, snapshot-before-main publication, isolated memory-backed downloads, acknowledgement metadata publication, and complete temporary-directory cleanup before releasing Master access. Persistent snapshot retention cleanup remains deferred.

- Revision 0.234, 2026-11-02: record the user-confirmed Master directory layout shared by server Temp and persistent Storage, revision snapshot filenames, and isolated per-request download directories. MasterDatasetKey appears only in the dataset directory name. Documentation only; no implementation changes or full-document approval inferred.

- Revision 0.233, 2026-10-20: reconcile the individually confirmed Windows UI decisions for fixed popups, keyboard commands/focus, command-only tooltips, readonly/error appearance, Assets settings and the Markdown guide. Source: requesting user, this conversation, “Fix TRD”. This is documentation alignment only; no full BRD/TRD approval or business-contract changes are inferred.

- Revision 0.232, 2026-10-08: define Business-only WinUI integration against an existing Local database, defer other domains, and record the accepted coordinator account-reference registry. No complete-document approval inferred.

- Revision 0.231, 2026-10-08: record accepted report JSON, post-date-save calculation and CSV-export failure outcomes, aligned with BRD 0.217. No full approval or application implementation inferred.

- Revision 0.230, 2026-10-08: user confirmed CurrencyHeader Amount/BaseAmount are null and appear as blank cells in UI/CSV. Report-row Kind, removal of Key/Level and separate warnings remain confirmed. Draft status retained.

- Revision 0.229, 2026-10-08: user accepted removal of Key and Level from report-result rows. Currency-header numeric fields still require clarification; no decision on their nullability is inferred. Draft status retained.

- Revision 0.228, 2026-10-08: user confirmed flat ordered report-result rows, explicit Data/CurrencyHeader/CurrencySubtotal/GrandTotal kinds, and warnings separate from rows. Header field nullability and obsolete Key/Level proposals remain for clarification. Draft status retained.

- Revision 0.227, 2026-10-08: user confirmed ReportGroup/shared report catalog fields match the other five catalogs. Application is pre-production; update initial schema/seed data for fresh databases instead of migrating old development reports. No scripts or databases are changed in this documentation revision.

- Revision 0.226, 2026-10-08: user confirmed AccountNameOrder, AccountNameSeparator and AccountNameAddCurrency as the LocalConfig naming properties. GetDefaultName reads the saved flag; CurrencyId may be absent with the flag off and must identify a valid currency with it on. DTO fields align; no application code changed or full-version approval inferred.

- Revision 0.225, 2026-10-08: user confirmed reuse of the existing flat ConfigurationInfo read shape and editable-only Settings save input, and replaced the GetDefaultName bool argument with saved LocalConfig.AddCurrencyToAccountName. CurrencyId remains an input; conditional validation is still open. Draft status retained.

- Revision 0.224, 2026-10-08: user confirmed combined Setup Settings read/save, atomic Local/System persistence, and CurrencyId/AddCurrency inputs for account-name generation. Remaining DTO layout and conditional currency validation stay open; no full-version approval inferred.

- Controlled revision 0.223, 2026-10-08: requesting user explicitly requested the four-rule cleanup, aligned to BRD 0.217. Local is the default conflict priority; Currency has no Description while CurrencyRate retains it; AmountPrecision and RatePrecision govern calculation and display; Drafts have no separate entry-count limit, but every present entry must be valid and have an Account. Confirmed state still requires at least two valid entries and exact balance. No complete-document approval is inferred.

- Version **0.322**, 2027-01-01. Full-document status **Draft**. Setup / Databases is in architecture review. The previous in-process Master/Synchronization approval and its 2026-11-12 amendment remain scoped to that release.
- The synchronization retry changes follow the user's 2026-12-25 amendment in BRD 0.263. Business source for redesigned Setup / Databases and related synchronization and cleanup is [BRD 0.262](BRD.md), approved for that scope on 2026-12-24. Reporting retains its BRD 0.240 source. Prior full-version approval covers BRD 0.32 only, requesting user, 2026-09-27. Reporting scope is explicitly Approved in BRD 0.240 and TRD 0.276 on 2026-12-09; no complete-product approval is inferred. Individually confirmed requirements remain binding; Draft describes whole-document approval, not implementation progress.
- Scope: core bookkeeping, synchronization, first use and Windows UI integration. Owner/intended approver: requesting user.
- Revision basis: replaces legacy TRD 0.1 while retaining its parent-reference constraint. Discovery sources: [core](001-personal-bookkeeping/discovery.md), [synchronization](002-synchronization/discovery.md), [first use](003-first-using/discovery.md). Later BRD decisions supersede their historical statements.
- Naming: BRD uses Business Capabilities `BC-###`; this TRD uses Detailed Use Cases `UC-###-##`, linked to `OP-###` under `SVC-###`. This is the user-selected convention, replacing the skill's default BRD UC convention.
- Authority: approved business behavior is binding. This TRD's proposed schemas, operation grouping, DTO shapes, error identifiers and concurrency policies require review. Approval of BRD does not approve TRD or authorize implementation. On 2026-10-03 the requesting user explicitly authorized starting implementation of the cumulative-amount and transaction-list decisions; this does not imply full-document approval.
- No previous PM/DTO/SVC/OP IDs existed in legacy TRD; identifiers introduced here are stable for subsequent revisions.
- Draft alignment authorization: requesting user, 2026-10-06, Lets start TRD, following BRD 0.177 and the completed UI discussion. Repository instructions authorize expanding TRD as requirements stabilize. This authorizes draft alignment from individually confirmed decisions despite current BRD Draft status, not formal document approval or application changes.

### Portable UI settings contract — confirmed 2026-10-10

Source: the requesting user's current decision and explicit implementation request; aligned with BRD Portable UI customization. Supersedes earlier profile-based appearance storage, Columns-popup persistence and default-on-error behavior.

- Keep appsettings.json for application configuration. Store uisettings.json and uisettings.default.json in Assets in the project and build/publish output. Resolve Assets/uisettings.json and Assets/uisettings.default.json relative to AppContext.BaseDirectory, not the process working directory or Windows profile.
- Only uisettings.json supplies appearance values. uisettings.default.json is the original distribution copy for manual restoration and is never a normal-startup fallback.
- Deserialize once at startup into WinUI UiSettings before creating the normal workspace or accessing the bookkeeping database. UiSettings is a plain data model; UiSettingsLoader owns deserialization and validation and may be static. Expose the validated object to subsequent UI consumers. Do not reload or write the active file automatically.
- Main-window settings: mainWindow contains sideBarBackColor (RGB #RRGGBB; default #BDD3FA), sideBarFontSize (17), sideBarItemHeight, width and minHeight. Dimensions are positive finite logical pixels. The sidebar uses its own solid background and sideBarFontSize for headings and items. appearance.fontSize controls text in all application windows and dialogs, including grid headers, rows, inputs, menus and tooltips; icon glyph sizes remain independent. Enforce the configured fixed width and minimum height when restoring geometry and resizing, accounting for Windows DPI scaling. Users may resize only height; maximizing uses the monitor work area, excluding the taskbar, while retaining the configured width.
- Transaction add/edit popups use transactionEditor (1120 x 800) with the Template editor's fixed modal behavior, padding, centered entry headers and independent persistent entries scrollbar. Date and Time controls use transactionEditor.dateWidth and transactionEditor.timeWidth, each defaulting to 120. Entry widths come from amountWidth (140), currencyWidth (100), rateWidth (140, excluding its square restore button) and baseAmountWidth (100); Account fills the remaining space with a read-only textbox and ellipsis picker. Restore rate uses a circular-arrow symbol; removal uses a black trash icon. Add balancing entry sits immediately left of Add entry in the right side of the Save/Cancel footer.
- Element-selection popups use elementTreeGridPopup (1120 x 800) with the same fixed modal behavior and layout as group-selection popups. This applies to all shared element pickers, including Account editor Category, Correspondent and Project selectors. The tree fills the body without an outer dialog scrollbar.
- Group-selection popups use groupTreeGridPopup: fixed modal windows centered on the main window, close-only title bar, shared colors/fonts/buttons and 24px side padding. The tree fills the available body area and retains its own scrolling; there is no outer dialog scrollbar.
- Correspondent, Category and Project add/edit popups use elementEditor (520 x 400), with the same fixed-window behavior, field spacing and read-only group textbox plus square ellipsis picker as groupEditor. Account add/edit popups use accountEditor (520 x 720) with the same fixed-window behavior and spacing. Category, Correspondent and Project selectors use read-only textboxes followed by square x (clear) and ... (choose) buttons; both buttons match the textbox height. Template add/edit popups use templateEditor (1120 x 800), with fixed modal sizing, close-only title bar, standard spacing and no outer scrollbar. Group and entry Account selectors use read-only textboxes with square ellipsis buttons. Entries occupy the remaining body height with independent vertical scrolling. Reserve scrollbar space so entry widths and positions never change when scrolling becomes necessary or unnecessary; either enable/disable or visible/hidden scrollbar presentation is acceptable when that space stays reserved. Entry Amount uses templateEditor.amountWidth (default 160), Currency uses templateEditor.currencyWidth (default 120), and Account takes the remaining row width after padding, spacing, scrollbar and buttons, and a black trash-icon button removes the entry at the right. Add entry is right-aligned in the Save/Cancel footer.
- All catalog group editors use groupEditor (520 x 400) with fixed size, only a close title-bar button and no content scrollbars. Fields use 24-pixel side margins and 12-pixel label/control and inter-field gaps. Parent selection uses a read-only textbox plus a square ellipsis button whose dimensions follow the textbox height.
- Editor popup settings: addCurrencyEditor, editCurrencyEditor (360 x 256), currencyRateEditor (360 x 400, shared by Add and Edit), deleteCurrencyRateEditor. Each contains required positive integer width and height in logical pixels. These windows have fixed size, only a close title-bar button, no content scrollbars, and vertically stacked edit controls stretched between 24-pixel left/right client margins.
- Correspondents, Categories, Projects and Templates share catalogTreeGrid.columns: main (480), description (512), star (48), in logical pixels. Apply fixed widths in main and picker views; the JSON settings replace saved percentage widths.
- Accounts tree uses accountTreeGrid.columns: main, description, currency and star, in logical pixels. Apply configured fixed widths in main and picker views. Group-only pickers omit Currency and add its configured width to Description, keeping the total tree width unchanged. These views use the JSON settings instead of saved percentage widths.
- Required JSON shape: version: int32 (1); appearance containing buttonWidth (64) and buttonHeight (32), applied to Save and Cancel buttons in application dialogs, fontSize, rowHeight (positive finite logical-pixel numbers), backgroundStartColor, backgroundEndColor, selectionBorderColor, focusBorderColor, readonlyColor and errorColor (RGB #RRGGBB strings), selectionBorderThickness and focusBorderThickness (positive finite logical pixels); currencyGrid.columns containing named widths code, name, symbol, star; currencyRateGrid.columns containing date, rate, description.
- Apply backgroundStartColor and backgroundEndColor as a diagonal gradient to the main window and application dialogs. Equal colors produce a solid background. Apply selectionBorderColor and selectionBorderThickness to row selection outlines; use focusBorderColor and focusBorderThickness for keyboard focus across controls, including lists, trees, textboxes, comboboxes, DecimalBox, date and time controls. Appearance changes take effect after restart.
- All initial members are required. Reject unknown or duplicate properties, null objects, incorrect types, unsupported versions, invalid colors and nonpositive/nonfinite widths. Row height must not be smaller than font size. This structural check does not replace control-specific minimum layout validation when applying settings.
- Report the full active file path and offending property or JSON parser location where available. Show an error-only native startup message and stop launching the workspace. The message may explain manual replacement from the distribution copy; no recovery buttons or automatic fallback in version one.
- Fresh build/publish output receives both files. Existing active files are preserved; the shipped default copy can be refreshed. Deployment updates must likewise preserve active user settings.
- Appearance settings are not database entities, Business configuration, API DTOs or synchronization payloads. Window geometry remains independent runtime state.
- All implemented UI consumers use the validated settings, including row height and font size in grids, trees, windows and dialogs. Do not maintain competing per-view width or appearance stores. The current bundled defaults are recorded below separately from the configurable behavior contract.


### Windows UI interaction contract — reconciled 2026-10-20

Source: requesting user's explicit requests and confirmations in this conversation, including the present instruction to fix the TRD. Applies to the current Business-only Windows UI. This section supersedes conflicting older UI prose and historical decision-log entries; it does not change persistent models, DTOs, business validation, or deferred Reports/Settings/Synchronization scope. The consolidated document remains Draft.

#### Popup ownership, layout and selection

- Only the top modal is interactive. Each nested popup is owned by its parent; closing it restores the parent and keyboard focus. Returning through the application's taskbar icon after activating another application must bring the top modal above its blocked owners. Popups have no independent taskbar entries.
- Current editors, tree selectors and Help use configured fixed sizes, only the Close title-bar button, and no outer dialog scrollbar. Tree/list selectors and entry panels scroll internally. Group, element, account and currency forms use 24 logical-pixel side margins, controls stretched to the available width, 12-pixel label/control spacing and consistent inter-field spacing.
- Save and Cancel use appearance.buttonWidth/buttonHeight and remain in the footer. Template/Transaction Add entry sits at the bottom right; Transaction Add balancing entry is immediately to its left. Account Restore name is right-aligned on the Save/Cancel line.
- Reference selection uses an enabled readonly textbox and a square ellipsis button matching its height. Optional Account classifications also have a square clear button. Users can select/copy reference text but cannot type a replacement into it.
- A selection popup opens with keyboard focus in its treegrid. For an existing reference, select that item, expand its ancestor path and scroll it into view. If no current reference can be selected, select the first available row; keep acceptance disabled for an ineligible group/item. Empty trees have no selection.
- Main grids/treegrids select their top row on initial load when nonempty. Refresh can retain an existing valid selection. Currency and rate lists follow the same rule. Ledger selection uses the shared configurable appearance.
- Grid/tree scrolling must preserve column alignment and control positions. Entry-panel scrollbar visibility must not alter any entry's width or horizontal position. No outer scrollbar may overlap the header, search box, entry fields or footer.
- Help uses helpPopup (360 x 256), with all controls and multiline text centered horizontally. User guide is enabled and opens Assets/UserGuide.md in Notepad. Include the Markdown file in build/publish output; show an error in Help if opening fails. PDF generation is deferred.

#### Appearance, readonly controls and tooltips

- appearance.readonlyColor defaults to #E7F1FF. Apply it consistently to readonly text/decimal displays in normal, pointer-over and focused states. Keep their text readable, enabled, keyboard-focusable and selectable/copyable; prohibit direct editing. Use readonly text displays for immutable Account currency and the immutable rate date when editing an existing currency rate.
- appearance.errorColor defaults to #FF0000 and colors popup errors and field validation errors. Preserve entered values when validation fails.
- Use configured selection/focus colors and thicknesses consistently. Text, decimal, combo, date and time controls must not retain a separate red underline or dark bottom-only border inconsistent with the shared border appearance. Checkbox focus borders have consistent padding and must not clip the checkbox; this includes Favorite and Starred only in all picker modes.
- Tooltips are allowed only on command buttons and sidebar navigation items. Show the command name and its shortcut when assigned. Quick account-filter buttons also show the stored account. Do not attach tooltips to textboxes, decimal inputs, date/time pickers, comboboxes, checkboxes, labels or grid/tree cells.
- Button hints work in every modal editor, including currency/rate Save and Cancel, and can be shown again after moving away and returning. Displaying a hint must not steal focus, activate a different window, block the modal owner, cause cursor oscillation or close the application. A hint is not another modal window.
- Tooltips describe commands; they do not restrict keyboard-command scope to buttons. Context menus show the same command shortcuts as toolbar hints.

#### Keyboard routing and focus

- Route commands only to the active view or top modal. Hidden/detached views and blocked owners must not react. Do not execute a disabled command through a shortcut. An open input flyout or confirmation handles its own keyboard input.
- Sidebar controls and command buttons are excluded from Tab traversal. Tab/Shift+Tab move among inputs, checkboxes, lists and trees; main-view traversal cycles within the active view without entering the sidebar. Mouse activation of an entry command must retain enough current-row context for that command.
- Navigation shortcuts activate the requested view and move focus into that view. Do not leave a stale keyboard-focus border on the previous sidebar item. F5/F8 must work reliably on the newly active view.
- View commands such as add/delete, refresh, move, merge and tree expand/collapse are view-scoped, including when an input has focus. Shift+Enter editing is row-scoped and does not override search-text navigation. Entry choose/remove/restore commands target the row containing focus, not a different selected or first row.
- Save is Ctrl+Enter; Cancel/Close is Esc. Ctrl+S toggles Favorite where specified and is not Save. Plain Enter selects in selection popups; Shift+Enter edits a focused grid/tree row where editing is available. Search uses Enter/Shift+Enter for next/previous; Ctrl+Up/Down are not application search commands.
- Adding an entry focuses the new row. Removing one focuses the previous row, or the first remaining row when removing the first. If no rows remain, Template focuses Name and Transaction focuses Description.
- F6 leaves roots expanded to show their immediate children and collapses every descendant group, including currently hidden groups. F7 expands all groups. F8 focuses the current/first grid row; in Currencies it switches between currency and rate lists. F5 focuses the first eligible input.

#### Shortcut reference

The bindings below describe the current shipped commands, checked against the implementation and [User guide](../../backend/Dehb.WinUi/Assets/UserGuide.md). Maintain both references when changing a binding. Templates Ctrl+F9 / Currencies Ctrl+F10 reflect the current code and guide; the initial conversation listed the reverse mapping. This documentation reconciliation does not change those implemented bindings.

##### Main window - navigation

- Ledger - Ctrl+F12
- Accounts - Ctrl+F5
- Correspondents - Ctrl+F6
- Categories - Ctrl+F7
- Projects - Ctrl+F8
- Templates - Ctrl+F9
- Currencies - Ctrl+F10
- Help - Ctrl+F1
- Exit - Ctrl+F4

Reserved for currently disabled views:

- Reports - Ctrl+F11
- Synchronization - Ctrl+F3
- Settings - Ctrl+F2

##### Focus and common controls

- Next input control - Tab
- Previous input control - Shift+Tab
- Toggle a focused checkbox - Space
- Select all text in a textbox - Ctrl+A
- Copy selected text (including readonly textboxes) - Ctrl+C
- Increase/decrease a decimal value - Up/Down (in an editable decimal box)

Tab skips command buttons and the sidebar. In main views, Tab cycles within the view.

##### Accounts, Correspondents, Categories, Projects and Templates - tree views

- Focus first input control - F5
- Focus treegrid - F8
- Collapse groups, leaving roots and their immediate children visible - F6
- Expand all groups - F7
- Refresh - Ctrl+R
- Add group - Ctrl+Shift+Insert
- Add element - Alt+Shift+Insert
- Edit selected group or element - Shift+Enter
- Delete selected group or element - Alt+Shift+Delete
- Move selected group or element - Ctrl+M
- Merge / combine into selected - Ctrl+U
- Add/remove star on selected group or element - Ctrl+S
- Toggle Starred only filter - Ctrl+Shift+S
- Focus search textbox - Ctrl+F
- Next search result - Enter (in search textbox)
- Previous search result - Shift+Enter (in search textbox)

With focus in the treegrid:

- Previous/next visible row - Up/Down
- Expand group or select its first visible child - Right
- Collapse group or select its parent - Left
- First/last visible row - Home/End
- Open context menu - Shift+F10 or Menu key
- Toggle row checkbox, where checkboxes are shown - Space
- Cancel an active drag operation - Esc

##### Choose group / Choose element / Choose account popups

- Select the highlighted row - Enter (with focus in treegrid)
- Cancel - Esc
- Edit selected row, when editing is available - Shift+Enter

Tree navigation, search, focus, refresh and filter shortcuts are the same as in the tree views above.
Add, delete, move, merge and star commands work only when the popup exposes and enables those commands.
In the search textbox, Enter and Shift+Enter navigate search results instead of selecting or editing.

##### Currencies and rates view

- Focus first input control - F5
- Focus/switch between currency and rate lists - F8
- Refresh - Ctrl+R
- Add currency - Ctrl+Shift+Insert
- Edit selected currency - Shift+Enter (currency list focused)
- Delete selected currency - Ctrl+Shift+Delete
- Add currency rate - Alt+Shift+Insert
- Edit selected currency rate - Shift+Enter (rate list focused)
- Delete currency rates - Alt+Shift+Delete

Commands unavailable for the base currency remain disabled.

##### Ledger view

- Focus first input control - F5
- Focus transaction grid - F8
- Refresh - Ctrl+R
- Add transaction - Alt+Shift+Insert
- Edit selected transaction - Shift+Enter (grid focused)
- Delete selected transaction - Alt+Shift+Delete
- Duplicate transaction - Ctrl+D
- Create transaction from template - Ctrl+L
- Create template from transaction - Ctrl+Shift+L
- Today - Ctrl+T
- Previous period - Ctrl+PageUp
- Next period - Ctrl+PageDown
- Choose account filter - Ctrl+9
- Clear account filter - Ctrl+Shift+9
- Restore quick account filter 1 through 5 - Alt+1 through Alt+5

Empty quick-filter slots are disabled. Hover over a slot button to see its stored account.

##### All editor popups

- Save / confirm the editor action - Ctrl+Enter
- Cancel / close - Esc

Unsaved changes may require confirmation before closing.
These shortcuts also apply to currency and currency-rate editors.

##### Add/Edit group popup

- Choose parent - Ctrl+G
- Toggle Favorite - Ctrl+S
- Save - Ctrl+Enter
- Cancel - Esc

##### Add/Edit catalog element popup

Applies to Correspondents, Categories and Projects.

- Choose group - Ctrl+G
- Toggle Favorite - Ctrl+S
- Save - Ctrl+Enter
- Cancel - Esc

##### Add/Edit account popup

- Choose group - Ctrl+G
- Toggle Favorite - Ctrl+S
- Choose correspondent - Ctrl+6
- Clear correspondent - Ctrl+Shift+6
- Choose category - Ctrl+7
- Clear category - Ctrl+Shift+7
- Choose project - Ctrl+8
- Clear project - Ctrl+Shift+8
- Restore name - Ctrl+Shift+R
- Save - Ctrl+Enter
- Cancel - Esc

##### Template editor popup

- Focus first input control - F5
- Focus first entry - F8
- Choose group - Ctrl+G
- Toggle Favorite - Ctrl+S
- Add entry - Alt+Shift+Insert
- Choose account for current entry - Ctrl+9
- Remove current entry - Alt+Shift+Delete
- Save - Ctrl+Enter
- Cancel - Esc

Focus an entry's account or amount control before using its row commands.
Adding an entry focuses the new row. Removing one focuses the previous row, or the first remaining row when deleting the first. If no rows remain, focus returns to Name.

##### Transaction editor popup

- Focus first input control - F5
- Focus first entry - F8
- Add entry - Alt+Shift+Insert
- Add balancing entry - Ctrl+Shift+B
- Choose account for current entry - Ctrl+9
- Remove current entry - Alt+Shift+Delete
- Restore rate for current entry - Ctrl+Shift+R
- Select Draft state - Alt+1
- Select Planned state - Alt+2
- Select Confirmed state - Alt+3
- Save - Ctrl+Enter
- Cancel - Esc

Focus a control in the entry before using its row commands.
Adding an entry focuses the new row. Removing one focuses the previous row, or the first remaining row when deleting the first. If no rows remain, focus returns to Description.

##### Help popup

- Close - Esc

Use the User guide button to open Assets/UserGuide.md in Notepad.

#### Configuration baseline and distribution

The dimensions and colors above are configurable, not hardcoded UI constraints. The following is a snapshot of the bundled default file on 2026-10-20, not a new approval of values previously adjusted directly in JSON. Assets/uisettings.default.json defines the distributed defaults; Assets/uisettings.json is the sole runtime appearance source. All popup objects require non-null positive int32 width and height in logical pixels, scaled for DPI.

| Setting | Bundled default |
| --- | --- |
| mainWindow | width 1400; minHeight 800; sideBarItemHeight 40; sideBarFontSize 17; sideBarBackColor #BDD3FA |
| appearance | fontSize 14; rowHeight 28; buttonWidth 64; buttonHeight 32; backgroundStartColor #F3F7FE; backgroundEndColor #E7F1FF |
| appearance outlines | selectionBorderColor #606060; selectionBorderThickness 1; focusBorderColor #606060; focusBorderThickness 1 |
| appearance readonly/errors | readonlyColor #E7F1FF; errorColor #FF0000 |
| helpPopup | 360 x 256 |
| groupEditor / elementEditor | 520 x 400 |
| accountEditor | 520 x 720 |
| groupTreeGridPopup / elementTreeGridPopup | 1120 x 800 |
| templateEditor / transactionEditor | 1120 x 800; entry field widths as specified in the portable settings contract |
| addCurrencyEditor / editCurrencyEditor | 360 x 400 / 360 x 256 |
| currencyRateEditor / deleteCurrencyRateEditor | 360 x 400 / 360 x 300 |
| catalogTreeGrid.columns | main 480; description 512; star 48 |
| accountTreeGrid.columns | main 480; description 448; currency 64; star 48; group-only Description totals 512 |
| transactionGrid | dateWidth 120; rangeWidth 120; accountWidth 320 |
| transactionGrid.columns | dateTime 120; description 420; state 100; amount 160; cumulativeAmount 160; currency 80 |
| currencyGrid.columns | code 120; name 120; symbol 80; star 80 |
| currencyRateGrid.columns | date 120; rate 120; description 360 |

- Without an account filter, omit the cumulative-amount column and add its configured width to Description; with an account filter, show both at their configured widths. Do not store a second competing set of widths.
- Deployment is unpackaged x64 with both .NET and Windows App SDK runtimes bundled. The entire output folder, including Assets, is distributed. Keep user-edited UI settings and existing accounting data on updates. This UI documentation revision does not change database deployment paths or add a new publish-copy requirement.

#### Acceptance checks for the reconciled UI behavior

1. Open every current editor/picker and Help: verify configured DPI-scaled size, modal ownership, close-only title bar, no resize/maximize/minimize and no outer scrollbar.
2. Open nested popups, switch to another application, then return through the taskbar: the top modal is visible and usable, and owners remain blocked until it closes.
3. Tab through a main view: sidebar and buttons are skipped; keyboard focus stays within the view. Change views with a navigation shortcut and verify F5/F8 immediately target the new view without a stale focus border.
4. Invoke view-scoped add/delete/refresh/tree commands with search or Starred only focused; verify command availability is respected. Verify Enter/Shift+Enter search behavior versus picker selection/grid editing.
5. Open each reference picker with a current value: verify selection, expanded ancestors, scrolling and tree focus. Verify empty and ineligible selections cannot be accepted.
6. Add/remove template and transaction entries and use row commands from each editable row control: verify the intended row changes and focus follows the specified rules. Toggle scrollbar necessity and verify unchanged column widths/positions.
7. Hover buttons repeatedly in main views and every popup: verify command/shortcut hints; hover inputs, checkboxes and grid cells: verify no tooltip or cursor changes caused by hints.
8. Tab to readonly controls, select/copy text and attempt typing: copying works, editing does not; configured background and border remain consistent. Verify popup validation errors use errorColor.
9. Open User guide from Help in a distributed folder: verify the bundled Markdown is readable in Notepad; verify a missing file reports an error without closing the application.

## Technical Scope and Constraints

### Common C# conventions — confirmed 2026-10-08

- Ordinary method parameters must be explicit. Prefer method overloads when different supported call forms are needed, rather than optional parameters with default values.
- Optional parameters are reserved for exceptional conventions, such as `CancellationToken cancellationToken = default`.
- Nullability is independent of optionality. A required nullable parameter must still be passed explicitly, including `null` when allowed by the operation.
- `IAccountService.GetDefaultName` and its implementation require explicit `Guid? currencyId`, without `= null`. No three-argument convenience overload is introduced by this change. Currency validation still depends on `AccountNameAddCurrency`.

- Avoid type aliases in ordinary code. Use them only in exceptional cases, such as two types with the same name used in one file. For a name collision, alias only one of the types; use the other by its original name.
- When Business and DAL models share a name, alias the Business model as `{Name}Entity` and import the DAL model namespace normally. For example, use `using CurrencyRateEntity = Business.Models.Entities.CurrencyRate;` and refer to the DAL model as `CurrencyRate`, without a `DalEntity` alias.

### Method size and abstraction — confirmed 2026-10-22

- Keep methods short and focused. Target approximately 10–15 lines for ordinary method bodies; this is a readability target, not a rigid line-count limit.
- Follow SLAP (Single Level of Abstraction Principle): keep statements within a method at the same abstraction level. Workflow methods describe business steps; focused helpers implement their details.
- Decompose long methods into cohesive, meaningfully named helpers. Separate responsibilities such as loading, validation, conflict resolution and persistence instead of combining them in one large method.
- Do not shorten methods merely by compressing statements or splitting code at arbitrary line boundaries. Preserve clear responsibilities, execution order, cancellation behavior and transaction boundaries when refactoring.
- Apply these requirements to new and modified C# methods, including service methods and operation entry points such as `Synchronize` and `Run`.

### Constructors, dependency scope and conditional formatting — confirmed 2026-10-23

- Use only explicit constructors declared inside class bodies; do not use primary constructors on class declarations. Assign injected dependencies to explicit fields, normally readonly (reconfirmed 2026-10-27).
- Function signatures, including method and constructor signatures, may keep up to two parameters on one line. With more than two parameters, put each parameter on a separate line: keep the opening parenthesis after the function name, start the first parameter on the next line, and put the closing parenthesis after the last parameter (confirmed 2026-10-27).
- Avoid optional parameters with default values in function signatures, including methods and constructors. Use overloads instead. Allow default values only in exceptional cases, such as `CancellationToken cancellationToken = default` and caller-information parameters: `[CallerFilePath] string filePath = ""`, `[CallerLineNumber] int lineNumber = 0`, and `[CallerMemberName] string memberName = ""` (confirmed 2026-10-27).
- Object initializers may keep up to two member assignments on one line, for example `MyClass m = new() { Pr1 = 1, Pr2 = 2 };`. With more than two member assignments, put the opening brace on a new line after the creation expression, each member assignment on its own line, and the closing brace on its own line, followed by the semicolon where applicable. Object initializers follow this rule rather than the statement-block rule below. Target-typed `new()` remains allowed; the explicit-constructor rule governs constructor declarations (confirmed 2026-10-27).
- Production classes that consume shared functionality receive ISharedContext through their constructor and store it in a class field. Do not replace that constructor dependency with individual shared-service interfaces. Tests remain exempt from this context-injection requirement; shared service implementations remain the platform boundary.
- Ordinary method and helper parameters expose only the functionality that the method needs. Pass IFileService fileService for file operations, IDirectoryService directoryService for directory operations, or both when needed; do not pass the whole ISharedContext. The owning class supplies these services from its stored context. Constructors are the explicit exception to this narrow-parameter rule.
- Use braced bodies for conditional statements. For all C# code blocks, opening and closing braces may share a line only when the block contains no statements (`{ }`). If a block contains any statements, put the opening brace, each statement and the closing brace on separate lines, with the opening brace on a new line after the declaration or control-flow header. This applies even to a single statement and includes if, else, else-if, loops, try, catch, finally, methods and constructors (confirmed 2026-10-27).
- In multiline Boolean conditions, put each operand joined by && or || at the same nesting level on its own line; do not pack several sibling conditions onto one line. Keep the logical operator at the end of the preceding line and align sibling conditions consistently. A parenthesized nested condition may remain on one line; if it wraps, apply the same one-operand-per-line rule within that group and indent its continuation to show the nesting. Preserve parentheses, evaluation order and short-circuit behavior (confirmed 2026-10-27).
- When wrapping an expression at an operator, keep the operator at the end of the preceding line, including =, ??, && and ||. For a multiline assignment with a null-coalescing throw expression, prefer the declaration ending with =, the value expression on the next indented line ending with ??, and throw on the following line at the same indentation. This is the project preference, consistent with backend/.editorconfig setting dotnet_style_operator_placement_when_wrapping = end_of_line; Microsoft supports both placements and documents beginning_of_line as the default, not a universal end-of-line mandate (confirmed 2026-10-27).
- Checked backend/.editorconfig: csharp_prefer_braces is true:warning and csharp_preserve_single_line_statements is false, but csharp_preserve_single_line_blocks and resharper_csharp_place_simple_blocks_on_single_line are true. The file also sets csharp_style_prefer_primary_constructors to true:suggestion. Therefore the current configuration does not enforce these confirmed requirements and partly conflicts with them. The user's explicit requirements take precedence; this documentation change does not modify .editorconfig or refactor existing code.

### Confirmed inputs retained

- Android and Windows desktop, single-user prototype, one master and multiple registered complete local copies (BR-001–BR-005, NFR-001).
- The current Windows Setup release uses local SQLite and folder-based Master storage in process. Azure Functions, remote authorization and Administration are future scope. Historical deployment assumptions do not impose a local credential store.
- Two configuration tables: System synchronizes; Local does not. Base currency and AmountPrecision/RatePrecision: selected at creation, immutable, stored in System. Display amounts/BaseAmount with AmountPrecision and rates with RatePrecision; no independent display precision. Local: default account-name order/separator, Add currency flag, sync trigger and conflict priority. LocalConfig.AccountNameAddCurrency is a required bool, default false, confirmed 2026-10-08.
- Master files use `Master_{MasterKey}/master.db` and revision snapshots use `Master_{MasterKey}/snapshot_{Revision}.db` (layout confirmed 2026-11-02); prepare changes in a copy and publish a complete candidate; download a complete local replacement. Recovery selects latest published version, not original failed snapshot. SyncKey/outcome/receipt tracking is necessary to resolve lost responses without duplicate business application (BR-038–BR-040; synchronization source).
- TransactionEntry and TemplateEntry retain BOTH parent navigation/reference and parent foreign-key identity; both identify the same parent. This explicit legacy TRD requirement survives; language mapping is deferred. Group root refers to itself as parent but is excluded from its own Children. Groups have child groups and corresponding elements; every element has a group identity/reference (core source).
- UTC transaction time; AmountPrecision/RatePrecision decimal calculation with midpoint-to-even; on-demand balances/reports. Stored entry rate is independent of rate catalog. JSON saved-report instructions preserve identities and explicit overrides; do not rewrite except user save (BR-015–BR-028).
- Currency choices come from bundled Assets/currencies.json with stable Id, Code, Symbol and EnglishName. RegionInfo was used once to generate the asset; no runtime enumeration or network catalog access.

### Windows UI framework and local service calls — 2026-10-04

- The Windows desktop application will use WinUI 3 with C# and XAML. This is the user-confirmed Windows UI framework choice.
- The Windows application hosts the required dependencies, resolves Business service interfaces through dependency injection and calls them directly in process. Local UI operations do not call WebAPI or require a running WebAPI host.
- WebAPI remains a separate host for remote service access. Android and future Apple/Linux UI framework choices remain outside this Windows decision; a shared cross-platform UI is not required.

### Windows UI integration — 2026-10-06

Source: [BRD 0.218, Main Navigation and its UI sections](BRD.md#main-navigation). The exact labels, defaults, financial display formulas, selection rules and failure behavior in those confirmed sections are authoritative for this draft. This section maps them to technical responsibilities; it does not approve proposed models/DTOs or claim implementation completion.

#### Host and shell

WinUI 3/C#/XAML remains selected. The Windows host resolves service interfaces through DI and calls them in process. Local UI does not call WebAPI; remote Master access remains behind the service/integration boundary. One application instance brings its existing window/top modal to the front on repeated activation. Restore main-window size, position and maximized state. No application theme feature is required; no fixed palette is inferred.

Navigation is Daily work (Ledger, Reports), Catalogs (Accounts, Correspondents, Categories, Projects, Templates, Currencies), Application (Synchronization, Settings, Help, Exit). Main-screen selection/scroll/search/filter state is session-only; window geometry is restored across launches. Exact storage/lifetime is TQ-15/16.

Service read results and unsaved editor state must remain detached from persistence. Save/Cancel and independently saved nested catalog actions follow BRD. Dates and formatted numeric display use regional settings; amount/rate editing follows the separate plain-text rule below, transaction time HH:mm without seconds, amount/rate precision configured, storage UTC/date-only as already defined. Input must preserve exact decimal monetary values. The reusable TextBox-based amount/rate component and per-call data-service scope policy are confirmed below; remaining controls, numeric editing/commit behavior and UI dispatch stay TQ-15.

#### Five catalog window types and routing

The six catalogs include Reports/ReportGroup. Report checkbox filters are a separate UI surface.

| Window type | Capability |
| --- | --- |
| Edit-select groups+elements | Docked management or modal element picker; eligible elements only; group/element management and ordinary moves |
| Edit-select groups | Modal group choice with group Add/Edit/Delete/Move; no element commands or merges |
| Select only groups | Modal leaf groups-only picker; no mutation, favorite edit or further editor/picker |
| Edit element | Modal unsaved fields/reference pickers/Favorite, saved only on Save |
| Edit group | Modal unsaved Name/Parent/Favorite; parent picker always Select only groups |

- Active identity is (catalog, window type); docked catalog counts. Only top modal is usable/closable. Different catalogs may coexist in the chain.
- Element selection uses Edit-select groups+elements. A group choice uses Select only groups when either same-catalog Edit-select presentation or Edit group editor is active; otherwise Edit-select groups. Edit element alone does not force fallback.
- Docked double-click edits except report Run; picker double-click accepts eligible rows. Explicit Edit handles editing inside pickers. All selection paths enforce caller eligibility.
- Merge groups and supported element combination are docked-main-only, unavailable in every popup including Shift-drag. Ordinary permitted moves remain in Edit-select; leaf select-only is readonly.
- Editor failure preserves entered values; dirty Cancel/X uses discard confirmation. Successfully completed nested catalog activity remains saved even if parent is canceled.
- Groups-only rows show direct hidden-element counts, excluding descendants/child groups. Required projections/loading for ReportGroup remain TQ-16.
- Search navigates names across the complete applicable tree, including collapsed branches, with Next/Previous wraparound; it does not filter or persist. Disable it under Favorites only.
- Pickers open Favorites off and reveal current identity. Optional references have Clear; mandatory do not. Favorites retain matches/ancestor paths; groups-only filtering uses group flags. Inline stars are writable only where modification is permitted. Failure restores old row/state/selection/filter; successful removal and Add/Edit reveal follow the distinct BRD rules.
- Refresh calling references after independent edits: retain identity after rename/move; eligible deleted optional references clear silently. New transaction/template deleted accounts remove entries; existing editors protect current accounts including unsaved choices. Deleted new-account currency or unsaved element Group clears the mandatory field and blocks Save. Draft-reference enforcement uses the confirmed coordinator registry below.

#### Screen-to-service responsibilities

| Surface | Binding and required behavior | Technical gap |
| --- | --- | --- |
| Ledger/transaction | OP-026–030/057/061/063; initial latest 300 all-account rows, single selection and modal editor; duplicate/template drafts; account-filter last matching entry cumulative amount | Cap wrapper/refresh TQ-05; exact all-account amount formula remains BRD source; no new balance formula inferred |
| Accounts/classifications | OP-005–013/022/023/025/053/054/062/063; management, immutable saved currency; no balance display on Accounts screen | OP-025 receives CurrencyId and reads AccountNameAddCurrency from LocalConfig; currency is optional with the flag off and required/valid with it on |
| Currencies/rates | OP-014–020; selected rate panel, immutable code, no currency-picker search; range deletion skips Initial silently | Existing precision/date/base/initial-rate rules retained |
| Templates | OP-033–036/009/063; Name/Group/Description/Favorite, ordered Account/Amount/readonly currency entries | Unsaved preparation and refresh/reference rules retained |
| Reports | OP-037–040/070; ReportGroup tree; double-click Run; period popup then readonly result/CSV | Catalog and handling contracts implemented; use Current Reporting UI handoff for date-only save orchestration |
| Settings | OP-071/072; one Business read and one atomic Business save for editable Local fields; staged Save/Cancel, readonly immutable values, eligible balancing-account picker | Combined operations and one-transaction Save confirmed 2026-10-08; existing flat ConfigurationInfo read shape retained; editable-only save payload confirmed |
| Sync | OP-043–050; Synchronize, modal stages/cancel, readonly summary/TXT; OP-073 deferred | Runtime signals/absent results TQ-04/07/15 |
| First start | OP-001/081 resolve the last usable Local or offer a selection. OP-075/080 initialize a standalone Local. UC-002-05 covers attachment. | Local creation and opening work offline. Master access uses the selected account. |
| Help/shell | Fixed modal Help using helpPopup, horizontally centered controls, application name/version, enabled User guide and Close; guide opens Assets/UserGuide.md in Notepad | Markdown is the current deliverable; PDF is deferred. See Windows UI interaction contract below. |

#### Orchestration constraints

- Reporting UI and service orchestration follow the Reporting UI handoff below, revised through 2026-12-07. It owns the lightweight catalog tree, fixed-size editor/runner, Root/All/Unassigned filter controls, compact summaries, asynchronous preparation, best-effort date persistence, calculation and results/export contracts. Do not use the superseded multiline summaries, old metadata order or old timestamp format from historical drafts.
- Result presentation uses the supplied ordering and precision, three regions with fixed top/footer, scrollable metadata and section tables, section-level ItemsRepeater virtualization, and the agreed JSON appearance settings. Results remain read-only; export reuses the calculated object without querying or recalculating.
- CSV uses commas, escaped fields, UTF-8 BOM, invariant decimal dot without grouping separators and yyyy-MM-dd dates. Metadata, labels, timestamped filename, collision policy and retained partial-file behavior are defined in the current handoff.
- Export the synchronization summary TXT as UTF-8 with BOM, containing the text displayed in the summary popup. Existing English technical-text and original-language business-text rules apply.
- Application-generated technical text in reports, logs and similar outputs is English, including column headings, status labels and diagnostic messages. Business text, such as account/category names and user-entered descriptions, remains in the user's language exactly as stored; do not translate it. This language rule does not change the separately confirmed numeric/date formats.
- Settings missing balancing account is empty and permits other changes; groups/non-base/no selection disable Select. Separator empty/whitespace normalizes to / on focus loss or Save. Trigger change does not start sync immediately. Business saves editable Local fields in one transaction under OP-072. Read uses the existing flat ConfigurationInfo shape. Save accepts editable settings only. LocalConfig.AccountNameAddCurrency is a required bool, default false.
- Manual sync auto-shows summary after progress closes for every outcome. Startup errors/cancellation/conflicts/corrections show summary and then permit Ledger only if access allows. Successful exit closes directly or after correction/conflict summary; failed/canceled exit offers Retry/Exit/Cancel exit. Cancellation completion does not claim Master rollback.
- A failed attempt preserves the last usable workspace. Sync now retries using the installed revision and retained batches.

#### Report failure contract — confirmed 2026-10-08

Invalid persisted report JSON must surface an error from report loading/deserialization; do not replace the definition with empty/default settings or write a repaired value. This is a failure, distinct from a valid definition whose filter selects nothing. OP-070 date-range persistence and OP-037 calculation are separate operations: after successful date save, a calculation failure leaves the saved dates unchanged, shows an error and returns to the report list rather than opening results. Do not roll back the previously committed dates or claim successful calculation. CSV-export failure is handled in the results popup: retain the generated result rows, keep the popup open, show an error and allow an explicit retry of file saving without rerunning the report. No automatic retry or new report persistence is introduced. Existing diagnostic redaction and editor/error rules remain applicable; concrete exception classes remain TQ-07.

#### UI foundations — confirmed decisions and open choices

- MVVM is confirmed by the user, 2026-10-06, after the XAML/code-behind/ViewModel explanation. XAML defines layout/bindings; code-behind handles initialization and UI-specific events; a separate ViewModel holds screen state and commands. Authoritative business validation and persistence stay in existing services called in process.
- CommunityToolkit.Mvvm is selected 2026-10-06 after the manual/generated property-notification comparison. Use its observable-property and command helpers in UI ViewModels. WinUI observable properties use the documented partial-property form. The exact compatible package version remains an implementation/runtime choice; domain/DAL contracts and validation responsibilities are unchanged.
- Dialog hosting is confirmed 2026-10-06: owned WinUI windows for nested editors/pickers, ContentDialog for simple confirmations, and one shared coordinator managing opening/closing, parent blocking, focus restoration and existing catalog/window-type routing rules. The coordinator tracks the chain; individual dialogs retain their UI/ViewModels. This decision does not register popup instances as DI singletons or resolve data-service scope lifetime.
- Current editor, picker and Help popups are centered over the main window, within the available work area. Retain the configured size; do not silently shrink controls or change column widths to fit another monitor. This supersedes the earlier immediate-parent positioning rule for these popups.
- Only the main window has a minimize button; popups have none. The user must close all modal popups before operating the main window, including minimizing, maximizing or resizing it. Do not introduce a minimize/restore-whole-stack command.
- The main window has one normal Windows taskbar icon, allowing the user to return after minimizing it. Popups have no separate taskbar icons. The previously confirmed main-window-only minimize button and modal parent-blocking rules remain unchanged.
- All current catalog/currency editors, transaction/template editors, group/element tree pickers and Help are fixed-size modal windows with a close-only title bar: no minimize, maximize or user resizing. Their sizes come from the corresponding required UI settings objects. Deferred report-result windows retain their separately specified behavior; they are not implicitly included in this change.
- Do not persist or restore runtime size overrides for fixed popups. Reopening uses their configured dimensions. Main-window geometry remains separate runtime state; this rule does not redefine deferred report-result geometry.
- Appearance and column preferences use the portable user-edited settings file described in the 2026-10-10 decision below. Window geometry remains separate local runtime state. Business Local/System configuration is unchanged.
- Appearance, column and fixed-popup size changes are made in the settings file and loaded at startup. Persist main-window geometry separately on exit.
- Missing or invalid appearance settings show a clear startup error and prevent opening the workspace; no automatic fallback or file changes.
- Data-service lifetime is confirmed 2026-10-06. DbContext, repositories, Business services and components depending on that context retain Scoped registrations. All repositories/services in one call share its scope/context; existing compatible Shared singleton helpers are not changed by this rule.
- The boundary matches WebAPI: one request scope around a call, disposed after completion. WinUI explicitly creates a scope for each logical service call, resolves the service within it, waits for completion and then disposes the scope on success/failure. The next call receives a fresh scoped graph/context.
- DAL AsNoTracking reads do not make context reuse across calls safe: write operations attach entities. Tracked entities from one public service call must not remain in the context used by the next UI call. A popup lifetime is not the data-service scope lifetime.
- ViewModels retain detached/materialized DTO/editor values between calls, not DbContext/repository/scoped-service instances. An application-wide UI coordinator/runner uses a scope factory for data calls; it does not capture scoped Business/DAL dependencies.
- The synchronous local-UI decision does not itself change existing service signatures. How the UI integrates any asynchronous service implementation remains an implementation detail; per-call scope disposal must still follow actual operation completion.
- No application classes or lifetime registrations are changed/generated in this documentation turn. Scope-runner wiring remains an implementation detail under TQ-15; the boundary/Scoped policy is settled.

References: [Microsoft MVVM Toolkit](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/), [Microsoft ContentDialog](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.contentdialog). The native dialog limitation must be respected by the chosen stack implementation. The reusable decimal input component and per-call scope boundary are confirmed. Remaining controls, numeric editing/commit behavior, dispatcher/progress/cancellation, scope-runner wiring and cache refresh remain TQ-15.

#### Amount/rate input control — confirmed

Confirmed by the requesting user, 2026-10-06: use one reusable TextBox-based input component that parses decimal directly, uses Windows regional formatting for display rather than editing, and applies AmountPrecision/RatePrecision with caller-specific amount/rate validation. TextBox is built in; the decimal parsing/precision/validation behavior is application-owned and reused across amount/rate fields. All existing amount/rate/empty-value/business validation rules remain binding. No application control or source file is created by this decision.

WinUI NumberBox.Value is double, so its numeric value is not the authoritative exact-decimal amount/rate input. [Microsoft NumberBox.Value documentation](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.numberbox.value?view=windows-app-sdk-1.8). The component choice and focus-loss/Save validation and formatting boundaries are settled; remaining numeric-input details stay under TQ-15. [Microsoft TextBox documentation](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/text-box).

- While editing amount/rate text, allow unfinished values such as a minus sign or a number ending with the decimal separator without immediately reporting an error. Validate on focus loss and on Save. Apply configured precision and the existing rounding rule at those boundaries, not after every keystroke. If validation fails, preserve the entered text, show an error beside that field and prevent saving until corrected. Existing empty-value and caller-specific amount/rate rules remain binding.
- On entering an amount/rate field, select its entire value for replacement and use plain, unformatted editing text without thousands grouping or regional formatting. Apply display formatting after focus leaves a valid field. Use a dot as the decimal separator while editing, regardless of Windows regional settings; for example, edit 1234.56 and format it regionally only after focus loss. Pasted input uses the same plain dot-decimal format: ignore surrounding whitespace, but reject currency symbols and thousands separators under the existing field-validation rules. The numeric keypad decimal key inserts a dot regardless of Windows settings. Accept simple decimal numbers only; calculator expressions and scientific notation are unsupported. If Save encounters invalid input, focus the first invalid field and preserve the other entered values.

#### DecimalBox precision — confirmed

Confirmed by the requesting user, 2026-10-09: the reusable control is `WinUi.Controls.DecimalBoxControl.DecimalBox`, located in `backend/WinUi.Controls/DecimalBoxControl`.

- Set `Precision` in C# or XAML. It specifies fractional decimal places, accepts integers from 0 through 28, and defaults to 2. Out-of-range assignments are rejected.
- The always-visible inline spin buttons use an exact decimal step of `10^-Precision`: precision 0 gives 1, precision 2 gives 0.01, and precision 4 gives 0.0001.
- Round valid input with midpoint-to-even on focus loss or an explicit `TryCommit()`, rather than after each keystroke. Hosts call `TryCommit()` before saving.
- Assigning `Value` rounds it to the current precision. Changing `Precision` rounds the current committed value immediately and updates the spin step.
- `Value` is nullable `decimal`; caller-specific required-value and range validation remain separate. The control's 0–28 precision range does not change the permitted business AmountPrecision/RatePrecision configuration ranges.
- The Columns dialog sets `Precision = 2` for all width fields, including Currency.

C# configuration:

```csharp
new DecimalBox
{
    Precision = 4,
    Value = 10m
};
```

XAML configuration, with `controls` mapped to `using:WinUi.Controls.DecimalBoxControl`:

```xml
<controls:DecimalBox Precision="4" />
```

#### Date/time controls — confirmed

Confirmed by the requesting user, 2026-10-06: use built-in CalendarDatePicker for calendar dates and built-in TimePicker for transaction time. Transaction time display/input is 24-hour HH:mm without seconds; this replaces the earlier seconds-capable custom input proposal and HH:mm:ss UI requirement in BRD. Configure the TimePicker clock as 24HourClock.

The native TimePicker ignores seconds. Confirmed by the requesting user, 2026-10-06: save seconds as 00 for a new transaction or when the user changes an existing transaction time. If the existing time is unchanged, preserve its stored seconds. Keep the original time value distinct from the minute-only control value so initialization or editing other fields does not silently clear seconds. UTC transaction timestamps and date-only semantics remain as previously defined; no stored field-type change or database-wide timestamp truncation/migration is authorized. The separate report default-name format remains unchanged.

References: [Microsoft CalendarDatePicker](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/calendar-date-picker), [Microsoft TimePicker](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/time-picker).

#### Flattened ListView tree — confirmed foundation

- Star filtering retains starred rows and required ancestor paths without removing hidden nodes from the underlying tree. Search stays enabled; entering nonblank search text or invoking Next/Previous clears the star filter and searches the whole applicable tree. This supersedes the earlier search-disable rule.

Source: requesting user's row-ViewModel proposal and confirmations, 2026-10-06. Visual reference: [TreeGrid.png](../sources/TreeGrid/TreeGrid.png). The reference establishes a combined hierarchy with aligned data columns and no connector lines; its task-specific columns do not replace the bookkeeping catalogs' defined columns.

- Use a reusable ListView-based flattened tree. Each row uses a common column layout, with an indented name/expander area in the first column. Keep the other column boundaries aligned. Native TreeView and third-party TreeGrid components are not selected for this approach.
- Keep the complete set of detached row ViewModels separately from the observable VisibleRows collection bound to ListView.ItemsSource. An IsVisible property alone does not filter the collection. Preserve row identities and existing row instances when updating the visible collection in the established hierarchy/order.
- A row represents exactly one group or one element; GroupModel and ElementModel are mutually exclusive. Retain a stable identity and parent association. IndentLevel follows hierarchy depth; an element is one level below its parent group. These are UI state concepts, not new persistent models or service DTO contracts.
- IsOpened belongs to group UI state. A row can appear only when every ancestor is open and the existing mode/filter permits it. Collapsing an ancestor hides its entire descendant range without clearing descendants' own expansion flags. Reopening traverses only open ancestor paths; closed subgroups remain visible while their descendants remain hidden.
- Recalculate the visible projection after expansion/collapse and relevant hierarchy/filter changes, then update the existing bound collection. ListView supplies row selection, scrolling and virtualization; hierarchy visibility and permitted drag/drop actions are application responsibilities. Preserve the virtualizing list layout with a constrained viewport.
- Dropping between sibling rows reorders the dragged item within that sibling sequence: groups among groups, elements among elements. Show an insertion line for reorder placement. Dropping onto a group retains the existing move-into-group behavior and main-window Shift-merge exception. Existing catalog/mode permissions remain binding.
- Favorites only does not disable sibling reordering or permitted moves into another group. Dropping between two visible siblings places the dragged item immediately after the preceding visible sibling in the complete sibling sequence, including hidden items; the user example is insertion after Order 5 and before visible Order 9 at Order 6. Dropping at the start places the item first in the complete sibling sequence. First position retains the existing zero-based stored Order = 0; the numbering convention does not change. Keep the established separate group/element sequences and mode permissions.
- Show a not-allowed cursor for invalid drop destinations and make no change, including when a group is dragged into its own descendant. Existing domain validation remains authoritative.
- While dragging near the top or bottom edge of the tree viewport, automatically scroll so destinations outside the visible area can be reached.
- Escape during an active drag cancels only that drag, without closing the current popup or changing stored data. Groups expanded by hover during the drag remain open after a drop or cancellation.
- Report row check state uses a nullable Boolean: true checked, false unchecked, null partial. It represents BR-024's existing report selection rules across the underlying tree, including hidden descendants; ordinary management trees do not show these checkboxes.
- For mouse interaction, only the expander arrow toggles expansion. Ordinary row clicks select; existing double-click edit/select rules and independent star/checkbox interactions remain applicable.
- When the tree row area has keyboard focus, Up/Down selects the previous/next visible row. Right Arrow expands a closed group; on an expanded group it selects the first visible child, if any. Left Arrow collapses an expanded group; otherwise it selects the parent, if any. At the root, the parent-navigation action does nothing. Navigation uses the actual hierarchy even beyond the visual indentation cap and preserves existing picker eligibility rules.
- With a row focused, Shift+Enter edits the selected group/element in management views and editable selection popups. Plain Enter selects an eligible row in selection popups; it does not edit in current main grids. In a tree search textbox, Enter finds the next match and Shift+Enter finds the previous match. These replace the older Enter-to-edit rule. Home/End selects the first/last visible row. Deferred report activation and checkbox-tree behavior remain separate; Space toggles report checkboxes under the report propagation rules.
- After saved catalog changes, refresh affected open screens and pickers when they become active again. This includes returning from a nested picker canceled after independently saving catalog changes.
- During tree refresh, preserve expanded groups, selection and scroll position where possible. Previously confirmed rules for revealing added/moved items and other explicit selection/visibility outcomes take priority.
- If refresh fails, keep the previous rows visible, show an error with Retry, and disable editing and selection confirmation until refresh succeeds. Cancel/Close remains available.
- Ordinary local SQLite loading and editor saving use synchronous execution from the UI action, as requested by the user. Do not add progress indicators, progress popups or temporary busy-state input/Save/close guards for these short operations. Existing validation, error reporting, transaction rollback and explicit refresh-failure rules remain applicable. This decision does not change synchronization or first-use creation/attachment progress and cancellation flows. Expected short duration is a design assumption, not a measured performance guarantee.
- Indentation uses an empty layout spacer in the first column, with width equal to min(IndentLevel, 8) multiplied by a shared indentation step. Only the hierarchy/name area shifts; the other columns stay aligned. A monospace font is not required. The exact step remains a layout choice; 16 units was an example, not an accepted fixed value. Confirmed by the requesting user, 2026-10-06.
- If collapse removes the selected descendant from VisibleRows, transfer selection to the collapsed group. Preserve selection outside that subtree. Apply existing picker eligibility rules to the resulting selection.
- Keep column headers visible during vertical scrolling, aligned with their row columns; headers do not invoke sorting. Use single-line row text with ellipsis on overflow, without cell or row-text tooltips. Horizontal scrolling is not allowed. Configure column widths only through the portable UI settings file, loaded on restart. Do not expose a Columns popup or maintain a competing per-view width store. Prevent widths that hide essential row controls, including expanders, checkboxes and favorite stars. In version one all columns remain visible in their fixed order. Use the configured window/popup width and configured column widths; fixed popups cannot be resized. All grid/tree column headers are horizontally centered. Names and descriptions in data rows are left-aligned; amounts and rates are right-aligned; stars and checkboxes are centered within their allotted space. The currency-name text in the Account tree is centered. Cap visual indentation at eight steps, using a fixed constant of 8. Rows deeper than level 8 use the same visual indentation as level 8. Preserve actual hierarchy depth, parent relationships and expand/collapse behavior; this is a display limit only.
- Tree interaction and column/header decisions recorded in this document are settled; TQ-15 tracks remaining implementation integration. This choice does not authorize application implementation or change service scope boundaries.

### Boundary and proposal status

The service catalog below is a logical API/BFF contract, not a deployment diagram. Local operations must work offline; listing them does not require HTTP or a cloud round trip. Unless explicitly confirmed elsewhere in this document, paths, verbs, transport statuses, class names, layers and projects remain unselected. No C# source, implementation tasks or tests are created by this document.

All schema types, nullability, DTO directions, exposed fields and assignments are **proposed** unless explicitly stated as confirmed in this document. Business requiredness comes from BRD; it does not approve a particular serialization shape. Entity revisions and snapshot versions use confirmed signed 64-bit integers (`int64`). GUID identities for persistent business entities are confirmed; registration/operation identities and authentication-session representation remain proposed. Amounts and rounded BaseAmount use AmountPrecision; rates use RatePrecision. AmountPrecision/RatePrecision ranges and fixed SQLite scaling are confirmed below; calculation bounds follow the confirmed decimal/storage-limit policy below.

### Confirmed naming and Currency scope — 2026-09-30

The requesting user confirmed that existing code names are the correct contract names: CurrencyRate.Date (formerly EffectiveDate), Transaction.DateTime (formerly OccurredAt), and System configuration AmountPrecision/RatePrecision (formerly APr/RPr). Use these names in persistent schemas, corresponding DTO fields and active explanations. Date remains a calendar date without timezone conversion; DateTime remains a UTC instant. The precision names still mean fractional decimal places, with the same ranges, defaults, rounding and immutability. This is a naming correction, not a change to those semantics. The unrelated DiagnosticEvent.OccurredAt field is unchanged.

PM-010 is named Report, replacing SavedReport; it still stores report instructions, not calculated results. DTO-013 is correspondingly named ReportInfo. Stable PM/DTO/OP IDs and report behavior remain unchanged.

Currency has no Description property or corresponding DTO field. CurrencyRate.Description remains optional. The user reaffirmed this rule on 2026-10-08; BRD 0.218 BR-009/BR-013/BR-014 is aligned. Earlier clarification entries retain their historical terminology and are superseded by this decision where inconsistent.

### Subdomain ownership and current work scope — 2026-10-01

The user selected five subdomains, each with its own solution folder and Contracts/Impl projects. These are project responsibility boundaries, not separate databases or deployments. Shared persistent business entities remain in Business.Models.

| Subdomain | Responsibility |
| --- | --- |
| Business | Catalogs, currencies/rates, accounts, transactions, templates, account balances and internal read-only configuration access through IConfigOperation. SVC-002–007. |
| Setup within Synchronization | SVC-001 coordinates Local setup. Master administration uses SVC-014 via IMasterAdapter. The redesigned server contracts are described in [Master administration](#master-administration-database-and-contract-boundary). Business owns Settings. |
| Reporting | Saved Turnover/Balance definitions and classification-period report calculation. SVC-008. Existing Business account-balance APIs remain unchanged; Reporting Balance valuation is a separate projection. |
| Synchronization | Change capture/transfer, conflicts, recovery and synchronization diagnostics. SVC-010/011. |
| Master (cloud target) | Master.Contracts and Master.Impl own registry lifecycle and synchronization using both DALs. The existing Administration application domain remains outside this scope. |

Historical sequence, corrected by the user on 2026-10-08: first align the persistent models, Business services, DAL and fresh-database SQL/seed scripts, then deliver the Business-only WinUI flow. That earlier increment deferred Reporting. The November 2026 instruction now resumes Reporting requirements and technical drafting under BRD 0.219; it does not authorize Reporting implementation or approve the complete requirements package. Other domain sequencing is outside this Reporting revision.

Business reads configuration internally through IConfigOperation. Business ISettingsService owns external Settings reads and Local settings writes in the iteration after Setup. OP-065 and SVC-013 remain retired. SystemConfig is initialized once; Local has no editable fields and no Local SystemConfig changes are captured or sent to Master. Only Master updates CurrentRevision. The balancing account uses fixed EntitiesIds.BalancingAccountId, not an editable setting.

The frontend owns the unsaved balancing-entry action. Existing Business UI decisions are sufficient to proceed with the scoped flow; raise only concrete integration gaps or contradictions, not a new broad discovery round. Use stored configuration for Business behavior without implementing Setup editing. Package selection, scope-runner wiring, modal-window integration and refresh wiring are implementation tasks within confirmed behavior. Resolve actual contract gaps when encountered; do not treat deferred-domain questions as prerequisites for this increment.

#### Open-editor account deletion protection — confirmed 2026-10-08

The popup coordinator maintains a UI-only registry keyed by each open existing transaction/template editor. Its account-ID set follows the editor's current entries, including unsaved account selections, and is updated when entries or account selections change. Every UI account-delete action checks this registry before invoking the service; a referenced account cannot be deleted. Closing the editor, including Cancel, removes its registration. Existing service validation independently protects persisted references.

New unsaved transaction/template editors do not register this protection: if an account is independently deleted, their affected entries are removed under the established rule. The registry stores identities only; it does not retain a service scope, DbContext or tracked entity, and creates no persistent lock.

### Business increment integration and acceptance

- Startup assumes an existing Local database with compatible schema, seed data and configuration. Start at the unfiltered newest-300 Ledger. First-use provisioning, migration and online authorization/synchronization flows are deferred.
- WinUI calls existing Business service contracts in process. Create and dispose a fresh service/DbContext scope per completed logical call; editor state and returned data remain detached. No local WebAPI host is required.
- Connect the Ledger and transaction/template actions, the five Business catalog trees and their nested pickers/editors, and currencies/rates. Reuse the confirmed table, modal, numeric, date/time, validation and refresh behavior.
- Implement applicable accepted Business contract changes, including account-name generation reading AccountNameOrder, AccountNameSeparator and AccountNameAddCurrency, without pulling deferred Setup or Reporting functionality into this increment. Read configuration through the existing Business arrangement; do not restore retired OP-065/SVC-013.
- Verify an end-to-end run on a prepared Local database: startup and Ledger load; transaction add/edit/save/cancel and persisted reload; account-filtered cumulative amount; catalog/picker independent saves and deletion guards; template use; currency/rate editing; orderly exit. Validate changed service contracts and persistence through appropriate existing tests as implementation proceeds.
- Full-product handoff gaps remain recorded below. They are not automatically blockers for this increment; only gaps affecting its actual execution require resolution.

## Role and Use-Case Traceability

| BRD role/capability | Retained meaning | Detailed use cases / operations | Authorization source | Status |
| --- | --- | --- | --- | --- |
| ROLE-001 | Sole owner; offline user/cloud owner | All UC rows below | BR-001–BR-005 | Business role confirmed; enforcement TQ-03 |
| ROLE-002 | Requirements approval | Non-system: approve documents, not an application endpoint | BRD Roles/Approval | Non-system |
| BC-001 | Initial creation | UC-001-04, followed by UC-002-06 if synchronization is enabled | BR-001–005, BR-017 | UC-001-01 through UC-001-03 describe the former test release. |
| BC-002 | Open, switch, attach or disconnect | UC-002-04 through UC-002-08 | BR-001–005, BR-041 | UC-002-01 through UC-002-03 describe the former test release. |
| BC-003 | Organization | UC-003-01–UC-003-06; OP-005–OP-013 | BR-006–BR-009, BR-011 | Proposed |
| BC-004 | Currencies/accounts | UC-004-01–UC-004-09; OP-009, OP-014–OP-020, OP-022–OP-023, OP-025 | BR-008–BR-017, BR-021 | Proposed |
| BC-005 | Transactions/balances | UC-005-01–UC-005-06; OP-026–OP-031, OP-057–OP-060, OP-061, OP-064/066–069 | BR-015–BR-021 | Proposed |
| BC-006 | Templates | UC-006-01–UC-006-04; OP-009, OP-033–OP-036 | BR-022 | Proposed |
| BC-007 | Report calculation | UC-007-01–UC-007-02; OP-005, OP-009, OP-037 | BR-023–BR-027 | Proposed |
| BC-008 | Saved reports | UC-008-01–UC-008-04; OP-038–OP-040 | BR-025, BR-028 | Proposed |
| BC-009 | Synchronize and clean up | UC-009-01 through UC-009-06, OP-041–047 | BR-005, BR-029–037, BR-041, BR-045 | See the current registration and snapshot rules. |
| BC-010 | Recover | UC-010-01 through UC-010-04, OP-043/046/047 | BR-038–042 | See restart after installation. |
| BC-011 | Retired: expiry replacement | UC-011-01–UC-011-02 and OP-049 retired | BR-041–BR-042 | Removed 2026-10-22 |
| BC-012 | Outcome/logging | UC-012-01–UC-012-02; OP-050–OP-052 | BR-043 | Proposed |

## Detailed Use Cases

[Redesigned Databases scenarios](#databases-actions-and-manual-review-scenarios) cover offline setup, online actions and recovery. UC-001-01 through UC-001-03 and UC-002-01 through UC-002-03 below describe the earlier local test release.

All cases inherit ROLE-001 and their numbered parent BC. Normal local actions require an installed usable local copy; retained batches permit offline work. Editing is blocked during sync/wait. Local folder Setup works offline. Manual network actions allow any connection; automatic start requires Wi-Fi. These are shared preconditions, not extra login requirements.

Each row is a compact manual-test scenario specification: main flow states the action and expected result; alternatives state rejection/exception outcomes. Concrete test data will be chosen during verification. Reading these cases does not authorize implementation. Each listed operation appears in API/BFF Service Contracts. Operation names there resolve the IDs here.

| UC | Name / main flow and expected result | Alternative flows / expected result | API/BFF operations |
| --- | --- | --- | --- |
| UC-001-01 | Inspect the installation’s LocalDb before opening the workspace. | Missing or critically corrupted opens Setup. Access failure offers Retry / Exit. An incompatible schema blocks use and preserves the file. | OP-001 |
| UC-001-02 | List Master Ids and offer Create, Connect and Exit. Require selection for Connect. | Allow Create even with existing Masters. Root failure offers Retry / Exit and disables both actions. No Refresh command. | OP-076/077, OP-003/004 |
| UC-001-03 | Open a separate Create popup. Select base currency and precisions. Create Master, register, download, install and acknowledge. | Back, X or Esc returns to the list and resets fields. Preserve a published Master on later failure. Recheck startup state before routing. | OP-003/014/075/078/079/046/047, OP-001 |
| UC-002-01 | Open an available LocalDb offline without login. | Allow offline use with retained batches. | OP-001/043 |
| UC-002-02 | Select Master and choose Connect. Register, download, install and acknowledge. | Incompatible Master prompts for an application update and returns to selection. Before installation, retry manually. After installation, open the workspace. | OP-076/077/004/079/046/047, OP-001 |
| UC-002-03 | An independent installation starts its own Setup session and can create or connect on the same computer. | Use a fresh LocalDatasetKey. Other installations and existing registrations remain unchanged. | OP-001/076/077/003/004/078/079/046/047 |
| UC-003-01 | Merge category groups: choose source/destination; move source elements/children, delete source, show updated tree. Same behavior applies to other group types. | Descendant destination/root source rejected; parent/ancestor/root destination permitted; incoming unique-name collisions repeatedly append `_1`. After a successful merge, select the destination group and scroll it into view, expanding its ancestor path as needed (BRD Main Navigation). | OP-005, OP-007 |
| UC-003-02 | View a same-type tree including root and direct root elements. | Root not duplicated as its own child; three common columns, plus CurrencyName for the account tree. | OP-005, OP-009, OP-062 |
| UC-003-03 | Create/edit non-root group; trim and validate Name/Description; save. | Blank/duplicate sibling name or root edit rejected; Description optional. | OP-005, OP-006 |
| UC-003-04 | Move non-root group and display new hierarchy. | Cross-type/cycle move rejected; individual forbidden name collision rejected. | OP-005, OP-006 |
| UC-003-05 | Delete empty non-root group; refresh tree. | Root/nonempty group deletion rejected. | OP-008 |
| UC-003-06 | Create/edit/move/delete Category, Project or Correspondent. | Duplicate name in group, blank Name or deletion while account references it rejected; renaming leaves Account Name unchanged. | OP-009–OP-013 |
| UC-004-01 | Load bundled offline currency profiles with permanent Id, Code, EnglishName and Symbol. | Unique identities/codes; no runtime regional enumeration. | OP-014 |
| UC-004-02 | Create currency with initial rate; base unchanged. | Duplicate ISO/nonpositive rounded rate rejected. | OP-015, OP-016 |
| UC-004-03 | Edit only currency Name (1–6 characters after trimming). | Code, Symbol and EnglishName are immutable; creation copies catalog Code to Code and Name. | OP-014–OP-016 |
| UC-004-04 | Delete unused non-base currency. | Base/used currency deletion rejected. | OP-018 |
| UC-004-05 | View/add/edit ordinary dated rates; a separate Delete action removes ordinary rates in the selected currency/date range; edit initial rate value. | An existing currency/date is updated rather than rejected as a duplicate; pre-minimum ordinary date, nonpositive rate or changing hidden initial date rejected; range deletion skips the initial rate rather than rejecting the request; base rate fixed 1. | OP-017, OP-019, OP-020 |
| UC-004-06 | Create account with currency/group, optional classifications and generated or edited name. | Missing required values rejected; duplicate Account Name allowed; missing classification slots keep separators. | OP-009, OP-022, OP-025 |
| UC-004-07 | Edit/move account or reclassify it; future reports use current classification. | Currency immutable after the first successful account save; classification changes do not rename account. | OP-009, OP-022 |
| UC-004-08 | Delete unreferenced account. | Any transaction/template use still referenced blocks deletion even at zero balance. | OP-023 |
| UC-004-09 | Restore Name from Local naming order/separator/current classifications and optional account-currency suffix. | Blank new Name uses default on Save; explicit Restore is one-time; existing/manual names do not auto-change. All-empty checked slash name //(UAH). CurrencyId input retained; AccountNameAddCurrency is read from LocalConfig, not passed by the caller. CurrencyId may be null when AccountNameAddCurrency is false; a valid currency is required when true. | OP-025/022; PM-012 |
| UC-005-01 | Enter balanced transaction with at least two valid entries; save activates automatically. | Blank Amount is zero; repeated accounts/zero entries allowed; invalid time/rate/missing account rejected; fewer than two valid entries saves as Draft; overflow shows error without changing existing data. | OP-026, OP-027, OP-057–OP-060, OP-061 |
| UC-005-02 | Save a new or existing transaction with zero/one valid entry or an unbalanced total as Draft; exclude from calculations and show a persistent Draft warning. | Every present entry requires a valid account, positive rate (base rate 1) and numeric amount, including zero. Date and numeric validation still apply; a previously Confirmed transaction may return to Draft. | OP-027 |
| UC-005-03 | Edit and save under PM-006; after commit, read fresh complete data for displayed transaction IDs and refresh cumulative amounts. | Invalid data rejects without changes; Draft transitions follow PM-006. If the edited row no longer matches, remove it and warn without refilling the vacant place. Navigation performs a fresh capped query. The exact displayed-ID refresh contract remains TQ-05. | OP-026/027/057–060; refresh operation assignment unresolved |
| UC-005-04 | Delete one transaction or all transactions matching a validated filter; recalculated totals omit deleted Confirmed transactions. | Validate filter criteria before mutation. No matches is success; a database failure rolls back all affected aggregates and sync flags and raises a critical exception. The five filter variants are defined by OP-064/066–069. | OP-028, OP-064/066–069 |
| UC-005-05 | Duplicate transaction values with time now; review/save. | Cancel saves nothing; date change does not replace copied rates. | OP-029, OP-027 |
| UC-005-06 | Restore applicable rate or calculate account balances on demand. | Base rate 1; changing date does not replace rates. Accounts UI is management-only; filtered Ledger displays last matching entry cumulative amount. Existing balance API retained. | OP-030/031/061 |
| UC-006-01 | Create/edit empty, single-entry or unbalanced template with unique Name and optional Description; Description is visible and independently editable. | Every existing entry needs account; account currency was already fixed at account creation. | OP-009, OP-033 |
| UC-006-02 | Apply template into transaction editor with applicable rates/Description. | Zero/single-entry or unbalanced results may save as Draft with a warning; every present entry must be valid. User may repair now, save for later, or cancel. | OP-034, OP-027 |
| UC-006-03 | Create template from active transaction or draft, copying accounts/amounts/Description. | Target group/name must satisfy template rules. | OP-036, OP-033 |
| UC-006-04 | Delete template through its normal lifecycle. | Uses the shared entity deletion rules and aggregate lifecycle; failures leave the entire operation unchanged. | OP-035 |
| UC-007-01 | Run saved Turnover/Balance report through date popup using Run/Enter (Run anyway when confirmation is required); read-only tables and CSV. | Prepare dates and obtain Run anyway confirmation before a best-effort date-only write; a failed write does not block calculation; explicit reversed dates block; automatic empty range gives No matching data. Apply BR-026/027. | OP-074/070/037; DTO-037/038/014; date-save orchestration OP-070 |
| UC-007-02 | Choose classification checks in readonly full-tree popup with Root and external All/Unassigned and partial/inherited descendants. | All toggles tree plus Unassigned; Root toggles only the tree; partial choices derive indeterminate states; search leaves checks; no favorites/catalog mutation. OK returns pending choices, Cancel keeps previous choices. | OP-005/009/037; Windows UI integration |
| UC-008-01 | Save report Name/Description/ReportGroup/Favorite/instructions; default yyyy-MM-dd HH:mm:ss; duplicates allowed. | Blank Name rejected; common group/picker/favorite rules apply. Group/favorite/order fields follow shared catalog conventions; projection alignment remains TQ-16. | OP-039; PM-001/010 |
| UC-008-02 | Reopen saved report on actual hierarchy; apply explicit choices, even redundant after moves. | Ignore missing identities; reapply if they return; never rewrite saved JSON just by reading/running. | OP-038, OP-037 |
| UC-008-03 | Full settings Save cleans all selections, including rename-only edits; period Run attempts to remember changed From/To alone without making persistence a calculation prerequisite. | Read/run/hierarchy and period save never normalize saved identities/overrides or change other settings. | OP-038/039/070 |
| UC-008-04 | Delete saved instructions only. | Accounts/transactions untouched; calculated results were not persistent business data. | OP-040 |
| UC-009-01 | Staged Settings This device/Shared with Save/Cancel and unsaved navigation/exit prompt. | Immutable values readonly; balancing nullable/base-only; Add currency initially false; separator normalizes; failed Save retains entered/prior saved values. Business saves editable Local fields atomically under OP-072. | OP-071/072; Windows UI integration |
| UC-009-02 | Manual Synchronize/retry against a pre-provisioned Local, modal stages/Cancel; close progress then auto-show latest summary for all outcomes. | Editing blocked while waiting/running/handling cancel; cancellation awaits service; resume editing on completion. | OP-043–050; Windows UI integration |
| UC-009-03 | Automatic start/exit sync obeys connectivity/trigger rules and summary/navigation flow. | A failed attempt allows offline startup; successful exit may wait for correction/conflict summary; failed/canceled exit offers Retry/Exit/Cancel exit. | OP-043–050; Windows UI integration |
| UC-009-04 | Resolve whole-item conflicts by priority, validity overriding; restore dependencies, deduplicate currencies and rename conflicts. | Unresolvable valid-result failure explains/logs; no weakened accounting/currency-immutability rules. No content-field merge; catalog ordering follows its separate contract. | OP-043, OP-045, OP-052 |
| UC-009-05 | No-change synchronization does not allocate a business revision; download if Master is newer and acknowledge installation. | Check both uncaptured changes and durable pending batches. For cloud registration expiry and cleanup apply UC-009-06. | OP-043, OP-046, OP-047 |
| UC-010-01 | Retry immutable durable batches; Master recognizes already applied identities. | Preserve pending work on failure; never apply an accepted batch twice. | OP-043 |
| UC-010-02 | Download latest published snapshot, install safely and acknowledge actual revision. | Restart interrupted downloads; immutable snapshot stays consistent. | OP-043, OP-046, OP-047 |
| UC-010-03 | Cancel active workflow through CancellationToken or lose communication. | Current cancellation/install boundaries govern preserved state. Never roll back published Master; retry OP-043. | OP-043 |
| UC-011-01 | Retired: inactivity never deletes Local data or forces Download. | Master rejects batches from an expired registration under BR-041. | OP-049 retired |
| UC-011-02 | Retired: expired-copy replacement removed. | Removal of the registration preserves the Local and its pending edits. | OP-049 retired |
| UC-012-01 | Readonly latest-session sync summary of received counts/conflicts/corrections/errors and optional TXT Save to file. | Omit zeros/uploads; new attempt replaces result, closure discards it. Summary export differs from detailed diagnostic-log export. | OP-050; Windows UI integration |
| UC-012-02 | Detailed failure logs with a seven-day window applied at startup. | Diagnostic Share/Export unselected; confirmed TXT summary export remains allowed. Cleanup TQ-08. | OP-051/052 |

## Persistent Model Schemas

### Schema decision status and shared contracts

Except for explicitly confirmed contracts below, type/nullability/identity choices in this section remain **proposed**. Sources authorize the business concepts, not these exact storage fields. `Required` means non-null; `Nullable` allows null. Arrays can be empty unless a stated rule says otherwise. `enum` values and `object` fields are explicitly described below. Creation-time AmountPrecision/RatePrecision define decimal scales; SQLite scaled-integer representation is confirmed below; calculation bounds and overflow rejection follow the confirmed decimal/storage-limit policy below.

Confirmed identity for persistent business entities (PM-001–PM-010): `Id: uuid / Required` (GUID). Except for fixed roots, permanent Currency catalog identities and the fixed balancing account, generate identity at creation, including offline Local creation, and preserve it through edits, moves, synchronization, deletion and restoration. Parent/foreign-key references use the same GUID identities. Independent creations normally have distinct identities; currencies from the same profile share its permanent identity; no auto-increment identity allocation or routine synchronization-time ID renumbering is used. TransactionEntry and TemplateEntry still have generated row identities, but their replacement-on-save contract below is an explicit exception to preserving identities through aggregate edits. The confirmed sync contract applies to independently synchronized entities (PM-001–PM-006, PM-008, PM-010). PM-007 and PM-009 have no independent tracking fields: entry changes mark the parent Transaction or Template as modified. On aggregate creation, create the complete entry set with generated row IDs. On aggregate edit, delete the old entry set and create the complete replacement set with new row IDs. Entry DTOs do not need IDs or row matching. Account references, amounts, rates where applicable, and entry order determine the new set. This does not authorize replacing the parent identity or regenerating IDs of unrelated entities.

#### Favorite flags — confirmed 2026-09-28

PM-001, PM-002, PM-003, PM-005 and PM-008 include required persisted IsFavorite: bool for each group, element or currency, defaulting to false on creation. Reports use the same required persisted IsFavorite bool, default false, under BR-028/044 and the confirmed PM-010 contract. Users can mark/unmark favorites on non-root groups, elements and currencies and filter by that flag in the first release. All six root groups have IsFavorite fixed to false; UI must not offer a favorite toggle for them, and save/sync validation must preserve this invariant regardless of conflict priority. Changing IsFavorite adds ModificationType.Content, preserves any Order bit, and uses the shared EditRevision content-conflict rules, including the same-Local priority exception. IsFavorite does not use the special Local-wins Order policy. Template favorites participate in whole-template content synchronization. No inheritance/cascade to descendants is selected. Favorites filtering retains the ancestor path to matching favorite groups/elements, including non-favorite parents and the root as needed. These ancestors are navigation context only, not favorite matches; no flags or sync metadata change merely because the path is displayed. Opening a favorite group does not bypass the active favorites filter: show only favorite descendants, plus non-favorite ancestor groups needed to reach them. Other non-favorite children remain hidden; favorite status is not inherited.

Catalog DTO projections/mutations expose IsFavorite and parent/group identities. Favorites filtering is the frontend responsibility: retain favorite rows and the ancestor paths needed to reach them, without changing stored flags. No Business filtering operation is required. Favorites filtering does not change persisted collection Order or the separate subgroup/element sequence rules.

#### Catalog ordering — separate synchronization contract

Confirmed 2026-09-27, extended 2026-09-28: ordering of child groups (PM-001) and grouped elements (PM-002, PM-005, PM-008) is shared data, synchronized separately from entity content. Each ordered catalog entity has a required persisted Order field of signed 32-bit integer type (int32). Each parent has two independent sequences: Children (direct subgroups) and Elements (direct elements). The user does not see a mixed subgroup/element list. Normalize Children to 0..G-1 and Elements to 0..E-1, where G and E are their respective accepted member counts. No shared index space or cross-collection tie exists; both sequences can start at 0. Empty collections have no Order values to assign. The self-parent root is excluded from Children and its numbering. Apply the merge, priority, append and GUID tie-break rules below independently to each collection. TransactionEntry/TemplateEntry Position remains part of its parent aggregate under PM-007/009, not this contract. Currency (PM-003) also supports manual ordering under this same separate synchronization contract. The currency catalog is one independent sequence per business dataset: required persisted Order: int32, normalized to 0..C-1 for C accepted currencies. Apply the same priority-relative order, GUID ascending tie-breaks, append-missing rule and post-merge normalization. Currency ordering changes do not modify currency content or its content revision or Content flag. This decision does not apply manual ordering to CurrencyRate records.

For each collection, first resolve content, accepted membership and deletions. Content uses EditRevision and the Content bit with the shared conflict-priority rules, including the same-Local exception; ordering is handled independently. A Local member with the Order bit set supplies its local Order regardless of the configured content priority. Without that bit, retain the accepted Master order. No OrderRevision or separate IsOrderModified boolean is selected; ModificationType carries the per-member Order flag. Ordering alone must not overwrite content or increment EditRevision.

After membership/content reconciliation, initialize each accepted new member with the Order supplied in its creation payload, without requiring an Order bit. For existing members, select Order independently: use Local Order when its Order bit is set; otherwise retain accepted Master Order. Sort the merged values by Order ascending, then Id (GUID) ascending, and assign consecutive 0..N-1 positions. Concurrent changes may therefore shift the intended local or master placement; this outcome is explicitly accepted, and no exact drag-and-drop intent replay is required. Accepted members absent from the selected ordering sequence are appended in GUID ascending order before final renumbering. Never restore deleted/rejected members merely because they appear in an order list. Apply this procedure independently to each subgroup, element and currency collection. The previous unconditional configured-priority collection selection is superseded. Confirmed GUID comparison: represent each Id as a canonical lowercase GUID string in 8-4-4-4-12 hexadecimal format (xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx, without braces), then compare strings ordinally in ascending order. Master and every Local use this same rule for equal-Order tie-breaks and ordering appended members; comparison is culture-independent. This defines comparison only, not physical GUID storage or a change of identity.

Local flag rules (confirmed 2026-09-28; creation rule updated 2026-10-01):

- New tracked entity, including an ordered catalog member: None. EditRevision null identifies a new, never-submitted creation. Its creation payload includes all content and the initial Order where applicable, without requiring modification flags. ModificationType describes subsequent edits, not creation; later content edits and reorders set their applicable bits under the existing edit rules.
- Content edit: add Content without clearing an existing Order bit.
- Reorder: add Order on every member whose numeric Order changes, without adding Content for ordering alone. Confirmed 2026-10-01: one reorder API operation saves all affected rows and their modification flags in one local SQLite transaction. Updates are prepared per row and committed once; failure rolls back the entire reorder so the previous persisted order and flags remain intact. Existing Content bits are preserved.
- Move to another group: add Content | Order on the moved member; normalize source/destination collections and add Order to siblings whose positions change.
- Delete: set DeleteRevision to 0 and preserve EditRevision and existing Content/Order flags. Normalize surviving catalog members and flag their changed Order. Restore before capture clears DeleteRevision and preserves prior edit flags. Capture always includes Local deletion markers, regardless of flags. Durable JSON persistence and Local acceptance share one transaction: hard-delete captured deletions, then clear flags and assign sentinel 0 to surviving new rows.
- An existing Content bit survives all order-only operations. Captured bits clear atomically with durable saving of their outgoing delta batch. Later local edits set the appropriate bits again. Uncertain/failed synchronization preserves the saved batches and any newer uncaptured flags.

These flags are per entity, not per collection. TransactionEntry/TemplateEntry Position remains part of parent aggregate content: changing entry positions marks the parent Content, not independent entry Order flags. Edits to unordered tracked entities use Content only; creation uses None. IsModified is no longer stored; if a convenience indicator is needed, ModificationType != None indicates edits not yet captured in a batch, not new creations or all pending synchronization work.

Confirmed change-detection rule (updated 2026-10-01): synchronization is pending when at least one durable outgoing batch exists OR any tracked entity has EditRevision null OR any tracked entity has ModificationType != None OR DeleteRevision is 0. EditRevision null identifies an entity awaiting batch capture even when ModificationType is None: a live row needs creation capture, while a row with DeleteRevision 0 needs full-content deletion capture. Flags represent subsequent edits not yet captured in a batch; queued batches remain pending even when all entity flags are None. Content alone, Order alone, and Content | Order all qualify. Include pending ordering changes in synchronization even when no Content bits are set; an order-only edit cannot take the no-local-change path. Transfer only the applicable change semantics: an Order bit does not authorize overwriting content. Wire shape and detection implementation remain TQ-04/TQ-12. Normalization during accepted snapshot preparation is not a new local edit. Master prepares changes on a copy before publication. Local batch capture updates tracking metadata atomically before sending, as specified below; it does not imply Master acceptance. Separate order synchronization remains an explicit exception to whole-content conflict resolution; BRD 0.218 BR-029 now records this previously accepted exception.

#### Confirmed concrete-entity table layout — 2026-09-27

Each concrete persistent business entity has its own table containing its applicable persistent fields, including inherited fields. Shared base models provide model reuse only; they have no tables or separate base rows. An entity is not split across base and derived tables, and no Kind discriminator combines distinct entity types into one table.

PM-001 includes ReportGroup as the sixth concrete group table under the same shared structure and rules as the other five. Update the initial schema and initial data for fresh databases; no conversion/backfill of existing development reports is required. PM-002 expands to separate Category, Correspondent and Project tables. Account, Currency, CurrencyRate, Transaction, TransactionEntry, Template, TemplateEntry and Report likewise each have their own table. Names here identify entity types; exact physical table naming is not selected. TransactionEntry and TemplateEntry remain owned by their parent for synchronization even though they have separate tables; they do not gain independent sync fields.

This decision describes one table per concrete entity with its own complete field set, not joined base/derived table inheritance. Scalar storage details and ORM configuration remain outside this decision.

#### Confirmed synchronization tracking contract — 2026-09-27

`ITrackedEntity` represents synchronization metadata, not general audit history. This contract replaces the former shared `Revision`, `CreatedAt`, `EditedAt`, `DeletedAt` proposal and legacy `Original`, `Current`, `IsDeleted` approach. Separate audit fields are not selected by this decision.

MasterDb and LocalDb have identical business database schemas, including redundant modification flags on Master. Row contents differ. The cloud administrative registry resides in Azure SQL Database and is excluded from downloads.

| Property | Canonical type | Nullability | Confirmed meaning and authority |
| --- | --- | --- | --- |
| EditRevision | int64 | Nullable | Revision of the last accepted delta batch that changed this entity content; null for a new, never-submitted local creation; 0 for a creation prepared for submission whose Master revision is unknown; positive for a known Master-assigned revision. Master allocates one global revision per newly accepted SyncKey within the dataset and assigns it to all entities whose accepted content changes in that batch, including creation/deletion/restoration. Unchanged, rejected and Order-only entities retain their previous EditRevision. Local changes null to sentinel 0 for surviving new rows when durably capturing the first batch before sending; captured deleted rows are physically removed; Local never generates or increments positive revisions. Installation copies the Master value. Master never stores 0 as an accepted entity revision. |
| DeleteRevision | int64 | Nullable | On Local, null means alive and 0 means uncaptured soft deletion; acceptance physically removes captured deletions. On Master, null means alive and a positive revision identifies accepted deletion. Candidate cleanup removes positive Master markers before installation. No separate deletion flag or timestamp. |
| ModificationType | flags enum | Required | None = 0, Content = 1, Order = 2; bits combine. No Deletion bit. Local content edits and reorders preserve each other. Delete/restore do not alter these bits. Capture includes DeleteRevision 0 even with None; wire Deleted objects carry full content with Content set. Acceptance clears captured flags on surviving rows. Master stores None. |

Signed 64-bit integer (`int64`) width is confirmed for EditRevision, DeleteRevision and all snapshot-version references, including CurrentRevision. Scalar storage mapping remains TQ-02/TQ-04. **Revision** means the positive int64 identity of a Master database snapshot within MasterDatasetKey. Each newly accepted delta batch produces one snapshot and one Revision; merge revision and snapshot version are the same counter, not separate counters or timestamps. EditRevision and DeleteRevision both reference this counter. Existing fields named Version, PublishedVersion, InstalledVersion and SnapshotRevision refer to this same snapshot Revision; their names are retained here. An entity stores the Revision of its last accepted content change, not an entity-specific counter.

Assignment authority: Local initializes EditRevision to null for a new entity and sets it to 0 when durably capturing a surviving new row. Added-then-deleted rows are captured in JSON and physically removed instead. Zero means that entity may exist on Master but its accepted Revision is unknown; it does not mean Master itself is unavailable. An ordinary edit to an entity with a known positive EditRevision preserves that value. Only Master assigns positive EditRevision values; Local copies them during installation. Accepted Master entities always have EditRevision >= 1. EditRevision must never be negative. DeleteRevision null is valid on both sides; only Local originates 0 and only Master originates a positive deletion Revision. Accepting deletion at Revision R sets both EditRevision and DeleteRevision to R. Accepting restoration at Revision S sets EditRevision to S and DeleteRevision to null.

| Activity | EditRevision | DeleteRevision | ModificationType / outcome |
| --- | --- | --- | --- |
| Create locally | null | null | None; EditRevision null identifies creation; creation payload includes all content and initial Order for an ordered catalog member |
| Edit content locally | Keep received revision | null for live entity | Add Content; preserve existing Order bit |
| Delete locally after prior Master acceptance | Preserve | 0 | Preserve Content/Order; normalize survivors |
| Delete locally before creation capture | null | 0 | Preserve Content/Order; restore remains possible until durable capture |
| Capture any deleted row | Preserve in JSON | 0 in Local until commit | Save full-content Deleted object, including null wire EditRevision for a new row, and hard-delete the Local row in the same transaction |
| Prepare new creation batch before sending | Set null to 0 | null | Save the immutable creation batch and local sentinel atomically before network transmission |
| Edit submitted creation with unknown Master outcome | Keep 0 | null | Add Content; queue the edit in a later batch, not as a new creation |
| Delete submitted creation with unknown Master outcome | Keep 0 | 0 | Soft-delete and queue deletion in a later batch; never immediately hard-delete |
| Restore before deletion capture | Preserve | Set to null | Preserve Content/Order: added returns to added, unchanged to unchanged, edited to edited. Actual ordering changes remain independent. |
| Restore after deletion capture | No Local row remains | No Local row remains | Local restore is unavailable. A later Master-restored snapshot supplies unmodified rows with their accepted identities and revisions. |
| Install accepted live state | Copy Master revision | null | None |
| Install accepted deletion | Revision retained on Master marker | Positive on Master marker | Hard-delete in the downloaded Candidate before installation; never mutate Master snapshots |

Confirmed 2026-11-12: application Delete is soft until capture. Capture full-content deletions, including never-submitted rows, and save immutable JSON plus Local acceptance in one transaction. Acceptance hard-deletes captured deleted rows before clearing live-row flags. Rollback restores both JSON and rows if any step fails. Master applies normal per-batch revision/snapshot rules. Downloaded Candidate cleanup still removes every Master deletion marker before installation, including changes from other Locals. Master retention is unchanged. No HasDeleted scan or cleanup-only download path is needed.

Durable capture changes surviving new rows from null EditRevision to sentinel 0. Deleted rows disappear from Local; their complete payload and IDs remain in immutable batches. A failed network call retains these batches and the accepted clean Local state. Retry must not reconstruct them from Local rows. Restore is limited to the uncaptured editing interval; Master may later return restored rows via snapshot.

For an existing entity, when the Content bit is set and the revision differs from Master, this indicates a content conflict. Confirmed same-Local priority exception (2026-09-30): resolve the entity current Master EditRevision through the accepted-batch record, scoped to MasterDatasetKey. If that revision was produced by the incoming batch LocalDatasetKey, incoming content wins regardless of configured priority; otherwise use configured conflict priority. Compare the source of the current entity revision, not the latest dataset-wide revision or merely any earlier batch from that Local. Apply the exception to content edits, deletion and restoration, subject to business validity. Already accepted SyncKeys are skipped before conflict resolution. An accepted incoming content change receives the new batch revision. For example, K1 from Local1 produces B revision 16; K2 from Local1 still based on revision 15 wins over revision 16. If Local2 has since produced B revision 17, K2 uses configured priority instead. Matching revision allows the local change subject to validation. An absent Content bit means receive Master content without a content conflict, even if Order is set and revisions differ. Null revision in the saved creation batch identifies creation; 0 in a subsequent batch identifies an edit/deletion whose accepted Master revision is not yet known. Apply preceding batches first and then the shared content-conflict rules, including the same-Local exception. Unrelated creation identity-collision handling remains TQ-04. Priority selects whole entity content, excluding catalog Order governed by the separate ordering contract; there is no general content-field merge; business validity overrides priority (BR-029–BR-033). Keeping unchanged Master state does not increase revision. A winning local change that changes accepted state receives the newly allocated batch revision, not the previous entity revision plus one.

A winning restoration clears DeleteRevision and receives the accepted batch revision. A Local that previously hard-deleted the entity inserts the restored row with the same Id, accepted revision and ModificationType None; it is not a new local creation. Failed/uncertain sync preserves pending changes until its outcome is resolved. SyncKey/outcome recovery remains mandatory.

#### Durable batch capture and modification flags — confirmed 2026-09-30

Capture reads all rows with EditRevision null, DeleteRevision 0, or nonzero Content/Order flags. Save the complete immutable outgoing batch and accept Local in one transaction. Acceptance deletes captured deletions in dependency order, including aggregate-owned children, then clears captured flags and assigns sentinel 0 to surviving new rows. Any failure rolls back JSON, deletions and metadata together. Editing is blocked across this boundary.

A failed or uncertain network attempt retains the saved batch and its original SyncKey. Pending work means queued batches or uncaptured Local changes (including DeleteRevision 0). Captured deleted rows no longer exist locally. Retry resends immutable batches; it does not rebuild them or restore flags. Keep pending JSON until installation confirms the batch receipts. Never append an empty batch.

#### Global merge revision allocation — confirmed 2026-09-30

For each newly accepted delta batch identified by SyncKey, Master allocates the next monotonically increasing int64 merge revision within that MasterDatasetKey. Several new batches in one HTTP request produce separate snapshots with consecutive Revisions in processing order; Local downloads only the final resulting snapshot. Replaying an already accepted SyncKey reuses its recorded outcome and revision; it neither allocates a new Revision, produces another snapshot nor reapplies changes. Every entity whose content changes in a batch receives that same revision. For example, with current merge revision 15, a batch creating A, editing B and deleting C assigns EditRevision 16 to all three; unchanged entities retain earlier values. A newly accepted batch with no content changes still produces its snapshot Revision, but changes no entity EditRevision.

The accepted batch outcome records the association between its merge revision, LocalDatasetKey and SyncKey, scoped to MasterDatasetKey. Entity revision equality remains the basis for detecting stale content. These records must remain available while needed to resolve the source of a current entity EditRevision and to recognize retried SyncKeys. Exact storage, safe retention/compaction and allocation/publication atomicity remain TQ-04. The confirmed same-Local exception above uses this association; BRD 0.218 BR-029 now records this previously accepted exception. No LastContentLocalDatasetKey property on every entity is required by this revision decision.

#### Confirmed Master storage and temporary directory layout — 2026-11-02

The locking instructions below describe the earlier in-process release. The redesigned services use the [Owner lock](#one-exclusive-lock-per-owner) for every call, including Download.

Source: requesting user, this conversation. This decision supersedes earlier flat Master object names, GUID snapshot filenames, and working paths that repeat MasterDatasetKey in both directory and filename. MasterKey in the paths below denotes MasterDatasetKey.

Use the same dataset directory name and database filenames in the server temporary root and persistent storage root/container. MasterDatasetKey appears only in the directory name:

```text
Temp/
├── Master_{MasterKey}/
│   ├── master.db
│   ├── snapshot_11.db
│   └── snapshot_12.db
└── Download_{RequestId}/
    └── master.db

Storage/
└── Master_{MasterKey}/
    ├── master.db
    ├── snapshot_11.db
    └── snapshot_12.db
```

- In object storage, `Master_{MasterKey}/` is the object-name prefix. The main database object is `Master_{MasterKey}/master.db`; each published snapshot object is `Master_{MasterKey}/snapshot_{Revision}.db`.
- `Synchronize` and `Acknowledge` each use `Temp/Master_{MasterKey}/` under their scope-owned temporary root and acquire the same main-database storage lock before downloading the authoritative main database. Both filesystem and Azure storage use temporary working copies.
- For each newly accepted SyncBatch, commit the working database transaction, create a standalone SQLite backup, call `UploadSnapshot` for `snapshot_{Revision}.db`, then `UploadMaster` to publish the same complete backup as `master.db`. MasterService controls this order. `DownloadMaster` and `DownloadSnapshot` both receive destinationFilePath and create its parent directory before writing. The caller selects the local filename. `UploadMaster` and `UploadSnapshot` both receive sourceFilePath. MasterService passes the same completed snapshot file to both operations; the storage operation selects master.db or snapshot_{Revision}.db as the destination object name. No additional Upload directory or file copy is needed; the active working database remains open for later batches. `UploadSnapshot` receives no lock; `UploadMaster` receives the Master lock without a revision parameter. An upload failure stops later batches. A snapshot left by failed main publication is uncommitted and may be overwritten by the next attempt at that revision.
- `Acknowledge` updates only Master registration metadata without advancing the business revision. Publish a standalone backup as `master.db`; do not overwrite the published revision snapshot. The local test release retains its persistent snapshots. Cloud retention follows BR-045.
- Each `Download` creates its own `Temp/Download_{RequestId}/master.db`, reads the latest published CurrentRevision and validates Local registration, then downloads that revision's published snapshot into snapshot_{Revision}.db in the same temporary directory without a storage lock. MasterService reads this file into a MemoryStream and closes the file before cleanup. Ignore unpublished higher revision snapshots. For initial revision zero, return the downloaded main database. MinimumRevision remains a lower bound.
- RequestId is generated on the server with `Guid.NewGuid().ToString("N")`. Downloads require no Master lock and never share temporary files. Close the database and delete the download directory before returning the MemoryStream positioned at zero; the response consumer owns that stream.
- Scoped `IConfigurationService.GetTempDirectory()` owns the temporary root. It lazily allocates a unique directory under the platform temporary path, caches that path, and uses `IDirectoryService` to create or recreate it. All consumers in one dependency scope receive the same root; different scopes receive different roots. Synchronous or asynchronous scope disposal deletes the owned root and its contents after database consumers are disposed. Temporary paths are not application configuration settings. Business operations access this service through `ISharedContext`; the UOW factory uses the same scoped service. Filesystem persistent storage remains configured separately through `fileStorage:Root`. The scoped factory accepts the isolated download directory when opening that copy.
- The scoped UOW factory exposes explicit CloseLocal, CloseCandidate, CloseMaster and CloseSnapshot operations. Each operation awaits disposal of the cached UOW and removes it from the cache; a subsequent Create returns a new UOW and DbContext. Closing an uncached unit is a no-op. Master copies in isolated download directories have a matching CloseMaster overload. SQLite connections use Pooling=false so disposed connections are not retained in a pool. CandidateUnitOfWork implements the empty ICandidateUnitOfWork interface and opens an existing candidate.db beside local.db; file download, preparation and installation remain operation responsibilities.
- Session objects and their OpenSession/CloseSession APIs are removed. MasterService closes its unit of work, calls `IMasterStorageOperation.Close(directoryPath)` in finally, then releases the Master lock. Cleanup removes the complete operation directory, including all temporary snapshots. The next request recreates the directory.
- This lifecycle supersedes the historical Local/Remote session descriptions below. One MasterStorageOperation uses the configured storage processor for either backend.

#### Confirmed Local Candidate installation — 2026-11-04

This decision supersedes the legacy LocalAppUnitOfWork snapshot methods and activation through SQLite BackupDatabase.

- Local data access uses the factory-owned ILocalUnitOfWork. ICandidateUnitOfWork is an empty role interface backed by the same AppDbContext implementation.
- ICleanDataFilesCommand.CleanAll(databaseFilePath) removes a closed database and its provider-specific auxiliary files. The SQLite implementation owns the WAL, shared-memory and rollback-journal suffixes. Master and Synchronization operations inject the command and do not enumerate these suffixes.
- StorageValues is the shared source for database filenames, revision snapshot names, directory prefixes, the Local directory configuration key. All database filenames are lowercase: local.db, master.db, candidate.db and snapshot_{Revision}.db.
- DataAccess:LocalDirectory contains local.db and the temporary candidate.db. Download writes candidate.db, closes the transfer stream, and validates SQLite integrity, foreign keys, schema, Master identity, immutable settings and actual revision.
- Candidate preparation copies LocalConfig, preserves the downloaded SystemConfig.CurrentRevision, and persists LocalJson after removing batches confirmed by receipts in the downloaded database. Only when pending batches exist, resolve LocalRegistration by LocalDatasetKey in the candidate and verify each receipt by LocalRegistration.Id and SyncKey. Reject installation if the required registration or any receipt is missing, or a receipt revision exceeds the downloaded revision. With no pending batches, skip this lookup and retain all other applicable checks. Cumulative amounts are rebuilt against Candidate, within the preparation transaction.
- Installation completes SQLite journals, closes both units through the factory, and atomically replaces local.db with candidate.db. It does not delete local.db before replacement. Factory cache entries are removed so subsequent access creates a new context.
- Acknowledgement occurs only after successful installation. Acknowledgement failure retains the installed Local database and its pruned JSON for retry.
- Failed preparation or cancellation before replacement preserves the existing Local database. Candidate files and sidecars are cleaned after the Candidate connection closes; leftovers from interrupted attempts are discarded before the next download.
- The existing synchronization semaphore serializes synchronization attempts. The host must continue to exclude business editing throughout synchronization; this semaphore alone does not lock independent business operations.

#### Synchronization review and implementation handoff — 2026-11-11

Source: requesting user, this conversation. Use this section together with the confirmed Master storage and Local Candidate sections above as the starting point for review in another chat. It records the current implementation baseline and remaining integration work; it supersedes historical descriptions of unimplemented synchronization scaffolds, session-based storage and post-acknowledgement Local JSON cleanup. Unrelated UI requirements remain applicable.

**Implemented in-process baseline**

- The agreed business flow is implemented: authorization preflight, Local capture and acceptance, durable LocalJson, Master batch merge and revision snapshot publication, Candidate download/validation/preparation, atomic Local replacement and acknowledgement.
- ISynchronizationService.Synchronize(CancellationToken) is the Local workflow entry point. IMasterService exposes Synchronize, Download and Acknowledge. LocalMasterAdapter invokes Master in a fresh DI scope for each call. This path is exercised by tests and wired into manual WinUI synchronization as of 2026-11-13; remote transport and Setup remain deferred.
- IUnitOfWorkFactory creates and caches Local, Candidate, Master and Snapshot units and explicitly closes/removes them from its cache. MasterService and ApplySyncBatchOperation keep the selected Master UOW local to the call rather than in mutable service fields.
- IValidateCandidateCommand.Validate checks database integrity and schema. IPrepareCandidateCommand.Prepare preserves Local configuration and initializes the installed revision with an empty outgoing batch list and rebuilds cumulative amounts within the caller's transaction. IInstallCandidateCommand.InstallAfterSynchronization closes the relevant units and performs atomic replacement. DownloadOperation owns their sequencing and dataset/revision validation.
- ICleanDataFilesCommand.CleanAll hides provider-specific auxiliary-file cleanup from Master and Synchronization. StorageValues owns shared database filenames; provider-specific SQLite suffixes remain private to the DAL implementation.
- The in-process workflow uses exclusive Local editing. Manual WinUI integration is implemented in revision 0.250; this does not imply implemented remote authorization, Azure synchronization or Setup.

**Next increment: host and UI wiring**

1. When Sync starts, block new editing and new write actions, then finish any active save and save the current edits. If saving fails, report the error and do not start synchronization. There must be no gap in which another edit/save can start between saving and synchronization.
2. Show the modal synchronization window with Cancel. Create a CancellationTokenSource and a dedicated DI scope, resolve ISynchronizationService, and invoke Synchronize with its token through the in-process adapter. Keep the UI responsive so Cancel can be handled.
3. Cancel requests cooperative cancellation. Keep the modal window and editing restriction active while cancellation is being handled; show a cancelling state rather than closing the window immediately.
4. Await actual task completion, including rollback where applicable, database close, cleanup and scope disposal. Only then reload Local-backed UI state and release the editing restriction. Reload is required after cancellation or failure as well as success because installation may already have completed. Do not continue using a disposed UOW or stale pre-installation UI state.
5. Present the returned outcome or exception using the existing UI result/error requirements. The current entry point returns SynchronizeInfo and now provides a per-call IProgress<SynchronizationStage> overload. Cancellation continues to use CancellationToken, not a separate cancellation operation.
6. Test the host/UI integration for save failure, editing exclusion, cancellation on both sides of Local replacement, acknowledgement failure, retry, UI refresh and scope cleanup.

The accepted locking boundary is the UI/host. SynchronizationGate serializes Synchronize with the six mutating Databases actions listed under Client exclusion. Independent business services do not acquire it. No additional shared business-write semaphore is required for this increment provided that the application is the sole writer, all active writes finish before synchronization, and no background operations write to Local while it runs. If background writers are introduced, they must participate in the same exclusion policy; a modal window alone does not protect against them.

**Cancellation and durable state**

The workflow is idempotent across Local/Master boundaries and uses Local transactions plus atomic file replacement. There is no distributed transaction and Cancel does not invalidate or roll back already committed work.

| Cancellation boundary | Durable state and retry behavior |
|---|---|
| Before the capture/acceptance transaction commits | Roll back that transaction. Existing Local changes and any previously durable pending JSON remain available for retry; the new capture is not committed. |
| After capture commits, while submitting to Master | Keep the saved batches and original SyncKeys. Master may already have applied them even if no response is received. Retry the same identities; Master deduplicates them. |
| During Download or Candidate preparation, before replacement | Discard the Candidate after closing its connection. Preserve the current Local database and its durable pending JSON. Retry later. |
| Local replacement has completed | Keep the installed database. It already contains the copied LocalConfig, the installed CurrentRevision and LocalJson with confirmed batches removed. Cancellation cannot revert this installation. |
| During acknowledgement | Keep the installed Local database and its pruned JSON container. Master may or may not have recorded the receipt; repeating acknowledgement is safe. Confirmed batches are not retained until acknowledgement. |
| Acknowledgement succeeds | Master records LocalRegistration.SyncRevision and related acknowledgement metadata. No additional Local database write or JSON cleanup is required after this response. A late Cancel request does not make the successful operation invalid. |

The transaction commit and atomic replacement are the relevant boundaries, not the instant the user clicks Cancel. UI editing remains blocked until the task and cleanup actually finish.

**Azure integration status, 2027-01-01**

- The [current hosts](#where-to-resume) replace the earlier pre-provisioned setup. LocalMasterAdapter.CheckAuthorization calls the scoped Owner context. The Windows host uses the selected account for in-process Master calls.
- Azure Functions and server-side Owner checks are implemented. The remaining remote client must preserve batch identities, retry semantics, publication order, Candidate installation and cancellation boundaries. Verify the complete path against the deployed services.
- Apply the [current cleanup rules](#lifetime-and-cleanup-boundaries) to published snapshots. The earlier deferral of snapshot cleanup has been superseded.

#### WinUI manual synchronization — decisions 2026-11-13

Historical scope on 2026-11-13. The requesting user chose manual Synchronize against pre-provisioned Master and Local databases. Setup and registration were deferred for that increment. This supersedes the earlier two-command and temporary first-load proposals. Spinner/stages, shared absolute storage root and accepted sequential-only inproc testing remain applicable. Full-document status remains Draft. Traceability: UC-009-02, UC-010-02/03, OP-043/046/047, TQ-04/07/15.

**Command and popup**

- Selecting Synchronization opens the main content area with one button, Synchronize. Navigation itself does not start synchronization.
- Synchronize invokes ISynchronizationService.Synchronize and opens an owned modal popup with a current-stage label, an indeterminate spinner and Cancel. Show only stages actually executed, without simulated percentages or timers.
- No Load Last Version button, discard confirmation or LoadLastVersion service implementation belongs to this increment.
- Retain existing editing exclusion, dedicated scope, cancellation boundaries, cleanup and Local-backed UI reload after every outcome. Current synchronous BusinessHost.Call is unsuitable because it blocks the UI thread. The nonblocking execution boundary must also cover synchronous SQLite work inside asynchronous operations.
- Confirmed 2026-11-13: Cancel, Escape and title-bar Close request cooperative cancellation. Show Cancelling..., disable Cancel and keep the popup open until task completion and cleanup. Ignore late stage notifications that would overwrite Cancelling.... No immediate popup disposal or promise of rollback.
- Confirmed 2026-11-13: after every manual attempt, close progress and show a separate result popup containing outcome, stop reason/error when applicable, installed revision when known, and Close. Use the actual result or exception; SynchronizeInfo supplies Outcome, Reason, Checkpoint and Revision, not per-entity conflict/correction details. Do not invent an installed revision when unavailable.
- Confirmed 2026-11-13: store progress/result popup dimensions in uisettings.json. Select suitable dimensions during implementation; no further requirements decision is needed solely to choose those values.

**Shared in-process Master storage**

Use the existing appsettings.json setting with an absolute local root for both installations:

```json
{
  "fileStorage": {
    "Root": "C:\\Server"
  }
}
```

```text
<InstallationA>/Assets/local.db
<InstallationB>/Assets/local.db
C:\Server/
  Master_<MasterDatasetKey>/
    master.db
    snapshot_1.db
    snapshot_2.db
```

- Each installation retains its own DataAccess:LocalDirectory and candidate.db beside local.db. Both point to the same Master root and MasterDatasetKey, but must have distinct LocalDatasetKey identities and corresponding Master registrations. Two copies of one registered Local are not two independent Local registrations.
- Keep the confirmed persistent snapshot layout and deferred retention cleanup. Temporary server working copies remain under scope-owned OS temporary directories. Root/dataset directories and a valid Master must exist before use; missing Master is not permission to create one silently.
- Accepted inproc limitation, 2026-11-13: LocalStorageLockFactory coordinates only one service provider/process. The user will inform the tester to serialize complete operations across both applications sharing C:\Server; implementing cross-process filesystem locking is not required for this increment. Azure uses the existing Blob lease lock shared across processes when the host selects the Azure storage/lock providers. Remote endpoint integration and end-to-end validation remain deferred.
- Azure clarification: persistent storage uses blobStorage:StorageUri, an absolute HTTPS container URL. Object names remain relative to that container (Master_<MasterDatasetKey>/master.db and snapshot_<Revision>.db). fileStorage:Root does not configure Azure Blob storage. The user's preference for relative Azure paths is represented by those existing relative object names, not a relative container URL.

**Pre-provisioned databases and seed-script responsibilities**

- The tester starts the application with an existing valid local.db in its configured Local directory (currently Assets) and master.db at C:\Server\Master_<MasterDatasetKey>\master.db. MasterKey in the user's path denotes MasterDatasetKey. Neither startup nor Synchronize creates or registers a Local in this increment.
- Prepare matching Master/Local test databases through SQL initialization: 001-schema.sql defines schema; 002-initial-data.sql supplies only the six fixed catalog roots; 003-master-test-data.sql supplies Master test data; 004-local-test-data.sql supplies Local test data. Base currency, initial rates, Rebalancing and configuration are dataset-dependent and belong to Setup or role-specific seeds.
- Scripts 003 and 004 target different database roles; 004 is not a migration to run after 003 against Master. The user supplied test-data requirements on 2026-11-13; the role-specific scripts are implemented as described below. No existing database files are overwritten or deployed.
- Seed consistency must cover the shared MasterDatasetKey and business identities, compatible schema and immutable settings, a distinct LocalDatasetKey with its matching Master LocalRegistration, and coherent revision, tracking and pending-state metadata. Local cumulative values must be valid before normal use. Use initial revision 0, clean tracking and no pending batches; Master registration has SyncRevision 0 and null SyncDateTime. Do not fabricate acknowledged synchronization history.
- Initial Master snapshots must agree with CurrentRevision and the existing download contract: revision zero can download master.db; a nonzero current revision requires its matching published snapshot. The supplied revision-zero seeds therefore need no pre-generated revision snapshot.
- If testing two Local installations, seed two independent Local identities and matching registrations against the same Master, rather than distributing duplicates of one registered Local identity. Retain sequential-only inproc operation testing.

**Implemented SQL test dataset — 2026-11-13**

- Use PLN as base, plus UAH, EUR and USD with permanent bundled currency IDs. Initial PLN-per-unit rates are 1.0000, 0.0833, 4.4050 and 3.9750 respectively, dated 1970-01-01. All business names/descriptions are English.
- Five Correspondent groups/15 people and companies; five Category groups/five income and ten expense categories; three Project groups/seven projects; 25 Accounts including permanent PLN Rebalancing; ten Templates. Categories have no debit/credit enum; balanced entry signs express income and expense accounting.
- Exactly 500 Confirmed transactions with 1,175 entries, July 1 through October 31, 2026; two to five transactions every day and two or three entries each. Each rounded base total is exactly zero.
- Master and Local share business IDs/content and revision 0. Master has one LocalRegistration and no LocalConfig; Local has matching LocalConfig and no LocalRegistration, as explicitly requested. Both start without LocalJson or LocalSyncBatch rows. Local cumulative amounts are calculated; Master caches are zero. Candidate preparation requires registration metadata only for pending batch receipt checks.
- Reproducible generator, validation and initialization instructions: [SQL test data](../testing/sql-test-data.md). Existing NUnit scenarios retain their previous small seed fixtures separately; the production schema remains shared.

**Deferred reload and Setup**

- Registration belongs only to Setup. Future LoadLastVersion requests the latest version for an already registered Local and does not register another Local or replace its identity. Its implementation and UI are deferred; OP-073 remains reserved for that future operation.
- Local Setup uses template-based Master creation and separate registration. See the opening Setup contracts for session identity, publication, failure handling and initial LocalConfig. The earlier deferral applies to the historical manual synchronization increment.
- The earlier temporary instruction to invoke Load Last Version first is withdrawn. Prepared test databases replace that workaround. No discard path or attachment flow is required before testing current Synchronize.

**Confirmed progress contract and presentation — 2026-11-13**

Use service-originated per-attempt stage notifications through IProgress<SynchronizationStage>, passed to Synchronize alongside CancellationToken, with progress before the token. SynchronizationStage is an enum with the seven identifiers below; map identifiers to English labels in the UI. Synchronize still returns Task<SynchronizeInfo>. The progress overload is implemented; the existing cancellation-only overload delegates to it without a progress receiver. SynchronizationCheckpoint is not a live progress API.
Confirmed progress behavior: Microsoft TAP uses a per-call IProgress<T> parameter alongside CancellationToken. The caller supplies a progress receiver; the service calls Report with stage identifiers. Progress<T> captures SynchronizationContext when constructed and dispatches callbacks through it; if none exists, callbacks run on the thread pool. Construct the receiver on the UI thread with its valid context, or marshal explicitly through the UI dispatcher. IProgress<T> itself does not guarantee UI dispatch, and neither it nor async automatically moves synchronous database work off the UI thread. Progress delivery is notification only; actual task completion determines the outcome, and completed-attempt guards suppress queued late updates. Source: [Microsoft TAP overview](https://learn.microsoft.com/en-us/dotnet/standard/asynchronous-programming-patterns/task-based-asynchronous-pattern-tap). The user accepted the explained contract and enum/outcome separation in this discussion.

| SynchronizationStage | Actual stage | UI label |
| --- | --- | --- |
| CheckingAccess | Authorization preflight | Checking synchronization access... |
| CapturingChanges | Capture and atomic acceptance | Capturing local changes... |
| SynchronizingWithMaster | Master submission, merge and publication | Synchronizing with Master... |
| DownloadingSnapshot | Snapshot transfer | Downloading latest data... |
| PreparingLocalData | Candidate validation/preparation and cumulative rebuild | Preparing local data... |
| InstallingLocalData | Atomic Local replacement | Installing latest data... |
| Acknowledging | Installed-revision acknowledgement | Confirming synchronization... |

Complete and Cancelled belong to SynchronizationOutcome returned in SynchronizeInfo; they are not SynchronizationStage values. Cancelling is a UI state after a cancellation request, not a service stage. Failed attempts use the existing outcome/reason or exception contract; do not add an error stage. Final outcome remains authoritative even when a late cancellation request races with successful completion.

Determine the outcome from actual completion, not the last stage or Cancel click. Ignore notifications from completed attempts. Reload Local-backed UI state after cleanup and scope disposal; if reload fails, report the error without exposing stale editable data.

**Manual WinUI implementation — 2026-11-13**

- BusinessHost composes Synchronization, Master and LocalMasterAdapter with the existing Local SQLite and filesystem storage modules. The configured fileStorage:Root is C:\Server. No Master or registration is created automatically.
- The host executes Synchronize on a worker thread and owns an async scope through service completion and disposal, including synchronous SQLite portions. The UI uses a per-attempt progress/cancellation ViewModel and the existing owned-popup coordinator. Escape, Cancel and title-bar Close request cancellation without closing the active popup; main-window closure also requests cancellation and waits.
- Existing editors are modal and ordinary saves synchronous. The manual command is admitted only from the unblocked main window; the progress popup excludes further editing. No startup/exit automatic synchronization is added.
- After every completed attempt and scope cleanup, reread Local settings/currencies and installed revision, invalidate cached screens and release progress. Screens are recreated from fresh service reads; screen-local selections/filters are reset by this invalidation. If reload fails, data-screen access remains blocked, while synchronization retry, Help and Exit remain available.
- The separate result popup shows actual outcome, reason/error, and installed revision read from Local after cleanup. Unknown revision is shown as unavailable. A successful service outcome can coexist with a separately reported UI reload error.
- Required portable settings: synchronizationProgressPopup (520 x 240) and synchronizationResultPopup (600 x 400). Both source JSON files include these objects. Existing deployed uisettings.json files must receive these objects manually; existing settings are not silently rewritten or defaulted.
- Single-instance routing is keyed by normalized configured Local database path instead of one application-global key, permitting separate installations with distinct Local paths. The inproc Master lock is still process-local; shared-Master testing remains sequential.

**Remaining details**

Progress contract, popup dismissal and summary contents are confirmed; concrete dimensions will be selected during implementation. No further material UI-behavior decision is required for this manual increment. Test-data SQL scripts are supplied under the 2026-11-13 seed decision; deployment remains separate. Setup, registration and LoadLastVersion are deferred; they do not block integration against correctly prepared databases.

#### Confirmed snapshot versions and deletion acknowledgement

Confirmed 2026-11-11: SystemConfig.CurrentRevision starts at 0. Each newly applied batch increments it by exactly 1 atomically with its business changes and receipt, and produces a new snapshot for that revision under the confirmed publication lifecycle. Confirmed 2026-12-12 — RegisterLocal leaves CurrentRevision and all published snapshots unchanged. Empty submissions and retries of already applied batches do not allocate another revision or create another snapshot. One synchronization may apply multiple new batches, producing one revision and snapshot per batch. Snapshot filenames are snapshot_{Revision}.db under Master_{MasterKey}/. Initial revision zero downloads the main database.

SystemConfig.CurrentRevision records the installed snapshot as required int64. Master records acknowledgement in LocalRegistration.SyncRevision, required int64 initially 0, and nullable UTC SyncDateTime. Acknowledge is monotonic and safely repeatable. Registration belongs to shared business schema, not Admin.db. Download alone does not acknowledge installation.

Master accepts deletion by assigning the accepted batch revision and setting DeleteRevision to the snapshot Version publishing that deletion. Local hard-deletes the accepted deleted row during installation. For deletion-marker cleanup, consider only registrations with non-null SyncDateTime. Each participating Local must have SyncRevision >= DeleteRevision before a subsequent snapshot may omit the marker. Skip deletion-marker cleanup when no registration has a non-null SyncDateTime. Download failure/missing receipt does not satisfy this condition. Winning restoration clears the marker and cancels deletion eligibility.

Example: X with EditRevision 1 is deleted in snapshot Revision 10, receiving EditRevision 10 and DeleteRevision 10. Local1/Local2 acknowledge 10; Local3 acknowledges 8, so Master retains X. After Local3 acknowledges 10 or later, Master may remove the marker. If Local3's valid stale edit wins first, X instead becomes live at the Revision of the snapshot accepting restoration (for example 11), with DeleteRevision null, and is restored to other Locals with its original identity.

Confirmed local editing scope (2026-09-30): one user and one application instance edit each local database. Concurrent external edits through SQLite tools are unsupported and are the user's responsibility; the application need not detect or reconcile them. No separate local optimistic-concurrency revision or expected-revision token is required. EditRevision remains synchronization metadata and does not increment on ordinary local edits. Cross-device synchronization conflicts, editing restrictions during sync/wait, transaction integrity and crash recovery remain governed by their existing contracts.


Shared text-field semantics (confirmed 2026-09-28): Name is mandatory for named entities under their existing rules. Description is optional, visible and independently editable; absent or empty Description does not block saving. Remove Comment fields throughout. Currency has no Description; rates and transactions use Description without acquiring a Name field. Template.Description is visible, is not overwritten from Name, and is copied to Transaction.Description when applied. Creation of a template from a transaction and duplication of a transaction copy Description. No entry-level description is introduced.

#### Precision and user-requested balancing — confirmed 2026-09-28

Base currency, AmountPrecision and RatePrecision are selected at dataset creation and stored in SystemConfiguration. They cannot be changed later through settings or synchronization. AmountPrecision governs amount and BaseAmount calculation and display, including template amounts. RatePrecision governs rate precision for calculation and display, including stored entry and currency-catalog rates. Derived BaseAmount rounds Amount × Rate to AmountPrecision using midpoint-to-even, then transaction validation sums the rounded BaseAmounts. Display amounts and BaseAmount with AmountPrecision and rates with RatePrecision; there is no separate DisplayDecimalPlaces setting. SQLite stores persisted Amount and Rate values as signed 64-bit INTEGER scaled by 10,000, independent of the configured AmountPrecision/RatePrecision. Normalize input to its configured precision first, then multiply by 10,000 exactly and validate the integer range before storage. Read by dividing by 10,000 using decimal arithmetic. Example: Amount 12.34 with AmountPrecision=2 stores 123400; Rate 1.2345 with RatePrecision=4 stores 12345. Domain values and calculations remain decimal, not floating-point; BaseAmount remains derived and is not stored. The representable storage interval is -922337203685477.5808 through 922337203685477.5807, further restricted to the configured precision and positive-rate rule. This storage range does not guarantee products or totals fit. Confirmed calculation policy (2026-10-01): use C# decimal arithmetic for products, per-entry rounding and sums. Reject an operation if an input/conversion/intermediate product or total exceeds the supported decimal calculation range, or a normalized persisted Amount/Rate cannot fit the signed int64 scaled storage range. Do not wrap, clamp, switch to floating point or persist a partial result. Mutation failures leave existing data and synchronization flags unchanged; read calculations fail without returning misleading totals. Derived BaseAmount and aggregate totals are bounded by decimal calculations, not by the scaled storage interval unless they are subsequently used as a persisted Amount. No additional arbitrary business amount cap is imposed. Configured precision, midpoint-to-even rounding, positive-rate and base-rate rules still apply.

For any nonzero current total, the editor offers Add balancing entry. On an explicit click, append an entry using the configured account whose currency is the base currency, Amount = -total, Rate = 1 and derived BaseAmount = -total. Recalculate the whole transaction and require exactly zero for confirmation; all other save rules still apply. No tolerance or maximum-difference threshold is imposed. The user can alternatively add this entry manually. The frontend calculates and appends this entry to the unsaved transaction, using the configured precision, midpoint-to-even rounding and balancing-account selection. No separate Business operation is required. The normal save action persists it after Business validates all entries and applies the selected state with the mandatory Draft override. Subsequent edits can create a new imbalance and must be revalidated. No entry is added silently.

The balancing account has permanent EntitiesIds.BalancingAccountId and the dataset base currency. Initialization creates it named Rebalancing in the Account root group. Id and CurrencyId cannot change. Direct deletion and combination with this account as source are rejected, even without references. Users may rename, edit other supported properties and move it between groups. No editable balancing selection or BalancingAccountId field exists in SystemConfig or Settings DTOs. AmountPrecision and RatePrecision remain creation-only integers 0-4, with defaults 2 and 4.

### PM-001 — Group

Purpose: six same-type hierarchies, including Reports/ReportGroup, BR-006–BR-009/028. ReportGroup uses the same common group fields, relationships, ordering, favorites, validation and lifecycle as the other five group types, confirmed 2026-10-08. Confirmed model approach: AccountGroup, CategoryGroup, CorrespondentGroup, ProjectGroup, TemplateGroup and ReportGroup are separate derived models sharing a common group base. Equal current field sets do not collapse them into one model with a Kind enum. PM-001 describes their shared contract, not an instantiable generic group record. Each model has parent/children of its own group type and elements of its corresponding element type. Shared identifier above. The confirmed concrete-entity table layout applies.

| Property | Canonical type | Nullability | Constraints / relationship | Source/status |
| --- | --- | --- | --- | --- |
| ParentId | uuid | Required | One same-type parent; root self-parent | C retained; type proposed |
| Name | string | Required | Trim/nonblank; sibling uniqueness; fixed root label | BR-006/008; proposal |
| Description | string | Nullable | Optional; root immutability still applies | BR-009; confirmed |

Retain the five confirmed root identities below. BRD 0.177 requires six initialization roots; ReportGroup now has its own fixed root identity recorded below and used by initialization constants and seed data. Do not reuse one of the five existing constants. The IDs are hardcoded, never generated per device or per database, and remain identical across Master and Local copies. Each root has ParentId equal to its own Id and is excluded from its own Children. Existing root immutability rules remain binding. These persistent identity constants must not change for existing databases without migration.

| Root group | Fixed Id (GUID) |
| --- | --- |
| AccountGroup | 22D0BBCC-37EC-4AF4-B5C7-9CAF34FEC1E9 |
| CategoryGroup | CDB033F6-8686-4222-B33F-66B5A3BF2948 |
| CorrespondentGroup | 9C19A1FE-9C57-4703-9105-79075987EE45 |
| ProjectGroup | 7C9385F6-28F2-4947-8B44-E81DD8D01949 |
| TemplateGroup | B232A84F-47D8-426E-AA54-BA8771B8B6DE |
| ReportGroup | 8FD28CC7-69B2-441C-A27B-C85F56DF0D44; fixed in RootsIds and initial seed data, identical on Master and Locals |

Source values: [RootsIds.cs](../../backend/Business.Models/Constants/RootsIds.cs), confirmed by the requesting user. IsRoot is a derived boolean: true exactly when a group Id equals the fixed root Id for that group type. It is not a persistent field and is not independently editable or synchronized. DTO projections may expose this read-only derived value. An extension method is an implementation option, not a required technical contract.

Relationships: parent reference, child groups excluding self, type-matching elements. Lifecycle: non-root create/edit/move/merge/delete; protected root; source removed after merge. Concurrency/sync tracking: shared contract; merge transaction scope confirmed by the shared merge transaction rule.

### PM-002 — Classification

Purpose: distinct Category, Project, Correspondent concepts (BR-010). Confirmed model approach: Category, Correspondent and Project are separate derived element models sharing a common element base, even though their current field sets are equal. Each belongs to its corresponding group type. PM-002 describes their shared contract, not a single classification model distinguished by a Kind enum. Account and Template retain their specialized contracts in PM-005/PM-008. Shared Id/sync tracking. New model types can be introduced by derivation rather than expanding a Kind enum; no additional business type is authorized here. The confirmed concrete-entity table layout applies.

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| GroupId | uuid | Required | Corresponding derived group in PM-001; many elements to one group | BR-006; proposed |
| Name | string | Required | Nonblank trimmed; unique within group, case-insensitive | BR-008; proposed |
| Description | string | Nullable | Optional and independent of Name | BR-009; confirmed |

Lifecycle: create/edit/move; delete only unused by accounts; no automatic account rename. Concurrency/sync tracking shared.

Confirmed classification merge (2026-10-01): CombineElements applies to Category, Correspondent and Project. Source and destination belong to the same classification type. Find every Account referencing the source and replace only that type's foreign key and reference with the destination: CategoryId/Category, CorrespondentId/Correspondent or ProjectId/Project. Leave the other two classifications and Account names unchanged. Then delete the source element using the shared deletion lifecycle; retain the destination. Changed accounts and source deletion use the shared content-tracking rules. Account replacement has its own contract under PM-005; Template merging is unsupported as confirmed under PM-008. All merge changes commit together under the confirmed merge transaction rule; other invalid-input handling remains TQ-10.

### PM-003 — Currency

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| Code | string | Required | ISO code unique among active currencies, immutable; deleted records do not block re-adding | BR-013; confirmed |
| Name | string | Required | Initially Code; editable; trimmed length 1–6 | BR-013; confirmed 2026-10-09 |
| EnglishName | string | Required | First catalog English name; read-only | BR-013; confirmed 2026-10-09 |
| Symbol | string | Required | First catalog symbol; read-only | BR-013; confirmed 2026-10-09 |

Shared Id/sync tracking. Many PM-004 rates per currency; business dataset's base currency identifies one PM-003. Delete only unused/non-base. Base selection immutable. Name must contain 1–6 characters after trimming; Code, Symbol and EnglishName cannot be edited. Concurrency/sync tracking shared.

### PM-004 — CurrencyRate

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| CurrencyId | uuid | Required | One PM-003 | BR-014; proposed |
| Date | date | Required | DateOnly calendar date with no timezone conversion; unique ordinary date per currency; initial date fixed at 1970-01-01 by shared constant | BR-014/021; proposed |
| Rate | decimal | Required | Scale RatePrecision, positive after rounding; base = 1 | BR-014/017; proposed type, confirmed calculation |
| Description | string | Nullable | Optional notes on this rate, including initial rate; independent of transaction/template descriptions | BR-009/014; confirmed 2026-09-28 |

Confirmed initial-rate representation (2026-09-28): one shared application constant defines the DateOnly value 1970-01-01 for the initial rate. Use the same value on Master and all Locals; do not duplicate date literals or expose it as an editable setting. IsInitial is derived from Date equaling this constant, not persisted as a boolean. Exactly one initial fallback rate exists per currency; its date is hidden and immutable, its row cannot be deleted, and its value remains editable subject to the base-currency rate of 1. Ordinary rates remain dated 2001-01-01 or later. The constant declaration name and source location are implementation details.

Confirmed rate deletion (2026-10-01): a separate UI Delete action calls the rate deletion operation with CurrencyId, FromDate and ToDate. Delete all matching ordinary rates for that currency using the shared deletion lifecycle, always excluding the initial rate. Including the initial date in the requested range does not reject the request and does not delete or modify the initial row. Existing transaction-entry rates are unchanged. All affected rate deletions and sync metadata commit together under the local API action rule. Confirmed 2026-10-01: both endpoints are inclusive; select FromDate <= Date <= ToDate, excluding the initial rate. Equal endpoints select that one calendar date. Confirmed 2026-10-01: if FromDate > ToDate, throw a validation exception before any deletion or sync-metadata change; do not commit. The exception type/code remains part of the error-contract design.

Confirmed 2026-10-01: rate add/update locates the row by CurrencyId and Date. Update Rate and Description when found; otherwise create a row with a generated Id. The caller does not supply the rate Id. A different Date targets a different currency/date pair; this upsert does not identify or move a previous-date row. Keep at most one row per pair. Shared Id/sync tracking; edit initial value but not its date; ordinary date rate lifecycle under BR-014. No stored link from transaction entry to this row. Concurrency/sync tracking shared.

Confirmed date semantics (2026-09-28): store transaction/backend timestamps as UTC instants. CurrencyRate.Date is a date-only value (DateOnly), with no timezone or UTC conversion. For default rate and Restore Rate, convert the transaction timestamp to the current UI/device timezone, take its calendar date, and choose the latest rate on or before that date, with the initial fallback. Applying templates uses the same lookup. Stored entry rates remain independently editable; date or timezone changes never automatically rewrite them.

Report day/week/month/year grouping and From/To calendar dates use the current UI/device timezone. Convert local period boundaries to UTC instants for filtering; use inclusive start and exclusive next-period start. Determine boundaries in that timezone rather than assuming every local day is 24 hours. DateOnly values are interpreted directly as calendar dates, not UTC instants. Existing minimum transaction instant remains 2001-01-01 00:00 UTC; minimum ordinary rate date remains DateOnly 2001-01-01.

Example: transaction January 1 04:00 in UTC+8 is stored December 31 20:00 UTC and uses the rate applicable on January 1. That local January 1 report covers December 31 16:00 UTC inclusive through January 1 16:00 UTC exclusive. UI should make the local transaction date used for the default understandable. Business operations and Reporting execute on the local device and use its current timezone directly. No timezone API parameter or additional timezone-context contract is required. Local input/display and calendar boundaries use device-local time; persisted transaction timestamps remain UTC. Convert each calendar boundary using the local timezone and its applicable daylight-saving rules. Remote synchronization uses UTC for timestamps and does not perform local bookkeeping or report calculations.

### PM-005 — Account

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| GroupId | uuid | Required | Account group PM-001 | BR-006; proposed |
| CurrencyId | uuid | Required | PM-003 | BR-010; proposed |
| CategoryId | uuid | Nullable | Category PM-002 | BR-010; proposed |
| ProjectId | uuid | Nullable | Project PM-002 | BR-010; proposed |
| CorrespondentId | uuid | Nullable | Correspondent PM-002 | BR-010; proposed |
| Name | string | Required | Trim/nonblank; duplicates permitted | BR-008/012; proposed |
| Description | string | Nullable | Optional and independent of Name | BR-009; confirmed |

Confirmed currency lifecycle (2026-09-28): currency may be selected/changed only during unsaved account creation. First successful save fixes it permanently, even without any transaction/template use. Canceling creation persists nothing. No CurrencyLocked property or separate lock flag is stored or exposed; existing-account edits and synchronization must preserve its chosen currency. This does not prohibit identity remapping to the same logical currency during the existing currency-deduplication process.

Shared Id/sync tracking. Delete blocked by any transaction/template reference. Classifications affect history but not stored name. Concurrency/sync tracking shared.

Confirmed account replacement (2026-10-01): IAccountService.CombineElements replaces the source Account with the destination Account in every TransactionEntry and TemplateEntry that references the source. Both accounts must reference the same currency; reject a currency mismatch before modifying any entries. Update AccountId and the matching account reference; amounts, stored transaction rates and entry order remain unchanged. Confirmed 2026-10-02: recalculate the destination account's affected CumulativeAmount values after replacement under the PM-007 ordering and contribution rules; Draft entries retain zero. Cache-only changes to other transactions do not set synchronization flags. Do not combine or remove entries when replacement produces repeated references to the destination account; repeated accounts are already permitted. Under the shared aggregate synchronization contract, add Content to every affected Transaction and Template, preserving existing flags; entries have no independent sync flags. This operation does not change either account's currency. After all references have been replaced, delete the source Account under the shared deletion/tracking lifecycle; retain the destination Account. Reject the fixed balancing account as source before any changes. All affected aggregates, destination cumulative-amount recalculation and source deletion commit together in the same database transaction or all roll back under the confirmed merge transaction rule; other invalid-input handling remains TQ-10.

### PM-006 — Transaction

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| DateTime | datetime | Required | UTC, minimum 2001-01-01; display device timezone | BR-020/021; proposed type |
| Description | string | Nullable | Optional, aggregate-level | BR-016; proposed |
| State | enum | Required | Undefined = 0 (unset, never persisted); Draft = 1; Planned = 2; Confirmed = 3. Persisted states are Draft, Planned and Confirmed; rules below. | BR-019; representation confirmed 2026-09-27 |

Confirmed state representation (2026-09-27):

- `Undefined = 0`: unset/uninitialized state, replacing the legacy name NoValid. It is not a valid persisted transaction state; a successful save must determine Draft or Confirmed under the rules below.

- `Draft = 1`: transaction with fewer than two entries or a nonzero rounded base total, excluded from all accounting balances, totals and reports. Any number of entries, including zero, is permitted; Drafts have no separate entry-count limit. Every present entry must have an existing account, valid positive rate (base rate 1) and numeric amount, including zero. Date and numeric validation remain mandatory. UI shows a persistent Draft warning. Both Add and Update may save Draft, including a previously Confirmed transaction; removing its accounting contribution is part of the saved state change. Draft relaxes entry count and balance only, not entry validity.
- `Planned = 2`: user-selected valid balanced transactions excluded from accumulated balances and reports.
- `Confirmed = 3`: valid transaction included in balances and reports. This is the stored representation of BRD's active transaction. Saving a complete balanced transaction retains the selected Draft, Planned or Confirmed state; saving fewer than two valid entries or an unbalanced edit returns it to Draft. Invalid entries, dates or numeric values are rejected in either state.

Balance means the exact sum of per-entry rounded BaseAmount values is zero. Entry count is the number of entries, not an Amount value or a count of distinct accounts; repeated accounts remain permitted. Values 0, 1, 2 and 3 are explicit; no additional valid persisted state is selected by this decision.

Shared Id/sync tracking. Owns zero or more PM-007 entries. Drafts have no separate entry-count limit; every present entry must be valid, including a mandatory existing Account, valid rate and numeric amount. Confirmed transactions require at least two valid entries and an exactly balanced total. Entry mutation occurs only through the whole transaction. Lifecycle create/draft/activate/edit/delete with valid rules; cached account-currency cumulative amounts follow PM-007. Concurrency whole aggregate; sync tracking shared.

### PM-007 — TransactionEntry

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| TransactionId | uuid | Required | Exactly one PM-006; retained parent reference must match | Legacy TRD explicit parent relation; type proposed |
| AccountId | uuid | Required | Exactly one PM-005 | BR-016; proposed |
| Amount | decimal | Required | Scale AmountPrecision; blank input maps to zero | BR-016/017; proposed |
| Rate | decimal | Required | Independent stored value; no CurrencyRate foreign key | BR-015; proposed |
| Position | int32 | Required | Persisted order within the parent Transaction; survives save/load and whole-aggregate sync; repeated accounts remain separate entries | Confirmed 2026-09-27; shared entry-order rule below |

Confirmed cumulative-amount cache (2026-10-02): TransactionEntry has a calculated, persisted CumulativeAmount in its account currency. It is the account running sum of Amount including the current contributing entry. Only this cumulative value is cached; there is no CumulativeBaseAmount. Existing base-currency balance outputs and per-entry BaseAmount calculation remain unchanged. Existing accounting inclusion rules still exclude Draft and deleted transactions. Confirmed 2026-10-02: every entry belonging to a Draft transaction stores CumulativeAmount = 0 and is excluded from cumulative-cache lookups, including selection of the preceding balance. A Confirmed-to-Draft transition removes the old accounting contribution and recalculates affected subsequent account cumulative amounts; all entries in the saved Draft have CumulativeAmount = 0. A Draft-to-Confirmed transition adds the new accounting contribution and calculates cumulative amounts for the newly contributing entries and affected subsequent account entries. Both transitions are part of Update and use the same atomic save/recalculation boundary below.

Order entries separately for each account by Transaction.DateTime ascending, then Transaction.Id in binary ascending order, then entry Position ascending. Do not convert Transaction.Id to a string for comparison. This rule is specific to the cumulative calculation; it does not replace the separate catalog-order GUID comparison. Confirmed binary comparison (2026-10-02): use the 16 bytes returned by the parameterless Guid.ToByteArray(), compared lexicographically in ascending order from byte index 0 through 15 as unsigned byte values; the first differing byte determines the order. Equal arrays mean equal transaction identities. SQLite ordering must use that same byte sequence and comparison, including the inverse order when selecting the last preceding entry. Do not substitute GUID text ordering, Guid.CompareTo(), or a different byte layout. This settles comparison semantics; implementing the matching database representation or sorting expression remains an implementation task, not authorization to change unrelated catalog ordering.

For transaction Add/Update/Delete, transaction changes, applicable synchronization tracking and recalculation of affected CumulativeAmount values must commit in the same database transaction. If saving or recalculation fails, roll back both; no partially updated cache or transaction may become visible as a committed result. Deleting a Confirmed transaction removes its contribution and recalculates subsequent CumulativeAmount values for every account referenced by its entries. Deletion, applicable synchronization flags/deletion evidence and recalculation commit together or all roll back. This applies to single deletion and to Confirmed transactions removed by filtered bulk deletion; the existing whole-batch atomic boundary remains binding. This extends OP-027/028/064/066–069 and the shared L/W mutation boundary. Source: the requesting user's accepted cache scope, ordering correction and atomicity answer in this chat on 2026-10-02.

Confirmed cache-only synchronization rule (2026-10-02): recalculating CumulativeAmount alone does not mark the entry's parent Transaction as modified for synchronization and does not set synchronization flags on later transactions whose cached values change. Preserve any existing synchronization flags; cache maintenance must not clear evidence of actual edits. Actual transaction changes continue to use the established synchronization-tracking rules. This distinction applies within the atomic maintenance boundary above and to account combination under PM-005/OP-054, which recalculates the destination account's affected cumulative amounts in the same database transaction as the combination.

Confirmed post-merge local rebuild (2026-10-02): after downloading a merged database, rebuild CumulativeAmount locally for all accounts before making that database available for normal use. Apply the established account ordering, Confirmed-only contribution and zero Draft-entry rules. The rebuild does not set synchronization flags. An incomplete or failed rebuild must not expose the downloaded database for normal use; this prerequisite does not redefine the existing synchronization outcome or recovery protocol. The full-account command variant below supplies the recalculation scope; rebuild orchestration and restart/recovery mechanics remain unresolved.

Confirmed cumulative maintenance command (2026-10-02): use ICumulativeAmountCommand to update CumulativeAmount for entries belonging to one specified Account. The requesting user's phrase "particular amount" is interpreted as "particular account" from the preceding account-scoped discussion. CumulativeAmountCommand must be implemented in DataAccess.EntityFramework.SqLite; this is the user's explicit provider-specific placement decision. Use parameterized SQLite running-sum/update SQL for the account-scoped operation rather than loading and tracking every affected entry for individual EF updates. Exact method names and declaration syntax remain to be defined.

| Command variant | Logical inputs | Calculation scope and initial value |
| --- | --- | --- |
| Range recalculation | Account identity, inclusive UTC start timestamp, initial cumulative amount | Recalculate that account's entries from the start timestamp through its last entry. Seed the sum with the last live Confirmed entry's CumulativeAmount strictly before the timestamp; use zero if no preceding contributing entry exists. The initial value must correspond to the same account and boundary in the caller's database transaction. No end-date cutoff is introduced. |
| Full account recalculation | Account identity | Recalculate the account's complete history with zero as the initial cumulative amount; no date-range filter. |

Confirmed transaction ownership and call chain (2026-10-02): the application service starts the database transaction through the unit of work, calls ICumulativeOperation, and commits through that unit of work in the same service function after the complete operation succeeds. ICumulativeOperation calls ICumulativeAmountCommand. Failure propagates to the service, which owns rollback of the whole transaction. Operations and commands do not own or manage the transaction context: they do not begin, commit or roll back transactions, accept transaction-lifecycle responsibilities, or require callers to pass a transaction context. Transaction participation is supplied by the shared DAL/unit-of-work infrastructure. No command-level CurrentTransaction check is required by this contract; the earlier discussion example with such a check is superseded. The same service function owns the entire mutation and cumulative recalculation boundary; invoking an operation or command does not create a nested transaction.

Both variants apply the established binary transaction ordering, entry Position, Confirmed-only contribution, Draft-zero and deleted-entry exclusion rules. Update only the derived cache; cache-only changes do not set synchronization flags. Execute within the service-owned unit-of-work transaction under the call-chain rule above; operation and command contracts have no transaction-context responsibilities. The range opening value is a supplied calculation seed, not editable transaction data. Confirmed opening-balance retrieval (2026-10-02): provide a read-only DAL function taking the account identity and inclusive recalculation start timestamp. It finds the last live Confirmed TransactionEntry strictly before that timestamp and obtains its CumulativeAmount. Select the last entry by Transaction.DateTime descending, then Transaction.Id descending under the confirmed Guid.ToByteArray() byte comparison, then Position descending; exclude Draft and deleted transactions. ICumulativeOperation invokes this DAL function and passes the resulting opening balance to the range variant of ICumulativeAmountCommand. If no preceding contributing entry exists, use zero as already specified by the range contract. Confirmed responsibility (2026-10-02): when no predecessor exists, the DAL reports absence rather than substituting zero. ICumulativeOperation in Business interprets that absence and supplies zero to ICumulativeAmountCommand. A found predecessor whose cumulative amount is zero remains a found result and must be distinguishable from absence. The implemented absence representation is decimal? (null means absent); the business fallback must not be implemented in the DAL lookup. The lookup does not create or manage transactions; the service owns the transaction covering lookup and update. The command consumes the supplied opening value without repeating its lookup. The implemented contract is DataAccess.Contracts.Repositories.ITransactionEntryRepository.GetPrevious(accountId, beforeDateTime), returning decimal?; retrieval behavior and ownership are confirmed. The full-account variant supports the post-merge rebuild of every account. The SQLite implementation now maps TransactionEntry.Amount and CumulativeAmount to scaled int64 and Transaction.Id/TransactionEntry.TransactionId to the specified BLOB bytes. Parameterized window-SUM UPDATE SQL is validated against the application schema by local SQLite tests. Existing databases still require explicit migration before using these mappings.

CumulativeAmount schema (storage and overflow confirmed 2026-10-02): persist CumulativeAmount as a signed 64-bit integer (long/int64), scaled by 10,000, matching Amount storage. A stored value represents the account-currency amount multiplied by 10,000. Every persisted cumulative value must fit this range even when all individual entry amounts fit. Reject the operation on cumulative calculation or storage-conversion overflow and roll back the complete outer transaction, including transaction/account changes, synchronization tracking and cache updates. A failed rebuild must not make the candidate database usable. Never wrap, clamp, silently truncate or switch to floating point to obtain a result. The implemented logical property is non-nullable decimal in account-currency units; the physical integer representation and overflow outcome are confirmed. The user's initial maintenance proposal uses accounts from both old and new entries and recalculates from Min(old DateTime, new DateTime) to the last account entry; Add has only a new date. The user also proposed excluding this cache from synchronization, allowing zeros on Master and exposing cumulative maintenance to the merging subdomain. Post-merge local rebuilding before normal use is confirmed above. These remaining lifecycle and service details remain under discussion; the two account-scoped DAL command variants and SQLite implementation placement are confirmed above. Stored cache values on retained deleted entries also remain TQ-14; Draft entry values and both Draft/Confirmed transition effects are confirmed above.

Cumulative implementation discussion record — 2026-10-02 (technical guidance and proposals; not additional approved contracts):

- Initial user direction: for an edit, collect the union of accounts from the old and new transaction entry sets before replacing entries, and maintain each affected account from Min(old Transaction.DateTime, new Transaction.DateTime) through its last entry. Add uses the new date; removal uses the old contribution. Equal-boundary timestamps are included in full; the opening value comes strictly before the boundary. State transitions use only the applicable Confirmed contribution. Precise orchestration remains to be finalized.
- Initial user synchronization direction: CumulativeAmount is derived and need not be synchronized as authoritative business content; Master may contain zero cache values. This is distinct from excluding bytes from a complete database snapshot. Rebuilding the downloaded merged database before normal use is already confirmed. Exact Master normalization and transfer representation remain open.
- Initial user service proposal: ICumulativeService exposes cumulative maintenance to outer clients such as the merging subdomain; ICumulativeOperation serves internal Business work. These higher-level interfaces are separate from the accepted ICumulativeAmountCommand. The Service-to-Operation-to-Command call chain and service-owned transaction lifecycle are confirmed above. Exact service/operation methods and outer-client exposure remain unresolved; no additional API exposure is inferred.
- SQL calculation pattern discussed: obtain or supply the opening balance; create an artificial first input row containing it; append only the selected account's live entries at or after the inclusive UTC boundary; use SUM of Confirmed contributions with an explicit ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW window ordered by seed first, DateTime, binary Transaction.Id and Position; force Draft results to zero; UPDATE matching real entry IDs, optionally skipping unchanged cache values. The artificial row is not persisted. The full-account variant starts from zero. The selected range must not silently restart at zero when earlier contributions exist. No end timestamp is imposed. This is an illustrative execution pattern, not verified production SQL.
- Parameterization: pass account identity, boundary and opening value as database parameters. ExecuteSqlInterpolatedAsync accepts a FormattableString and binds its holes as parameters when the interpolated expression is passed directly; assigning it to string first loses that behavior. Parameterization is distinct from guaranteed prepared-command or execution-plan reuse. Use the actual mapped table/column names and database parameter representations; raw SQL does not automatically apply entity property value converters.
- Transaction mechanics discussed: the service begins, commits or rolls back through the unit of work in the same service function. DAL infrastructure supplies the shared connection and active database transaction to execute commands; operations and commands do not manage or inspect the transaction lifecycle. The command executes immediately and never commits independently. Database-side calculation must see saved replacement entries. An EF SaveChanges inside an explicit transaction flushes those entries without committing the outer transaction; the cumulative SQL then executes before the single final commit. Direct cache SQL needs no subsequent SaveChanges. Failure requires rollback of the entire outer operation, and tracked stale cache values must not later overwrite direct SQL results. The relationship of these internal flushes to the document's existing one-AcceptChanges contract must be made explicit before implementation; one atomic commit remains binding.
- SQLite isolation fact: Microsoft.Data.Sqlite defaults to Serializable and treats requested isolation as a minimum; a requested ReadCommitted is promoted to Serializable. Serializable was recommended during the discussion, not explicitly selected as a new provider-independent isolation requirement.
- Numeric implementation guidance: the signed-int64 scale of 10,000 and rollback on cumulative overflow are now confirmed in the schema rule above. Validate scale and range rather than silently truncating a decimal-to-integer conversion. SQLite integer SUM reports overflow; adding a separate integer opening value with ordinary SQL arithmetic can instead promote an overflowing result to floating point. The seed-row pattern keeps the opening balance inside SUM. Mapping and SQL must implement the confirmed numeric contract; example SQL still requires validation against the real schema.
- Performance limits: the range variant avoids recalculating and updating earlier entries but still needs an efficient predecessor lookup. AccountId is on entries and DateTime is on transactions; an ordinary single-table index cannot span that join. Examine actual query plans and measure recent edits, historical edits and full rebuilds. A single command still reads/orders/writes affected rows; no latency guarantee or benchmark result is claimed.
- Alternatives discussed, not selected as the primary command implementation: narrow EF projections plus decimal calculation and property-only tracked updates; parameterized per-entry SQL, optionally using one reusable prepared command; difference-based range updates for incremental edits. The accepted primary direction remains account-scoped parameterized SQLite running-sum/update SQL. Full rebuilding must not rely on a previously valid cache.
- Implementation status from this chat's inspection: Business TransactionEntry contains CumulativeAmount; the inspected DAL TransactionEntry lacks it, and the inspected EF configuration does not implement the specified scaled-integer conversion. The unit of work already exposes explicit database transactions. These are inspection findings, not implementation completion; no code or schema was changed in this discussion.

Technical references: [SQLite window functions](https://www.sqlite.org/windowfunctions.html), [SQLite UPDATE](https://www.sqlite.org/lang_update.html), [SQLite SUM](https://www.sqlite.org/lang_aggfunc.html), [SQLite expression arithmetic](https://www.sqlite.org/lang_expr.html), [EF SQL parameterization](https://learn.microsoft.com/en-us/ef/core/querying/sql-queries), [EF transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions), and [Microsoft.Data.Sqlite isolation](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/transactions). Reviewed 2026-10-02.

Shared entry-order rule for PM-007 and PM-009 (confirmed 2026-09-27): Position is int32, numbered consecutively 0 through N-1 within its parent. Saving an edited entry collection assigns positions from its intended order after insertion, removal or reordering. Empty templates have no positions to assign. Synchronization preserves the accepted whole aggregate and its positions; it does not merge entry lists or renumber collections merely because synchronization occurred. This rule applies only to TransactionEntry and TemplateEntry, not catalog elements or child groups. The persistent field remains Position in current code; it expresses the entry order requested by the user. Replacing the entry set on save preserves the submitted order, not the old row IDs. Confirmed 2026-10-01: transaction and template entry DTO list/array order is authoritative. On save, assign each replacement entry Position equal to its zero-based index, producing 0..N-1. Entry input DTOs contain no separate Position or Order property and no entry Id. Read projections return entries in persisted Position order so editing preserves that sequence. An empty template list produces no entry rows.

Derived value (confirmed 2026-09-27): BaseAmount = Amount × Rate, rounded per entry to AmountPrecision decimal places using midpoint-to-even. BaseAmount is calculated when needed, not stored as a persistent column or synchronized independently. Balances, reports and the exact-zero transaction check use these rounded per-entry values. It is read-only and cannot be supplied as an authoritative input.

Generated row Id; no entry ID in the mutation DTO. Aggregate edits replace all old entries with newly identified rows; tracking belongs to the parent aggregate and repeat accounts remain allowed. No independent entry service or sync. Lifecycle follows parent; deletion propagation managed at aggregate boundary.

### PM-008 — Template

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| GroupId | uuid | Required | Template group PM-001 | BR-022; proposed |
| Name | string | Required | Trim/nonblank; unique within group | BR-008/022; proposed |
| Description | string | Nullable | User-visible optional text; copied to transaction Description when applying template | BR-022; confirmed role |

Template has one visible optional Description. No hidden description, separate Comment or automatic Name-to-Description assignment remains.

Confirmed 2026-10-01: combining Templates is unsupported. The inherited ITemplateService.CombineElements member is a stub; calling it fails with NotSupportedException before changing data or synchronization flags. Its presence through interface inheritance does not define a supported template-merge capability. This restriction does not affect supported TemplateGroup merging or Account replacement inside TemplateEntries. Interface restructuring is outside this requirements decision.

Shared Id/sync tracking. Owns zero or more PM-009; aggregate concurrency/sync. Applying does not save transaction. Create, update and delete follow the shared Business lifecycle. On editor update, replace the complete entry collection under the aggregate rule.

### PM-009 — TemplateEntry

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| TemplateId | uuid | Required | Exactly one PM-008; parent reference and identity match | Legacy TRD; type proposed |
| AccountId | uuid | Required | Exactly one PM-005; account currency is already immutable | BR-011/022; proposed |
| Amount | decimal | Required | Scale AmountPrecision; template need not balance | BR-022; proposed |
| Position | int32 | Required | Persisted order within the parent Template; shared entry-order rule in PM-007 applies; survives save/load and whole-aggregate sync | Confirmed 2026-09-27; shared entry-order rule below |

Generated row Id; no entry ID in the mutation DTO. Aggregate edits replace all old entries with newly identified rows; tracking belongs to the template aggregate. Rates are resolved on applying template, not copied as template rate fields. Parent lifecycle/concurrency.

### PM-010 — Report

BRD 0.177 extends Report to ReportGroup membership and favorites with saved instructions/period and readonly results/export. The earlier Id/Name/Json-only discussion limit is superseded. Report GroupId, IsFavorite and Order follow the same catalog conventions as the other catalogs, confirmed 2026-10-08. JSON serialization remains unresolved; no JSON version field is selected.

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| Name | string | Required | Nonblank; default yyyy-MM-dd HH:mm:ss; duplicates allowed | BR-028; proposed |
| Json | string | Required | JSON shape defined by DTO-012; instructions only, no result cache | BR-025/028 and user JSON direction; shape proposed |
| GroupId | uuid | Required | One ReportGroup; root may contain reports | Confirmed 2026-10-08: same required group identity convention as other catalogs |
| IsFavorite | bool | Required | Default false; ordinary content synchronization | Confirmed 2026-10-08: same required bool/default-false convention as other catalogs |
| Order | int32 | Required | Shared separate zero-based catalog ordering and synchronization rules | Confirmed 2026-10-08: same ordering convention as other catalogs; initialize fresh data, no legacy-report migration |

Shared Id/sync tracking. Referenced group/element identities are soft references, do not protect deletion. Read/run never normalizes saved classification instructions; full settings Save recalculates all minimal override lists from current hierarchy/editor state. A pre-run period save changes only From/To and preserves all other values and saved IDs/overrides. Missing identities retained until explicit save may remove obsolete references. Every full editor Save, including rename-only, rebuilds all selections and removes missing/redundant overrides while preserving selected existing empty groups (BR-025). Concurrency/sync tracking shared.

### PM-011 — SystemConfiguration

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| Id | uuid | Required | Single SystemConfig row identity generated on Master during initialization; retained by all Local copies and through synchronization merges | User confirmation 2026-09-30 |
| OwnerKey | string | Nullable | Validated Entra oid shared by all copies of a cloud Master. Never trust a Local value for authorization. | BR-005, BC-002 |
| MasterDatasetKey | string | Nullable | Shared by Master and all linked copies. Reject mismatched keys. Standalone Locals have both fields null. The local simulation uses a Master key without a cloud Owner. | BC-002, user decision 2026-12-23 |
| BaseCurrencyId | uuid | Required | References the dataset base Currency (PM-003); stored in SystemConfiguration, selected during initialization and immutable afterward | BR-004; type, requiredness and System placement confirmed 2026-09-29 |
| CurrentRevision | int64 | Required; default 0 | Master-owned committed version represented by the database; updated atomically with batch receipt and business changes. Local receives it through snapshot installation. | User confirmation 2026-10-21 |
| AmountPrecision | int32 | Required | Amount and rounded BaseAmount fractional places; range 0–4 inclusive, default 2; selected at creation, immutable | BR-017; confirmed |
| RatePrecision | int32 | Required | Rate fractional places; range 0–4 inclusive, default 4; selected at creation, immutable | BR-017; confirmed |


Identifier naming convention (2026-12-25). Use Id and {Entity}Id for Guid identifiers and foreign keys. Use Key for string identifiers. The validated Entra oid is serialized as OwnerKey. SQLite v5 uses OwnerKey TEXT in both the template and test data.

Purpose: one initialized SystemConfig per dataset, present in Master and Local snapshots. Identity, dataset key, base currency and precisions are set at initialization. Local has no editable fields. SystemConfig has no tracking fields and is excluded from capture/acceptance and business merge. Unsupported external Local edits are not sent to Master. Only Master updates CurrentRevision; snapshot installation supplies the authoritative row to Local.

BaseCurrencyId is the sole configuration entity reference, ID-only without navigation. BalancingAccountId is a fixed application identity, not a SystemConfig field.

### PM-012 — LocalConfiguration

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| Id | uuid | Required | Single LocalConfig row identity generated on Local during initialization; retained locally through database replacement; never merged | User confirmation 2026-09-30 |
| LocalDatasetKey | string | Required | Local copy identity generated as a string at the start of Setup; stored in LocalConfiguration and registered on Master. Preserve through synchronization database replacement; a fresh installation gets a new key. Not the configuration primary key. | BR-001/005; name, type, placement and lifecycle confirmed 2026-09-29 |
| DisplayName | string | Required for redesigned Setup | User-entered Local name, unique within this installation. Preserve on snapshot installation and Disconnect. | TQ-18, BRD 0.262 BC-002 and FR-002 |
| LastLocalEdit | datetime | Required | UTC timestamp initialized at creation and advanced on bookkeeping edits and disconnection. Preserve on replacement. | Setup / Databases |
| AccountNameOrder | enum | Required | Stored component order; AccountNameOrder values are defined in the confirmed enum table below: Undefined = 0 and six component permutations = 1–6. Default CorrespondentCategoryProject = 1. | BR-012; enum and property renamed, Undefined and numeric values confirmed 2026-09-30 |
| AccountNameSeparator | string | Required | Stored separator; one non-whitespace character; UI empty/whitespace defaults to / on focus loss or Save; Unicode counting TQ-01 | BR-012; stored setting/name confirmed 2026-09-29; type proposed |
| AccountNameAddCurrency | bool | Required | Local flag, default false, append selected account currency identifier | LocalConfig property name and bool type confirmed 2026-10-08; required with existing default false; BR-005/012 |
| SyncTrigger | enum | Required | ManualOnly = 0, OnStart = 1, OnExit = 2; default ManualOnly | BR-034; names and numeric values confirmed 2026-09-30 |
| ConflictPriority | enum | Required | Undefined = 0, Master = 1, Local = 2; default Local | User correction 2026-09-30 supersedes BR-029 default; names and numeric values confirmed 2026-09-30 |

Confirmed account-name format (2026-09-29): derive the format from stored AccountNameOrder and AccountNameSeparator, with the Local Add currency behavior. Do not persist a separate format string. LocalConfig.AccountNameAddCurrency supplies the flag; all-empty checked slash format is //(UAH), unchecked is //.

Default ConflictPriority is Local (user correction, 2026-09-30), matching the existing code. This changes only the initial preference; existing conflict-resolution and validity rules remain. The user reaffirmed Local as the default on 2026-10-08; BRD 0.218 BR-029 is aligned.

**SQLite v5.** SystemConfig.CurrentRevision identifies the installed snapshot. Pending Local edits do not advance it. Replacement installs the validated revision with the candidate. A failed replacement retains the previous database and revision. LocalRegistration.SyncRevision separately tracks Master acknowledgement.

Exactly one LocalConfig row per local copy. Local generates its Id once. Preserve the row and its identity through database replacement; never merge or synchronize it with Master configuration. No login/password assumed here. Lifecycle initialize/update locally. Local settings use the confirmed single-application editing scope; transaction integrity remains TQ-02 and auditing remains unresolved. Defaults/format constraints are confirmed business rules; physical columns are proposals.

#### Confirmed model enums — 2026-09-30

The requesting user confirmed the current Business.Models enums as the source for these names and numeric values. These are explicit stable assignments, not declaration-order assumptions. AccountNameOrder replaces DefaultAccountNameOrder as both the enum name and the Local configuration property name; The later 2026-10-08 naming decision uses AccountNameSeparator and AccountNameAddCurrency for the separator and currency flag; AccountNameOrder remains unchanged. The corresponding DTO-015 property uses AccountNameOrder too. Undefined is an unset sentinel, not a seventh component permutation or a third conflict source. This confirmation does not enable the reserved Planned transaction workflow or change existing defaults.

| Enum | Names and numeric values | Usage / default |
| --- | --- | --- |
| AccountNameOrder | Undefined = 0; CorrespondentCategoryProject = 1; CorrespondentProjectCategory = 2; CategoryCorrespondentProject = 3; CategoryProjectCorrespondent = 4; ProjectCorrespondentCategory = 5; ProjectCategoryCorrespondent = 6 | PM-012; default CorrespondentCategoryProject = 1 |
| ConflictPriority | Undefined = 0; Master = 1; Local = 2 | PM-012; default Local = 2 |
| SyncTrigger | ManualOnly = 0; OnStart = 1; OnExit = 2 | PM-012; default ManualOnly = 0 |
| ModificationType | None = 0; Content = 1; Order = 2 | Shared tracking; flags combine as Content plus Order = 3; None indicates no uncaptured edits; new creations are detected separately by EditRevision null |
| TransactionState | Undefined = 0; Draft = 1; Planned = 2; Confirmed = 3 | PM-006; persisted states are Draft, Planned and Confirmed; Undefined is rejected |

### PM-013 — OwnerAdministration

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| OwnerId | string | Required | Validated oid within the configured tenant. One Owner may own multiple Masters. | BR-005, cloud decision 2026-12-22 |
| TenantId | uuid | Required | Configured external tenant validated against tid, paired with OwnerId | BR-005, proposed mapping |
| MasterDatasetKey | string | Required | Owned master | BR-001; proposed |
| ActiveVersion | int64 | Required | Current published PM-016 | S publication; proposed |

The table above is the historical combined Owner/Master proposal for the prototype. For redesigned Setup see [Master administration database and contract boundary](#master-administration-database-and-contract-boundary) for the proposed Owner (PM-013), Master (PM-017) and DeletedMaster (PM-018) split. The redesigned registry resides in Azure SQL Database and is excluded from business snapshots. No first-release change/recovery workflow. Lifecycle first creation; concurrency serialized publication/creation unresolved TQ-04. Audit fields unresolved. No multi-owner roles added.

### PM-014 - LocalRegistration

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| Id | uuid | Required | Registration primary key | Confirmed 2026-10-21; reaffirmed 2026-11-11 |
| LocalDatasetKey | string | Required | Unique within dataset database | Confirmed |
| Registered | datetime | Required | UTC registration timestamp preserved across retries. | Setup / Databases |
| SyncDateTime | datetime | Nullable | UTC acknowledgement time; null before initial acknowledgement | Confirmed |
| SyncRevision | int64 | Required | Initially 0; acknowledged revision never decreases | Confirmed |

Shared business schema on Master and Local, not Admin.db. No MasterDatasetKey, LastSuccessfulSyncAt or SnapshotRevision fields. Containing database identifies Master dataset. Local does not capture or merge this metadata. Registration inactivity in cloud Setup follows BR-041. Confirmed 2026-12-12 under BR-032, exclude a registration from deletion-marker thresholds while SyncDateTime is null. Include it from its first acknowledgement, even at revision zero, while the registration remains valid. Remove expired registrations before evaluating the threshold.

### PM-015 - Synchronization persistence

Former SynchronizationState/attempt schema retired; no persistent Stage, PublishedVersion or InstalledVersion record. LocalJson stores durable SyncContainer with ordered immutable batches; SystemConfig.CurrentRevision records installation and LocalRegistration records acknowledgement.

LocalSyncBatch is the durable Master receipt in shared business schema:

| Property | Canonical type | Nullability | Constraint / relationship | Source/status |
| --- | --- | --- | --- | --- |
| Id | uuid | Required | Receipt primary key | Confirmed 2026-10-21; reaffirmed 2026-11-11 |
| LocalRegistrationId | uuid | Required | FK to LocalRegistration; restrictive deletion; required registration navigation | Confirmed |
| SyncKey | string | Required | Immutable batch identity; unique with registration | Confirmed |
| Revision | int64 | Required | Assigned accepted batch revision | Confirmed |
| PayloadHash | string | Required | Detect identity reuse with different payload | Confirmed |

Business changes, receipt and CurrentRevision commit atomically per new batch. Identical replay is not applied again. Local does not capture or merge receipts. Credentials remain outside snapshots.

### PM-016 - Published Master snapshots

Standalone database files, not a separately required MasterVersion metadata table. Revision is SystemConfig.CurrentRevision. Persistent names: Master_{MasterKey}/master.db and Master_{MasterKey}/snapshot_{Revision}.db. Publish snapshot before main database. Download selects latest revision published through master.db; initial revision zero uses main database.

The earlier in-process baseline retained all persistent snapshots. Under BR-045 each Master must retain the published revision and any revision still in use during cleanup. Acknowledge updates only master.db, never immutable snapshots. Temporary directories follow current lifecycle cleanup.

Logs and session reports are not extra synchronized business tables. Logs are files in log folder, seven-day retention; latest sync report is session memory only (BR-043).

WinUI and the local Web API create the configured diagnostic directory. The default is `Logs` beside each executable. Resolve relative paths from the application base directory and use absolute paths as supplied. Write one UTF-8 JSON Lines file per day named `yyyy-MM-dd.log`, with English technical messages and permitted business text preserved in its original language. Use device-local calendar dates for daily filenames and local timestamps with their UTC offset inside entries. Only at startup, remove files dated earlier than the current local date minus six days. Files that age out during a session or could not be deleted remain eligible at the next startup. Never log passwords, authentication tokens or authorization headers. Include operation names and error details, excluding those sensitive values.

The first Windows version runs unpackaged from a writable folder, as confirmed by the requesting user, 2026-10-07. Target Windows 11 only initially; Windows 10 support is not required. Use the same .NET major version as the existing backend. Use stable Windows App SDK and CommunityToolkit.Mvvm releases with explicit package versions, excluding preview packages. Exact compatible version pins and minimum Windows 11 build remain to be selected. This permits the application-created Logs directory beside the executable. Do not use MSIX deployment for this first-version delivery. Distribute a ZIP containing the application folder; the user extracts it into a writable location and runs the executable. Bundle the .NET and Windows App SDK runtimes with the application so these runtimes do not require separate installation. Use ordinary managed .NET compilation without Native AOT, and publish an x64 application ZIP for the first Windows release, including matching native/runtime dependencies. Native ARM64 and 32-bit packages are not part of this initial delivery. Store the Windows application local SQLite database in a Data directory beside the executable. The release ZIP contains application files and runtimes, but no user database, logs or personal settings. Updates are manual in version one: close the app and replace application files while preserving data, logs and settings. Do not provide a built-in updater. Existing UI-preference storage under the Windows user profile remains unchanged. Database compatibility checks and automatic all-or-nothing supported migrations follow the confirmed migration rule; remaining supported migration mappings and synchronization coordination stay under TQ-06. This is a deployment requirement, not an application/project modification in this documentation turn.

## DTO Schemas

Except for the historical local Setup contracts (DTO-039–041) and references to confirmed int64 snapshot-version/entity-revision semantics, DTO directions, operation assignments, fields, types and nullability below are **proposed**; business validation sources remain binding. DTOs are separate projections, not persistent records or permission to expose administrative/audit fields. No OP uses a PM as input/output. `None` means no payload, not no authorization.

Each property cell uses `name: canonical type`; the following column lists nullability in the same order. DTO-039 through DTO-041 below describe only the retired Create / Connect flow. For Databases use the [client contracts](#client-synchronization-contracts-for-databases) and [Master administration contracts](#master-administration-database-and-contract-boundary). Their detailed contract review remains open. `array<object>` items refer to an explicitly named DTO projection or nested object below. DTO fields never expose PasswordHash, cloud file locations or other owners' registration data.

| ID / name / direction | Properties and canonical types | Nullability (same order) | Validation / domain mapping / source | Consuming operations |
| --- | --- | --- | --- | --- |
| DTO-001 Read parameters / input | Method-specific uuid and date parameters | Required except explicitly nullable parameters | GetAllCurrencies and GetDefinitions take no parameters. GetRates takes currencyId; GetRate takes accountId and date. Transaction-list navigation reads take a selected inclusive end date plus the selected identity for By methods; C# signatures now return TransactionListInfo and accept DateOnly date. Post-edit refresh uses TransactionRefreshParam and TransactionRefreshInfo through ITransactionService.RefreshTransactions under the refresh rule below; a separate OP identifier remains to be assigned. Balance reads take date and optionally the required accountId for the single-account method. Date ranges are inclusive; reversed ranges fail validation. | OP-015,019,026,030,031,038,057–061 |
| DTO-002 Typed lists / output | List of the operation-specific record | Required; empty allowed | CurrencyProfile, CurrencyInfo, CurrencyRateInfo, TransactionInfo or ReportInfo as selected by the operation. Transaction-list reads OP-026/057–060 additionally require an exceeded-limit indication alongside their capped TransactionInfo collection; its exact wrapper/field declaration is unresolved. Other typed-list results are unchanged. | OP-014,015,019,026,038,057–060 |
| DTO-003 IdentityCommand / request | Id: uuid | Required | Target identity; no local expected-revision token under the confirmed single-application editing scope. Delete/apply behavior supplied by OP. | OP-008,013,018,023,028,029,034,035,036,040 |
| DTO-004 GroupParam / GroupInfo | GroupParam: ParentId: uuid; IsFavorite: bool; Name: string; Description: string<br>GroupInfo: Id: uuid; ParentId: uuid; ParentName: string; Name: string; Description: string; Order: int32; IsFavorite: bool; IsRoot: bool | GroupParam: Required; Required; Required; Nullable<br>GroupInfo: Required; Required; Required; Required; Nullable; Required; Required; Required | GroupParam is mutation input; identity is a separate Update argument. GroupInfo is read-only output. Root, uniqueness and hierarchy rules BR-006–009 apply; Order and favorites also have separate actions. | OP-006; tree reads use DTO-031 instead |
| DTO-005 ElementParam / ElementInfo | ElementParam: GroupId: uuid; IsFavorite: bool; Name: string; Description: string<br>ElementInfo: Id: uuid; GroupId: uuid; GroupName: string; Name: string; Description: string; Order: int32; IsFavorite: bool | ElementParam: Required; Required; Required; Nullable<br>ElementInfo: Required; Required; Required; Required; Nullable; Required; Required | ElementParam is mutation input; identity is separate on Update. ElementInfo serves Category, Project and Correspondent reads. Group/name/description rules BR-008–010 apply. | OP-010–OP-012; tree reads use DTO-032 instead |
| DTO-006 CurrencyParam / CurrencyInfo / CurrencyProfile | CurrencyParam: Name: string<br>CurrencyInfo: Id: uuid; Code: string; Name: string; EnglishName: string; Symbol: string; Order: int32; IsFavorite: bool<br>CurrencyProfile: Id: uuid; Code: string; EnglishName: string; Symbol: string | All fields required | Update accepts only Name, trimmed length 1–6. Add requires currencyId (uuid) and initialRate (decimal). For a new currency, copy the selected catalog Code to Code and Name, and copy EnglishName and Symbol. Preserve the existing restoration rules for a deleted currency. Code, Symbol and EnglishName are read-only. BR-013/014/017; confirmed 2026-10-09. | OP-014/015 via DTO-002, OP-016, OP-075 |
| DTO-007 CurrencyRateParam / CurrencyRateInfo | CurrencyRateParam: CurrencyId: uuid; Date: date; Rate: decimal; Description: string<br>CurrencyRateInfo: CurrencyId: uuid; Date: date; Rate: decimal; Description: string; IsInitial: bool | CurrencyRateParam: Required; Required; Required; Nullable<br>CurrencyRateInfo: Required; Required; Required; Nullable; Required | Currency/date select the upsert target. Description is optional; IsInitial is output-only and derived from the fixed initial date. Positive rounded rate and base rate 1 rules apply. BR-014/017/021. | OP-017, OP-019 via DTO-002 |
| DTO-008 AccountParam / AccountInfo | AccountParam: CurrencyId: uuid; CategoryId: uuid; CorrespondentId: uuid; ProjectId: uuid; GroupId: uuid; IsFavorite: bool; Name: string; Description: string<br>AccountInfo: Id: uuid; GroupId: uuid; GroupName: string; Name: string; Description: string; Order: int32; IsFavorite: bool; CurrencyId: uuid; CurrencyName: string; CategoryId: uuid; CategoryName: string; CorrespondentId: uuid; CorrespondentName: string; ProjectId: uuid; ProjectName: string | AccountParam: Required; Nullable; Nullable; Nullable; Required; Required; Required; Nullable<br>AccountInfo: Required; Required; Required; Required; Nullable; Required; Required; Required; Required; Nullable; Nullable; Nullable; Nullable; Nullable; Nullable | AccountParam is mutation input; AccountInfo is editor output. Currency is immutable after first save. GetDefaultName retains classification inputs/string output and adds CurrencyId; Business resolves the code and reads AccountNameAddCurrency from LocalConfig. No bool method argument. CurrencyId may be null when AccountNameAddCurrency is false; a valid currency is required when true. BR-010–012. | OP-022,025; tree reads use DTO-032/033 instead |
| DTO-009 TransactionParam / TransactionInfo / TransactionEntryParam / TransactionEntryInfo / DuplicateTransactionInfo / ApplyTemplateInfo / ApplyTemplateEntryInfo | TransactionParam: DateTime: datetime; Description: string; State: TransactionState; Entries: array<TransactionEntryParam><br>TransactionInfo: Id: uuid; DateTime: datetime; State: TransactionState; Description: string; Entries: array<TransactionEntryInfo><br>TransactionEntryParam: AccountId: uuid; Amount: decimal; Rate: decimal<br>TransactionEntryInfo: AccountId: uuid; AccountName: string; CurrencyId: uuid; CurrencyName: string; Amount: decimal; CumulativeAmount: decimal; Rate: decimal<br>DuplicateTransactionInfo: DateTime: datetime; Description: string; Entries: array<TransactionEntryInfo><br>ApplyTemplateInfo: DateTime: datetime; Description: string; Entries: array<ApplyTemplateEntryInfo><br>ApplyTemplateEntryInfo: AccountId: uuid; Amount: decimal; Rate: decimal | TransactionParam: Required; Nullable; Optional (default Confirmed); Required<br>TransactionInfo: Required; Required; Required; Nullable; Required<br>TransactionEntryParam: Required; Required; Required<br>TransactionEntryInfo: Required; Required; Required; Required; Required; Required; Required<br>DuplicateTransactionInfo: Required; Nullable; Required<br>ApplyTemplateInfo: Required; Nullable; Required<br>ApplyTemplateEntryInfo: Required; Required; Required | Input and output records are separate. Entry list order determines Position on save. No entry Id or Position input. BaseAmount is calculated, not an input field. TransactionParam accepts State (Draft, Planned or Confirmed; default Confirmed for omitted input). Business honors it for at least two valid entries with an exact zero rounded base total; otherwise Business forces Draft. Undefined and unknown states are rejected. Every present entry remains valid; Confirmed-to-Draft is allowed. Duplicate/apply outputs prepare unsaved editor content. BR-015–021. | OP-026/057–060 via DTO-002, OP-027,029,034 |
| DTO-010 MergeCommand / request | SourceId: uuid; DestinationId: uuid | Required; Required | Same derived group type in PM-001; type-specific operation selection remains TQ-05. Source/destination explicit; root source/descendant destination invalid. Equal source and destination IDs return immediately without exception or changes under the confirmed no-op rule. BR-007/008. | OP-007 |
| DTO-011 TemplateParam / TemplateInfo / TemplateEntryParam / TemplateEntryInfo / FromTransactionInfo | TemplateParam: GroupId: uuid; IsFavorite: bool; Name: string; Description: string; Entries: array<TemplateEntryParam><br>TemplateInfo: Id: uuid; GroupId: uuid; GroupName: string; Name: string; Description: string; Order: int32; IsFavorite: bool; Entries: array<TemplateEntryInfo><br>TemplateEntryParam: AccountId: uuid; Amount: decimal<br>TemplateEntryInfo: AccountId: uuid; AccountName: string; CurrencyId: uuid; CurrencyName: string; Amount: decimal<br>FromTransactionInfo: Description: string; Entries: array<TemplateEntryInfo> | TemplateParam: Required; Required; Required; Nullable; Required<br>TemplateInfo: Required; Required; Required; Required; Nullable; Required; Required; Required<br>TemplateEntryParam: Required; Required<br>TemplateEntryInfo: Required; Required; Required; Required; Required<br>FromTransactionInfo: Nullable; Required | Input and output records are separate. Description is optional. Entries may be empty; list order determines Position on save. FromTransaction prepares unsaved template content. BR-022. | OP-033,036; tree reads use DTO-032 instead |
| DTO-012 ReportDefinitionInfo | MetadataInfo: object; Category: object; Correspondent: object; Project: object | Required; Required; Required; Required | Current nested schemas and numeric enums are defined in Current Reporting UI handoff. No embedded report identity. | ConvertToDefinition/ConvertFromDefinition; saved Json |
| DTO-013 Report catalog input/output | ReportParam, ReportInfo, ReportElementInfo, ReportTreeInfo | Explicit field nullability in Current Reporting UI handoff | Business owns opaque Json; tree excludes Json. ReportParam has no Id; Update receives identity separately. | OP-038/039; GetReportsTree |
| DTO-014 ReportCalculationInfo | Name: string; MetadataInfo: object; SettingsInfo: object; Currencies: array<object>; Tables: array<object>; Rates: array<object>; Warnings: array<string> | Required for all properties | Current nested schemas in Current Reporting UI handoff. No persistent result cache; AccountBalanceInfo remains separate. | OP-037; SaveCsv |
| DTO-015 SaveLocalConfiguration / LocalConfigurationInfo / SystemConfigurationInfo | Local read/save: AccountNameOrder: enum; AccountNameSeparator: string; AccountNameAddCurrency: bool; ConflictPriority: enum; SyncTrigger: enum<br>System read: BaseCurrencyId: uuid; AmountPrecision: int32; RatePrecision: int32 | All Required | Local settings editable and never synchronized; System settings read-only. No SaveSystemConfiguration or balancing selection. Enums follow PM-012. | OP-041,042,055 |
| DTO-016 | Retired | — | Former SetupRequest. Use DTO-039 for Create and direct arguments for Connect. | — |
| DTO-017 | Retired | — | Former SetupResult. Create and Connect complete without a result payload. | — |
| DTO-018 StatusResult / response | State: enum, MasterExists: bool, Message: string | State required, others nullable | Deferred Diagnostics proposal only. No Setup consumer. | OP-051/052 |
| DTO-039 CreateLocalParam / request | LocalDatasetKey: string, BaseCurrencyId: uuid, AmountPrecision: int32, RatePrecision: int32 | All required | Synchronization.Contracts. Nonempty session key and permanent catalog Id. Both precisions 0–4 inclusive, defaults 2 and 4 respectively. Use LocalDatasetKey for registration and LocalConfig only. | OP-003 |
| DTO-040 CreateMasterParam / request | MasterId: string, BaseCurrencyId: uuid, AmountPrecision: int32, RatePrecision: int32 | All required | Exchange.Models. Nonempty new Master identity and permanent catalog Id. Same precision constraints as DTO-039. Initialize immutable SystemConfig fields. No Local identity. | OP-078 |
| DTO-041 MasterInfo / response item | Id: string | Required | Exchange.Models. The legacy discovery result contained only a Master identity. | OP-076/077 |
| DTO-019 SynchronizeRequest / SynchronizeInfo | Master request: Container: SyncContainer<br>Master response: Revision: int64 | Required; Required | Typed Exchange.Models container; result is revision observed after all batches. Local workflow accepts cancellation and orchestrates this exchange. No request-level attempt key or duplicate priority/schema fields. | OP-043 |
| DTO-020 SyncIdentity | Retired | - | Removed with separate GetOutcome/Cancel/Recover operations. ID reserved. | Retired OP-044,045,048 |
| DTO-021 DownloadInfo / response | Revision: int64; Content: snapshot stream | Required; Required | Actual revision and caller-owned stream; no TransferToken handshake. Setup initial-transfer packaging is separate and deferred. | OP-046 |
| DTO-022 AcknowledgeRequest / AcknowledgeInfo | Request: MasterDatasetKey: string; LocalDatasetKey: string; InstalledRevision: int64<br>Response: IsSuccess: bool | All Required | Acknowledge installed revision monotonically and idempotently; no new business revision. | OP-047 |
| DTO-023 DownloadRequest / request | MasterDatasetKey: string; LocalDatasetKey: string; MinimumRevision: int64 | All Required | MinimumRevision is a lower bound. Latest published consistent snapshot; no prior synchronization or transfer token. | OP-046 |
| DTO-024 SyncReport / response | SyncKey: string; Items: array<object>; Messages: array<string> | Nullable; Required; Required | Items shape C below; latest attempt/session only. BR-043. | OP-050 |
| DTO-025 DiagnosticEvent / request | OccurredAt: datetime; OperationId: string; Message: string; Detail: string | Required; Required; Required; Nullable | Local log; secret redaction/content policy TQ-08. No password/token logging intended. BR-043. | OP-052 |
| DTO-026 ValueResult / response | Name: string; Rate: decimal | Nullable; Nullable | Name only for account-name operations; Rate only for GetRate. No other field implied. BR-012/015. | OP-025,030 |
| DTO-027 ClassificationMerge / request | SourceId: uuid; DestinationId: uuid | Required; Required | Source element to replace and destination element to retain within Category, Correspondent or Project. Classification merge behavior confirmed 2026-10-01; DTO shape proposed. | OP-053 |
| DTO-028 AccountReplacement / request | SourceId: uuid; DestinationId: uuid | Required; Required | Source and destination Accounts must share a currency. Replacement behavior confirmed 2026-10-01; DTO shape proposed. | OP-054 |
| DTO-029 RateDeletion / request | CurrencyId: uuid; FromDate: date; ToDate: date | Required; Required; Required | Currency/date-range selector matching the existing rate Delete signature. Exclude the initial rate. Range behavior confirmed 2026-10-01; DTO packaging proposed, inclusive endpoints confirmed 2026-10-01 (FromDate <= Date <= ToDate); FromDate > ToDate throws a validation exception without mutations or a commit (confirmed 2026-10-01). | OP-020 |
| DTO-030 TreeInfo / response | Groups: array<DTO-031>; Elements: array<DTO-032> | Required; Required | Current code and confirmed lightweight tree design: stable, initially empty collections; flat groups and elements for one catalog family. No mixed catalog types or editor-specific detail payloads. | OP-009 |

| DTO-031 GroupInfo / response | Id: uuid; ParentId: uuid; ParentName: string; Name: string; Description: string; Order: int32; IsFavorite: bool; IsRoot: bool | Required; Required; Required; Required; Nullable; Required; Required; Required | Shared group projection in Services/Trees, as in current code. Root included once; ParentId and Order construct the hierarchy. Only Name, Description and IsFavorite are visible columns; ParentName is auxiliary current-code metadata, not an extra tree column. No sync revisions. | OP-005,009,062 |
| DTO-032 ElementInfo / response | Id: uuid; GroupId: uuid; GroupName: string; Name: string; Description: string; Order: int32; IsFavorite: bool | Required; Required; Required; Required; Nullable; Required; Required | Shared lightweight element projection in Services/Trees, as in current code. Id/GroupId support selection and placement; Order controls sibling position. GroupName is auxiliary current-code metadata, not an extra tree column. | OP-009; base of DTO-033 |
| DTO-033 AccountElementInfo / response | DTO-032 fields; CurrencyId: uuid; CurrencyName: string | Inherited; Required; Required | Account tree element extends ElementInfo. CurrencyName is the fourth visible column; CurrencyId is identity metadata. CategoryId, CorrespondentId and ProjectId are absent from this tree projection, so it cannot supply the full account editor. | OP-062 via DTO-034 |
| DTO-034 AccountTreeInfo / response | Groups: array<DTO-031>; Elements: array<DTO-033> | Required; Required | Flat account tree with shared groups and account elements, including CurrencyName. Root appears once; groups have no account currency value. Separate stable collections, matching current code. | OP-062 |
| DTO-035 ConfigurationInfo / output | BaseCurrencyId: uuid; AmountPrecision: int32; RatePrecision: int32; AccountNameOrder: enum; AccountNameSeparator: string; AccountNameAddCurrency: bool; ConflictPriority: enum; SyncTrigger: enum | Required; Required; Required; Required; Required; Required; Required; Required | Existing flat detached snapshot combining System and Local settings, reused for Settings reads. AccountNameAddCurrency is included in the implementation together with AccountNameOrder and AccountNameSeparator. All C# properties are init-only. No persistent models, navigation objects, configuration row IDs, dataset keys or sync revisions. Enum meanings follow PM-012. Reading does not save. | Internal IConfigOperation; OP-071; configuration used by OP-025 |

### Nested DTO objects — decision status per field

| Shape | Property | Canonical type | Nullability | Validation / mapping |
| --- | --- | --- | --- | --- |
| E transaction entry | AccountId | uuid | Nullable | Required on save; nullable only for unfinished editor |
| E | Amount | decimal | Nullable | Blank becomes zero on save |
| E | Rate | decimal | Required | Positive after rounding; base fixed 1 |
| E | BaseAmount | decimal | Nullable | Derived/read-only: Amount × Rate rounded per entry to AmountPrecision places, midpoint-to-even; not persisted or trusted from input |
| T template entry | AccountId | uuid | Required | PM-005 |
| T | Amount | decimal | Required | AmountPrecision fractional places |
| S selection dimension | IncludedGroupIds | array<uuid> | Required | Saved explicit group inclusions |
| S | ExcludedGroupIds | array<uuid> | Required | Saved explicit exclusions |
| S | IncludedElementIds | array<uuid> | Required | Explicit element inclusions |
| S | ExcludedElementIds | array<uuid> | Required | Explicit element exclusions |
| S | IncludeUnassigned | bool | Required | Explicit null-classification choice |
| C sync report count | EntityType | enum | Required | Group,Classification,Currency,Rate,Account,Transaction,Template,Report |
| C | Created | int32 | Required | Received local business changes; zero omitted in display |
| C | Updated | int32 | Required | Same |
| C | Deleted | int32 | Required | Same |

Reporting result replacement (Draft 2026-11-19): the previous CurrencyHeader/CurrencySubtotal/GrandTotal flat-row contract is superseded by the classification-table behavior in BRD 0.219. See the proposed structured DTO-014 below. Existing OP-031/061 AccountBalanceInfo remains unchanged. UI/CSV must use the same ordered calculated values; warning text is separate from data.

Local mutation DTOs have no expected-revision fields under the confirmed single-application editing scope; cross-device conflict detection continues to use the synchronization contract.

Mutation inputs and read outputs are separate records. Operations must reject/ignore client-owned audit/derived values per a final TQ-02 contract. Response field exposure must be approved before implementation. DTO-019 uses the confirmed typed SyncContainer contract below; no opaque Changes object remains.

### UI-driven DTO extensions and DTO-036 — ReportRunPeriod

The following property names, directions, field exposures, types/nullability and operation assignments are proposals until confirmed. BRD behavior is confirmed; no persistent model is an operation payload.

- DTO-013: include GroupId: uuid Required and IsFavorite: bool Required in save/read report shapes, and Order: int32 Required in reads, following the confirmed shared catalog conventions. Reordering uses the shared catalog action rather than changing Order through the editor. Existing Name/Definition remain; results are never persisted report data.
- DTO-015: include AccountNameAddCurrency: bool Required in Local read/save shapes, with existing initialization default false. The setting is persisted in LocalConfig and is not synchronized. Migration mechanics remain TQ-06.
- Setup uses DTO-039–041. Connect and RegisterLocal each receive two required nonempty string arguments, MasterId and LocalDatasetKey. Connect inherits the existing Master’s currency and precision. StartupState and SetupStage are client enums defined in the opening Setup contracts.
- DTO-035 retains the existing flat ConfigurationInfo POCO/record with mixed Local/System properties. Extend its Local settings with AccountNameAddCurrency: bool Required. OP-025 reads the saved flag through existing internal configuration access; the UI does not pass a bool to GetDefaultName. Reuse this flat read shape for OP-071; no nested Local/System result wrappers.
- Settings read OP-071 returns DTO-035 with read-only System values and Local settings. OP-072 atomically saves editable Local settings only. SystemConfig has no editable fields, balancing selection or sync flags.
- Corrected 2026-10-08: IAccountService.GetDefaultName adds CurrencyId alongside the three classification IDs and reads the saved LocalConfig.AccountNameAddCurrency flag through existing configuration access. No AddCurrency bool parameter. Business resolves the currency code and returns the generated string. CurrencyId is nullable but must identify an existing non-deleted currency when AccountNameAddCurrency is true; the suffix uses UAH/USD/EUR as in the confirmed examples.

DTO-036 is a historical logical date-save shape, not an exposed service method. OP-070 is implemented by converting only changed dates and calling Business Update; see Current Reporting UI handoff. The older field table below is retained for identity traceability, not code generation.

| Property | Canonical type | Nullability | Validation / mapping | Source / decision status |
| --- | --- | --- | --- | --- |
| ReportId | uuid | Required | Existing Report identity, not create | Shared identity convention; DTO shape/type/nullability/exposure proposed |
| From | date | Nullable | Inclusive lower boundary; change only saved From | BR-026 optional concept confirmed; DTO type/nullability/exposure proposed |
| To | date | Nullable | Inclusive upper boundary; reject From > To when both set | BR-026 optional concept confirmed; DTO type/nullability/exposure proposed |

Authorization: ROLE-001/current local dataset under BR-001/002/039. Service validates independently of disabled UI Run. Side effects are saved dates only with ordinary report content tracking. One atomic date mutation and same-period no-op are proposals under existing local mutation rules. Calculation/export are separate non-mutating work. Missing-report/error/output details remain TQ-07/16.

### Combined Settings operations — confirmed 2026-10-08

Source: requesting user agreed to all three proposed Settings contracts. Settings reuses the existing flat configuration read object, saves editable Local values in one Business call and one database transaction, and passes CurrencyId to IAccountService.GetDefaultName. The function reads AccountNameAddCurrency from LocalConfig. The correction supersedes the earlier explicit bool argument and proposed nested read result; BRD 0.218 records the corrected naming-setting source.

| OP | Logical owner/action | Input and output | Authorization and effects |
| --- | --- | --- | --- |
| OP-071 | Business ISettingsService.GetSettings | No selection identity; returns the existing flat ConfigurationInfo shape (DTO-035), mixing Local/System properties. Extend it with the Local flag; no nested section wrappers. | ROLE-001, own local dataset; local read, no login or writes. Available between synchronization attempts. |
| OP-072 | Business ISettingsService.SaveSettings | Editable Local settings only: account-name order, separator, AccountNameAddCurrency, conflict priority and sync trigger. Exclude System values and balancing identity. Exact request/result packaging remains proposed. | ROLE-001; normal editing/validation gates. Save all Local settings atomically. Failure preserves saved settings and editor input. Local settings never synchronize. |

One data-service scope covers the complete logical OP-072 call and its transaction; separate scopes/commits per section cannot implement this boundary. Existing immutable base currency/precision and balancing-account rules remain binding. OP-041/042/055/056 remain reserved as retired identifiers. The Settings screen uses Business ISettingsService under OP-071/072.

OP-025 still only generates a name and never saves the account. It receives the three classification IDs and CurrencyId, resolves the currency code in Business, and reads saved Local naming order/separator/AccountNameAddCurrency. Existing internal IConfigOperation.GetConfiguration and flat ConfigurationInfo were observed during this documentation update; the new flag is a required extension, not a claim of implemented code. OP-071 is the Settings-facing contract and does not restore retired public Business OP-065. CurrencyId may be null with AccountNameAddCurrency false. With it true, a missing, unknown or deleted currency causes a validation failure; no name is returned and no data is changed. Disable Restore default name until a valid currency is selected. The ordinary account-save currency requirement is unchanged.

## API/BFF Service Contracts

[Cloud Setup operation inventory](#operation-inventory-and-architecture-decisions) covers proposed OP-080 through OP-086 and the affected existing operations. Detailed cloud contracts follow architecture review.

### Shared operation contract profiles

Use the [Databases operation inventory](#operation-inventory-and-architecture-decisions) and [authorization rules](#security-and-authorization) for the migrated flow. Operations marked Legacy document the former in-process test release. Other operation and DTO selections remain proposed unless confirmed. The Functions routes exist. Remote client mapping and end-to-end verification are pending. No persistent model is an API argument or result.

- **L/R — local read:** ROLE-001; no login; only active usable local business state, except setup/status/configuration/report/log administration exceptions explicitly listed. No business mutation; consistent read snapshot proposed. Repeatable read with current-data result, not identical cached response. BR-002/005/039. Read consistency and transaction boundaries remain TQ-02; no local expected-revision token is required.
- **L/W — local mutation:** ROLE-001; usable local state, no editing during sync/wait. UI actions are separate API operations: drag-and-drop reorder, add, edit and setFavorite each save their own result to local persistence. Validate before commit. Confirmed 2026-09-30: an entity change and its applicable ModificationType flags are saved together by that operation; a failure must not persist the content without its sync flag. For example, setFavorite sets IsFavorite and adds Content while preserving any Order bit, then saves the entity. This does not combine separate UI actions into one save. Confirmed 2026-10-01: a reorder operation commits all affected rows and their applicable flags together, with rollback of the entire reorder on failure. Supported merges also commit all affected rows and flags once under the confirmed merge transaction rule. Confirmed 2026-10-01: each successful state-changing local API function persists its complete result through AcceptChanges; the current application uses one call and one local transaction per action. All affected rows, dependent changes and applicable sync flags commit together or roll back together. For transaction/template edits this includes parent changes, removal of old entries, insertion of the complete replacement set, assigned positions and parent Content flag. Successful state-changing actions cannot omit persistence. Previously confirmed early no-op returns, validation failures, unsupported operations, reads and previews do not require a commit. This local action boundary does not collapse the separate durable stages of synchronization or setup into one transaction. Existing data unchanged on numeric failure (BR-017). Confirmed local-write retry policy (2026-10-01): do not automatically retry Add/Update/Delete after failure. Surface the error and let the user explicitly retry. Do not assume repeated Add is idempotent or introduce automatic replay of failed local writes. Synchronization retains its separate durable SyncKey retry/recovery rules. Effects supplied in row.
- **P — preview:** same local authorization as L/R, no persistence; recalculated from current inputs; repeated call may reflect changed rates/catalog. Transaction save remains separate.
- **S — Setup.** ROLE-001 can create, open and switch Locals offline. Master operations require the authenticated Owner, including registration, Download and Acknowledge. Publication, registration, installation and acknowledgement have separate durable outcomes. The earlier unauthenticated Create / Connect sequence applies only to rows marked Legacy.
- **C — cloud sync:** ROLE-001 authenticated owner and owned LocalDatasetKey/SyncKey/version; remembered authorization. Durable operation outcome; before-publication and after-publication boundaries are BR-038. Same SyncKey must not reapply published batch; receipts repeat safely. Exact durable protocol TQ-04. No implicit rollback after cloud publication.
- **D — local diagnostics/status:** ROLE-001 or application acting for that owner; no cloud auth. Does not grant blocked business access. Session report read/log writes/cleanup effects specified below; timing and filesystem transaction policy TQ-08.

Confirmed merge no-op rule (2026-10-01): supported group, classification and account merge operations (OP-007, OP-053, OP-054) compare source and destination IDs first. If they are equal, return immediately without exception, loading or updating entities, deletion, commit, or modification-flag changes. Do not run the distinct-source merge workflow. This is normal completion, not a validation failure. The unsupported Template CombineElements stub remains unsupported; this rule does not enable template merging.

Confirmed merge transaction boundary (2026-10-01): each actual group, classification or account merge (OP-007/053/054) prepares all required changes and commits once to local SQLite. The transaction includes reference replacements or group-member moves, required collision renaming and order normalization, affected aggregate/content/order flags, source deletion under its normal lifecycle. Either the entire merge commits or all its persistent changes roll back. The user described this as one unit-of-work AcceptChanges call. Equal-ID no-op calls make no commit. Separate API actions retain separate save boundaries.

For each operation the profile is its explicit authorization, transaction and idempotency policy reference. Where marked unresolved, approval is blocked until specified. No capability acquires an automatic new cloud endpoint just because listed here.

| SVC | Logical service | Purpose / source |
| --- | --- | --- |
| SVC-001 | Synchronization.Contracts.Services.ILocalSetupService | BC-001/002, BR-001–005/017 |
| SVC-014 | Master.Contracts.Services.IMasterAdministrationService | BC-001/002, BR-001–004/017 |
| SVC-002 | GroupService | BC-003; BR-006–009 |
| SVC-003 | ClassificationService | BC-003; BR-010/011 |
| SVC-004 | CurrencyService | BC-004; BR-013–017/021 |
| SVC-005 | AccountService (interface IAccountService) | BC-004; BR-010–012 |
| SVC-006 | TransactionService | BC-005; BR-015–021 |
| SVC-007 | TemplateService | BC-006; BR-022 |
| SVC-008 | Reporting IReportHandlingService; catalog responsibilities implemented by Business IReportService/IReportGroupService | BC-007/008; BR-023–028; see Current Reporting UI handoff |
| SVC-009 | Retired ILocalConfigService | Settings consolidated under Business ISettingsService, OP-071/072. |
| SVC-010 | SynchronizationService | BC-009–011; BR-029–042 |
| SVC-011 | DiagnosticsService | BC-012; BR-043 |
| SVC-012 | Retired ISystemConfigService | Read-only System settings are included in OP-071. |
| SVC-013 | Retired | Internal access uses IConfigOperation. Business Settings uses OP-071/072. |

| OP | Service.operation | Profile | Input → output | Validation/domain errors and observable effects / BRD source |
| --- | --- | --- | --- | --- |
| OP-001 | SVC-001.GetCurrentLocal | S | None → LocalInfo? | BR-002. Repeatable local read. Check file, schema and required configuration. No creation, Master contact or recovery side effects. |
| OP-002 | Retired | — | — | Automatic Master existence routing removed. Use OP-082 for explicit discovery in Databases. |
| OP-076 | Legacy SVC-001.GetMasters | S | None → list of DTO-041 | BR-003. Call OP-077. Return an empty list when no Masters qualify. Propagate root access errors. |
| OP-077 | Legacy SVC-014.GetMasters | S | None → list of DTO-041 | BR-003. Read matching Master folders with master.db. Sort by Id ascending. No database validation or mutation during discovery. |
| OP-003 | Legacy SVC-001.Create | S | DTO-039 → None | BR-003/004/017. Validate inputs and generate MasterId. Call OP-078, then OP-079, OP-046, prepare and install LocalDb, then OP-047. Each new Create is a new Master request. |
| OP-004 | Legacy SVC-001.Connect | S | MasterId: string, LocalDatasetKey: string → None | BR-001/003. Use the selected Master. Start at OP-079 and follow the same download, installation and acknowledgement sequence as OP-003. |
| OP-078 | Legacy SVC-014.CreateMaster | S | DTO-040 → None | BR-003/004/017. Resolve catalog entry via OP-075. Prepare from template and publish under the Master lock without overwrite. Repeating an identical identity and configuration succeeds. Reject conflicts and unusable destinations. |
| OP-079 | SVC-014.RegisterLocal | S | MasterDatasetKey (legacy MasterId): string, LocalDatasetKey: string → int64 | BR-001/003. Check Master availability and compatibility. On the redesigned path, insert once or recognize the existing registration under the [Owner lock](#one-exclusive-lock-per-owner). Return current revision for OP-046 MinimumRevision. No revision increment or snapshot publication. |
| OP-005 | SVC-002.GetAllGroups | L/R | None → array<DTO-031> | Confirmed 2026-10-01: parameterless GetAllGroups in generic IGroupService, inherited by all five group services. Return a flat list of groups including the root once, with ParentId and Order for hierarchy and sibling ordering. Used for choosing parent/destination groups. Does not save. BR-006. |
| OP-006 | SVC-002.SaveGroup | L/W | Add(GroupParam) → uuid; Update(groupId, GroupParam) → None; MoveToAnotherParent(groupId, toParentId) → None | BR-006–009: create/edit/move non-root; reject cycle/type/name violation; no root edit. |
| OP-007 | SVC-002.MergeGroups | L/W | CombineGroups(toGroupId, fromGroupId) → None | BR-007/008: equal IDs return immediately without changes; otherwise move children/elements, suffix incoming conflicts, delete source; all merge changes and sync flags commit in one transaction or all roll back. |
| OP-008 | SVC-002.DeleteGroup | L/W | DTO-003 → None | BR-007: only empty non-root, deletion tracking for sync. |
| OP-009 | SVC-002.GetTree | L/R | None → DTO-030 | Confirmed 2026-10-01: parameterless GetTree belongs to generic IGroupService for all five catalogs. Return groups (root once) and lightweight elements in separate flat collections, connected by ParentId/GroupId and ordered using Order. Common tree columns are Name, Description and IsFavorite; Order affects position, never a numeric column. Used for browsing and selecting elements while editing another entity. Selecting a correspondent returns its identity/name to the account editor and closes the chooser; selection alone does not save the account. Account trees needing the CurrencyName column use OP-062. No account classification details or template entries are returned by these tree reads. Full edit-data retrieval is declared separately through OP-063; tree payloads remain lightweight. |
| OP-010 | SVC-003.CreateElement | L/W | Add(ElementParam) → uuid | BR-008–010: correct group, nonblank unique Name; Description optional. |
| OP-011 | SVC-003.UpdateElement | L/W | Update(entityId, ElementParam) → None | BR-009/010/012: edit metadata, preserve stored account names. |
| OP-012 | SVC-003.MoveElement | L/W | MoveToAnotherGroup(entityId, toGroupId) → None | BR-006–008: same-type destination and individual uniqueness. |
| OP-013 | SVC-003.DeleteElement | L/W | DTO-003 → None | BR-011: reject while account uses it; saved report refs do not block. |
| OP-075 | Business ICurrencyCatalogService.GetById | P | id (uuid, Required) → CurrencyProfile (DTO-006, Required) | Read-only bundled catalog lookup for ROLE-001 in Setup and currency creation, including Master validation. No LocalDb required. Guid.Empty raises ArgumentException. An unknown nonempty Id raises CurrencyNotFoundException. No writes. BR-004/013/017. |
| OP-014 | Business ICurrencyCatalogService.GetAll | P | None -> array<CurrencyProfile> | Bundled offline catalog: permanent Id, Code, EnglishName and Symbol. No runtime regional enumeration. Read-only; stable IDs across devices and asset updates. |
| OP-015 | SVC-004.GetAllCurrencies | L/R | None → array<CurrencyInfo> | Confirmed operation/name 2026-10-01: return all currencies already added to the current database, including the base currency, sorted by persisted Order ascending. BR-013: local currency projections; distinct from the available system currency catalog in OP-014. Read only; no commit. Exact DTO packaging remains proposed. |
| OP-016 | SVC-004.SaveCurrency | L/W | Add(currencyId, initialRate) → uuid; Update(currencyId, CurrencyParam) → None | BR-013/014: resolve the required permanent currencyId through OP-075 and create from catalog Code/Symbol/EnglishName with Name initially Code and a fallback rate. Update only Name (trimmed length 1–6); reject duplicate ISO codes. Currency, initial rate and applicable sync flags commit together under the confirmed local action transaction rule. |
| OP-017 | SVC-004.SaveRate | L/W | AddOrUpdate(CurrencyRateParam) → uuid | BR-014/017/021: upsert by CurrencyId and Date without a caller-supplied row Id; update the matching rate or create one if absent. Positive rounded rate, base fixed 1, unique pair, initial date immutable. |
| OP-018 | SVC-004.DeleteCurrency | L/W | DTO-003 → None | BR-013: unused and non-base only; dependent rates lifecycle TQ-02. |
| OP-019 | SVC-004.GetRates | L/R | currencyId: uuid → array<CurrencyRateInfo> | Confirmed operation/scope 2026-10-01: return all rates for one currency, including its initial rate, sorted by Date descending. Currency selection is required; no date-range filter applies to this operation. BR-014: show the initial rate value but keep its sentinel date hidden in the UI. Read only; no commit. The selector is the currencyId method parameter. |
| OP-020 | SVC-004.DeleteRates | L/W | DTO-029 → None | Confirmed 2026-10-01: separate delete action removes all ordinary rates matching the currency/date range; always skip the initial rate, even when its date is included. Apply shared deletion tracking and one transaction per call; existing entry rates unchanged. Both endpoints are inclusive (FromDate <= Date <= ToDate); FromDate > ToDate throws a validation exception before changes; no commit occurs. |
| OP-022 | SVC-005.SaveAccount | L/W | Add(AccountParam) → uuid; Update(entityId, AccountParam) → None | BR-008–012: required group/currency/name; Description optional; currency immutable after first successful account save; duplicate names allowed. |
| OP-023 | SVC-005.DeleteAccount | L/W | DTO-003 → None | BR-011: reject any transaction/template reference. |
| OP-025 | SVC-005.GetDefaultName | P | Three nullable classification IDs plus CurrencyId → string; read AccountNameAddCurrency from LocalConfig; CurrencyId nullable; required/valid when saved AccountNameAddCurrency is true | BR-012 adds optional account-currency suffix, including base currency; missing slots keep separators. Blank new Name on Save and explicit Restore use this operation; no persistence/AcceptChanges. User corrected the flag source on 2026-10-08: CurrencyId is an input; AccountNameAddCurrency is read from LocalConfig, with no bool parameter. Exact currency is optional with the flag off and required/valid with it on. |
| OP-026 | SVC-006.GetTransactions | L/R | date: date → capped array<TransactionInfo> plus exceeded-limit indication (wrapper unresolved) | Updated 2026-10-02: return the latest matching transactions through the selected date, with no additional identity filter; declaration alignment pending. Shared transaction-read rules below apply. BR-016–021. |
| OP-027 | SVC-006.SaveTransaction | L/W | Add(TransactionParam) → uuid; Update(entityId, TransactionParam) → None | BR-015–021: aggregate validation, rounding, Confirmed/Draft policy from PM-006, account currency immutability. TransactionParam accepts State; Business retains Draft, Planned or Confirmed for valid balanced aggregates and forces Draft for fewer than two entries or a nonzero rounded base total; parent changes, complete entry replacement and parent sync flags commit together; no partial aggregate save. After successful commit, the client refreshes the displayed identities without refilling under the list-refresh rule below; this does not change the save response shape. |
| OP-028 | SVC-006.DeleteTransaction | L/W | DTO-003 → None | BR-019/032: remove calculation contribution, retain sync deletion evidence until eligible. Recalculate affected subsequent account cumulative amounts under PM-007 within the same database transaction; deletion and recalculation roll back together on failure. |
| OP-029 | SVC-006.DuplicateTransaction | P | transactionId: uuid → DuplicateTransactionInfo | Confirmed 2026-10-01: ITransactionService.DuplicateTransaction(id) copies the source accounts, amounts, stored rates and description, preserving entry order, and sets DateTime to now. Return a new unsaved transaction for editing; do not modify the source, persist a duplicate or call AcceptChanges. Persist only when the user chooses Save through the normal transaction-add operation, with normal validation and fresh persistent identities. BR-020. |
| OP-030 | SVC-004.GetRate (ICurrencyRateService) | P | accountId: uuid; date: date → decimal | Current code ownership aligned 2026-10-01: required account identity and device-local calendar date; latest currency rate on/before date, base currency returns 1. No stored entry mutation. BR-015. |
| OP-031 | SVC-006.GetBalancesForAllAccounts | L/R | date: date → array<AccountBalanceInfo> | Balance-read capability confirmed 2026-10-01 is retained; BRD 0.177 supersedes Accounts-screen placement. Accounts UI manages accounts only; Ledger account filtering displays the confirmed cumulative amount. Calculate each account balance on demand from Confirmed transactions through the end of the selected date; exclude Draft transactions. This is a cumulative balance, not movement within a From/To period. Read only; no AcceptChanges. Account-currency balances may use the PM-007 CumulativeAmount cache; base-currency balances remain calculated on demand. Owner confirmed as ITransactionService; date is required. Return balances for all accounts. Each account result includes both its account-currency balance (sum of entry Amount) and base-currency balance (sum of per-entry rounded BaseAmount using stored entry rates). This follows the established BaseAmount calculation; do not revalue the total using a current catalog rate. Both amounts are confirmed; exact DTO packaging remains proposed under TQ-05. BR-019. |
| OP-033 | SVC-007.SaveTemplate | L/W | Add(TemplateParam) → uuid; Update(entityId, TemplateParam) → None | BR-022: unique name/accounts, empty allowed; save visible optional Description independently of Name; preserve existing account currency immutability. Parent changes, complete entry replacement and parent sync flags commit together under the local action transaction rule. |
| OP-034 | SVC-007.ApplyTemplate | P | templateId: uuid → ApplyTemplateInfo | Confirmed 2026-10-01: ITemplateService.ApplyTemplate(templateId) returns an unsaved transaction with the template accounts, amounts and description, preserving entry order. Set DateTime to now and obtain applicable rates for that date using the established currency-rate lookup rules. User edits, then saves through the normal transaction-add operation or cancels. Applying the template does not persist a transaction, modify the template or call AcceptChanges; Cancel makes no changes. Normal entry/date/numeric validation applies on Save. Zero/single-entry or unbalanced results save as Draft; at least two valid entries and exact balance are required only for Confirmed. BR-022. |
| OP-035 | SVC-007.DeleteTemplate | L/W | DTO-003 → None | Confirmed shared deletion lifecycle: validate the target, delete the template aggregate under normal deletion/tracking rules, and commit atomically. Already-created transactions remain independent. Missing/deleted target throws under the shared rule; account currency immutability is preserved. |
| OP-036 | SVC-007.FromTransaction | P | transactionId: uuid → FromTransactionInfo | Confirmed 2026-10-01: ITemplateService.FromTransaction(transactionId) returns an unsaved template copied from a Confirmed or Draft transaction: accounts, amounts and description, preserving entry order. User chooses the template name and group, then saves through the normal template-add operation (OP-033) or cancels. Preparation does not persist a template, modify the source transaction or call AcceptChanges; Cancel makes no changes. Normal template validation applies on Save. BR-022. |
| OP-037 | SVC-008.Calculate | L/R | DTO-038 ReportRunInput → DTO-014 ReportCalculationInfo | Independent ordinary reads of current classifications and eligible history; no persistence or prior Prepare dependency. Current Reporting UI handoff defines results and errors. |
| OP-038 | Business IReportService.GetById; IReportGroupService.GetReportsTree | L/R | Report identity → ReportInfo; no input → ReportTreeInfo | Full read preserves opaque Json; tree excludes Json. Decode the full read through IReportHandlingService.ConvertToDefinition. |
| OP-039 | Business IReportService.Add/Update after IReportHandlingService.ConvertFromDefinition | L/W | ReportParam → new uuid for Add; existing identity plus ReportParam → None for Update | Editor conversion uses cleanupSelections=true. Business validates catalog inputs and stores Json unchanged in one save; no transaction spans conversion and persistence. |
| OP-040 | Business IReportService.Delete | L/W | Existing report identity → None | Delete saved definition only under ordinary catalog deletion/tracking rules; bookkeeping unchanged. |
| OP-074 | SVC-008.Prepare | L/R | ReportRunInput → ReportPreparationInfo | Independent read-only date resolution and approximate size warning; no cleanup or persistence. Current Reporting UI handoff defines the contract. |
| OP-070 | UI orchestration: ConvertFromDefinition(false), then Business IReportService.Update | L/W | Changed nullable From/To inside the existing full definition; full ReportParam → None | No SaveRunPeriod method. Skip both calls when nullable dates are unchanged. A failure is a UI save warning and does not prevent attempting Calculate with entered dates. Each Business update is atomic; no transaction spans conversion/calculation. |
| OP-041 | Retired | - | - | Use Business ISettingsService (OP-071/072). ID reserved. |
| OP-042 | Retired | - | - | Use Business ISettingsService (OP-071/072). ID reserved. |
| OP-043 | SVC-010.Synchronize | C | IProgress<SynchronizationStage>, CancellationToken -> workflow SynchronizeInfo; Master exchange DTO-019 | Capture, durable batches, Master synchronization, download, candidate preparation, installation and acknowledgement. Master deduplicates per batch. Current handoff defines failure/cancellation boundaries. |
| OP-073 | Deferred: SVC-010.LoadLastVersion | - | Contract deferred | Future reload for an existing Local; must not register or change Local identity. No implementation or UI in the current increment. |
| OP-044 | Retired: GetOutcome | - | - | OP-043 resolves outcomes using durable batches and receipts. ID reserved. |
| OP-045 | Retired: Cancel | - | - | CancellationToken controls active workflow; no separate remote operation. ID reserved. |
| OP-046 | Master.Download via IMasterAdapter | S for Setup, C for cloud sync | DTO-023 -> DTO-021 | Validate registration in master.db. Use master.db at revision zero, otherwise the latest published consistent snapshot subject to MinimumRevision. Validate/prepare candidate and rebuild cumulative amounts before activation. |
| OP-047 | Master.Acknowledge via IMasterAdapter | S for Setup, C for cloud sync | DTO-022 request -> DTO-022 response | Idempotently acknowledge InstalledRevision; update SyncRevision/SyncDateTime and publish master.db only. Preserve business revision and immutable snapshots. |
| OP-048 | Retired: Recover | - | - | Recovery is inside OP-043 using OP-046/047. ID reserved. |
| OP-049 | Retired: ReplaceExpired | — | — | Removed 2026-10-22; no inactivity-expired Local copies. |
| OP-050 | SVC-011.GetLatestSyncReport | D read | None → DTO-024 | BR-043: latest in-session attempt only; absent-report representation TQ-08. |
| OP-051 | SVC-011.CleanupLogs | D | None → DTO-018 | BR-043: apply the seven-day window locally at startup only, without network access. |
| OP-052 | SVC-011.WriteDiagnostic | D | DTO-025 → DTO-018 | BR-043: detailed local log in folder; no business mutation; sanitized fields TQ-08. |
| OP-053 | SVC-003.CombineElements | L/W | DTO-027 → None | Confirmed 2026-10-01: equal source/destination IDs return immediately without exception or changes; otherwise replace source references in all Accounts with the same-type destination Category, Correspondent or Project, then delete the source under the shared tracking/deletion rules. Preserve the other classifications and Account names. All replacements, source deletion and sync flags commit in one transaction or all roll back; other invalid-input handling remains TQ-10; Account replacement is defined separately by OP-054; Template merging is unsupported as confirmed under PM-008. |
| OP-054 | SVC-005.CombineElements | L/W | DTO-028 → None | Confirmed 2026-10-01: equal source/destination IDs return immediately without exception or changes; otherwise require equal account currencies, then replace source references in all TransactionEntries and TemplateEntries. Preserve amounts, rates and positions; mark affected parent aggregates Content. Delete the source Account after replacement using the shared deletion/tracking rules; retain the destination. Reject the fixed balancing account as source; identity and currency are immutable. Recalculate the destination account's affected cumulative amounts under PM-007; cache-only changes do not set synchronization flags. All replacements, affected parent flags, destination cumulative-amount recalculation, source deletion commit in one transaction or all roll back. Other invalid-input handling remains open. |


Confirmed transaction reads (2026-10-01): OP-026 and OP-057–OP-060 belong to ITransactionService. Each navigation read requires an inclusive end date and filters in the database before loading; no lower date boundary is selected by this navigation model. Each By operation also requires the selected element identity. For OP-057–060, validate that the selected Account, Category, Correspondent or Project exists and is not deleted; otherwise raise a validation exception for an invalid filter. An existing valid identity with no matching transactions returns an empty list. Validation and reading make no changes or commit. Classification filters match through the transaction entry's Account and its current Category, Correspondent or Project. Return each matching transaction once with all its entries in Position order, including entries that do not match the selected account/classification. The fixed 300-transaction cap and newest-first ordering apply. The selected date is a calendar date in the current device timezone: include UTC Transaction.DateTime values before the local start of the following day, converted with its applicable UTC offset. This includes the whole selected day without assuming every day is 24 hours. These navigation reads no longer take From/To; existing bulk-deletion date ranges retain their own rules. Exact DTO packaging and displayed-ID refresh contracts remain TQ-05.

| Operation | Owner/function | Mode | Input → output | Behavior |
|---|---|---|---|---|
| OP-057 | SVC-006.GetTransactionsByAccount | L/R | accountId: uuid; date: date → capped array<TransactionInfo> plus exceeded-limit indication (wrapper unresolved) | Required account Id and inclusive end date; match transactions with an entry using that account. Shared transaction-read rules apply. BR-016–021. |
| OP-058 | SVC-006.GetTransactionsByCategory | L/R | categoryId: uuid; date: date → capped array<TransactionInfo> plus exceeded-limit indication (wrapper unresolved) | Required category Id and inclusive end date; match transactions with an entry whose account has that category. Shared transaction-read rules apply. BR-016–021. |
| OP-059 | SVC-006.GetTransactionsByCorrespondent | L/R | correspondentId: uuid; date: date → capped array<TransactionInfo> plus exceeded-limit indication (wrapper unresolved) | Required correspondent Id and inclusive end date; match transactions with an entry whose account has that correspondent. Shared transaction-read rules apply. BR-016–021. |
| OP-060 | SVC-006.GetTransactionsByProject | L/R | projectId: uuid; date: date → capped array<TransactionInfo> plus exceeded-limit indication (wrapper unresolved) | Required project Id and inclusive end date; match transactions with an entry whose account has that project. Shared transaction-read rules apply. BR-016–021. |
| OP-061 | SVC-006.GetBalanceForAccount | L/R | accountId: uuid; date: date → AccountBalanceInfo | Confirmed 2026-10-01: ITransactionService.GetBalanceForAccount(accountId, date). Both inputs required. Calculate the selected account cumulative balance from Confirmed transactions through the end of the selected date, using the same calculation as OP-031. Read only; no AcceptChanges. Account-currency balances may use the PM-007 CumulativeAmount cache; base-currency balances remain calculated on demand. Return both account-currency and base-currency balances, calculated as in OP-031. Both amounts are confirmed. An unknown accountId throws an exception (confirmed 2026-10-01); do not return a zero balance for a nonexistent account. Exact DTO packaging remains proposed under TQ-05; exception type/transport mapping remains TQ-10. BR-019. |
| OP-062 | SVC-002.GetAccountsTree (IAccountGroupService) | L/R | None → DTO-034 | Confirmed 2026-10-01: account-specific tree read adds CurrencyName to the common Name, Description and IsFavorite columns. No other data columns; Order controls placement indirectly. Inherited GetTree remains available with the common lightweight projection. This read does not save changes. |
| OP-063 | Entity service GetById via IReadEntityService<TInfo> | L/R | id: uuid → service-specific Info record | Current code contract 2026-10-01: read a detached record for an existing-entity edit dialog. Applies to all five group services, Category/Correspondent/Project, Account, Template, Transaction and Currency. Exact service/result mapping is below. Does not save; mutation remains separate. Implementations are incomplete. Confirmed: an unknown or deleted id throws a not-found exception; never return null, an empty record or a deleted entity. Applies to every service using this GetById contract. Exact exception class/error mapping remains TQ-07. |
| OP-064 | SVC-006.DeleteTransactions (ITransactionService) | L/W | fromDate: date; toDate: date → None (Task) | Confirmed range-only bulk deletion; no identity filter. Uses the shared filtered-deletion rules below. The C# declaration now uses DeleteTransactions(fromDate, toDate); the ID-list deletion declaration is removed. BR-019/032; FR-005. |
| OP-065 | Retired | — | — | Public Business configuration reading removed. IConfigOperation remains internal; Business owns Settings through OP-071/072. ID reserved and not reused. |
| OP-066 | SVC-006.DeleteTransactionsByAccount | L/W | accountId: uuid; fromDate: date; toDate: date → None (Task) | Same matching rule as OP-057: at least one entry belongs to the selected account. Deletes complete matching transactions. Shared filtered-deletion rules apply. |
| OP-067 | SVC-006.DeleteTransactionsByCategory | L/W | categoryId: uuid; fromDate: date; toDate: date → None (Task) | Same matching rule as OP-058: at least one entry account currently has the selected category. Deletes complete matching transactions. Shared filtered-deletion rules apply. |
| OP-068 | SVC-006.DeleteTransactionsByCorrespondent | L/W | correspondentId: uuid; fromDate: date; toDate: date → None (Task) | Same matching rule as OP-059: at least one entry account currently has the selected correspondent. Deletes complete matching transactions. Shared filtered-deletion rules apply. |
| OP-069 | SVC-006.DeleteTransactionsByProject | L/W | projectId: uuid; fromDate: date; toDate: date → None (Task) | Same matching rule as OP-060: at least one entry account currently has the selected project. Deletes complete matching transactions. Shared filtered-deletion rules apply. |

Confirmed filtered transaction deletion (2026-10-01): OP-064/066–069 provide the same five variants as transaction reads: date range alone, or date range plus one Account, Category, Correspondent or Project identity. Both dates are required. Include both selected device-local days in full using the existing UTC-boundary conversion; fromDate > toDate raises a validation exception before deletion. Each By variant requires its corresponding identity. An unknown or deleted Account, Category, Correspondent or Project identity is an invalid filter and raises a validation exception before deletion, without any changes or commit. A valid existing filter identity with no matching transactions remains a successful no-op. No combined multi-classification filter or explicit transaction-ID list is introduced. Method names above follow the read naming pattern.

Evaluate the filter against the database before loading matching aggregates. Delete each matching Draft or Confirmed transaction once, including all its entries, even when only one entry matched. Empty Draft transactions can match the date-only variant but cannot match an entry-based variant. No matches is a successful no-op without a commit. All matched aggregates, applicable synchronization flags/deletion evidence and affected cumulative-amount recalculations under PM-007 commit together in one SQLite transaction and one AcceptChanges; a database failure rolls back the entire operation and raises a critical exception. The operation never returns partial success. Normal Business access/editing gates apply. Concrete exception mapping remains TQ-07; local write failures are not automatically retried; a user retry is explicit under TQ-02.

Confirmed GetById missing-record rule (2026-10-01): OP-063 throws a not-found exception for both unknown and deleted identities across all entity services. This read-only outcome does not change data or call AcceptChanges. It does not define missing-ID behavior for mutation or bulk-delete operations.

Confirmed single-entity mutation missing-record rule (2026-10-01): Business Update and single-record Delete operations targeting an unknown or already-deleted identity throw a not-found exception. Validate the target before applying changes; no persistent changes, synchronization-flag changes or AcceptChanges occur on this failure. Applies to group, classification, account, currency, transaction and template entity updates/deletes. This does not change currency/date upsert or filtered range/bulk deletion, whose own validation and no-match rules apply. Concrete exception class/mapping remains TQ-07.

Confirmed Business save-reference validation (2026-10-01): Add/Update validates supplied foreign-key identities before saving. A supplied reference to an unknown or deleted entity raises a validation exception and saves nothing, including no partial aggregate or synchronization-flag changes. This includes group/parent selection, account currency/classification selections and transaction/template entry accounts. Optional references may remain null where the contract permits; a supplied non-null identity must resolve to an existing, non-deleted entity. Required references remain required. The target identity of Update itself follows the separate not-found rule. Draft transactions do not bypass entry-reference validation.

Confirmed common Business CRUD lifecycle (2026-10-01): use the same create, update and delete rules for all applicable entities, including Transactions and Templates. Shared identity/reference validation, synchronization tracking, atomic commit/rollback, failure reporting and no-automatic-retry rules apply. Entity-specific invariants already defined elsewhere remain binding; no separate template lifecycle policy is required.

Transaction and Template are aggregates. Their editor Update preserves the parent identity and updates its editable properties normally, but deletes the previous entry collection and creates the entire submitted collection from scratch, with new entry identities and positions assigned from list order. Do not match or patch individual entries by identity. Parent changes, entry replacement and parent tracking flags form one transaction and one AcceptChanges; failure preserves the complete prior aggregate. An empty submitted collection replaces the old collection with an empty one subject to the existing parent-state rules. Entry rows have no independent synchronization tracking. The separately defined account-merge reference replacement remains its own operation, not an editor Update.

### Current C# contract mapping (2026-10-01)

This is dated contract evidence, not verification of current code. New UI-required extensions are proposed separately; no declarations/implementations have been changed or freshly validated in this revision.

The following mapping lists the current C# input and output contracts. Business rules and stable requirement IDs are unchanged.

- Base interfaces reside in `backend/Business.Contracts/Base/Services`. `IUpdateEntityService<in T>` replaces `IEntityService` and declares Add, Update and Delete. `IReadEntityService<T>` separately declares `Task<T> GetById(Guid id)`; T is invariant because Task<T> is invariant. Concrete service interfaces compose read, update and catalog capabilities. IGroupService and IElementService retain only their two entity-type parameters; no DTO parameter is propagated through them.
- Generic GroupService supplies the GroupInfo read stub; generic ElementService supplies the ElementInfo read stub; AccountService supplies the AccountInfo read stub. There is no implementation of entity editing merely because its DTO and interface compile.
- DTOs and parameter objects are POCO records, initialized through properties. Collection properties retain stable get-only List instances. Service DTO folders/namespaces use plural names: Accounts, Currencies, Trees, Templates, Transactions, LocalConfigs and SystemConfigs. Shared parameter interfaces reside in Base/Params.
- Selection and editing are separate reads. TreeInfo holds Groups and lightweight Elements; AccountTreeInfo holds Groups and AccountElementInfo rows. AccountElementInfo extends ElementInfo with CurrencyId and CurrencyName. AccountInfo is an independent edit record, not a subclass of AccountElementInfo. Its duplicated display fields intentionally keep the edit contract independent from the tree projection.

| Service(s) using OP-063 | Read record | Edit-dialog content |
|---|---|---|
| All five group services | GroupInfo | Id, ParentId, ParentName, Name, Description, Order, IsFavorite, IsRoot |
| Category, Correspondent, Project | ElementInfo | Id, GroupId, GroupName, Name, Description, Order, IsFavorite |
| Account | AccountInfo | Id, GroupId/GroupName, Name, Description, Order, IsFavorite, CurrencyId/CurrencyName and nullable CategoryId/CategoryName, CorrespondentId/CorrespondentName, ProjectId/ProjectName |
| Template | TemplateInfo | Id, GroupId/GroupName, Name, Description, Order, IsFavorite and the complete ordered TemplateEntryInfo list |
| Transaction | TransactionInfo | Id, UTC DateTime, State, Description and the complete ordered TransactionEntryInfo list |
| Currency | CurrencyInfo | Id, Code, Name, EnglishName, Symbol, Order, IsFavorite |

Confirmed capped transaction reads (2026-10-02): OP-026/057–060 apply the selected inclusive end date and applicable account/classification filter first, then select at most the maximum number of distinct transactions defined by a fixed application constant. This limit is not a Local or System configuration setting and is not user-editable. Return the latest matching transactions ordered by Transaction.DateTime descending with Transaction.Id as a deterministic tie-breaker. Implementation choice (2026-10-03): equal timestamps use Transaction.Id descending, comparing the parameterless Guid.ToByteArray() bytes lexicographically as unsigned bytes. This makes list ordering the reverse of cumulative transaction ordering. Count transactions rather than joined entries, and return each selected transaction's complete entry list in stored Position order. If the number of matching transactions exceeds the cap, provide an exceeded-limit indication so the UI displays a warning. Exactly the cap is not overflow. No offset/page-number paging is introduced. Confirmed initial constant value (2026-10-02): 300 transactions. This is the initial application limit; the requesting user may revise the constant after checking performance. Such a later change is a development change, not a runtime setting or automatic adjustment. With the initial value, 300 or fewer matches do not exceed the limit; more than 300 matches return the latest 300 and an exceeded-limit indication. The implemented response wrapper is TransactionListInfo with Transactions and LimitExceeded; the query reads at most 301 complete aggregates and returns at most 300. No configuration field or settings UI is required for the cap.

After save, retain the selected end date, active filter and displayed identities under the no-refill refresh rule below; a fresh navigation query may select a different set. CumulativeAmount values still include the complete applicable account history, including entries outside the displayed filter or hidden by the cap. This display limit does not limit cumulative maintenance, account balance calculations, reporting or existing filtered bulk-deletion scope; deletion still uses its separately defined whole-filter contract.

Proposed efficient overflow detection: request at most limit + 1 distinct matching transactions in the selected order, return at most limit, and derive the overflow indicator from the extra match. No exact total-count requirement is introduced. Limit application must precede loading complete entry collections and must not truncate a transaction's entries. Exact query implementation and DTO names remain proposals, not implemented behavior.

Confirmed selected-date navigation (2026-10-02): the user chooses an inclusive end date and the app loads the latest up to 300 matching transactions through that date. Today selects the current device-local date; +/- week, month, quarter and year buttons move the selected date by the chosen interval. Selecting a date or pressing a navigation button performs a fresh local database read with complete transaction DTOs; do not compute or download a client-list delta. Each fresh navigation read may fill the list up to the cap again. This replaces the earlier calendar-period and chosen-start preset proposal for this list. Exact month/quarter/year shift behavior at month ends and leap days remains unresolved. BRD alignment remains outstanding in its own controlled requirements turn.

Confirmed transaction-list refresh after editing (2026-10-02): after successful save and atomic cumulative maintenance, refresh complete TransactionInfo/TransactionEntryInfo data for the identities already displayed, including updated CumulativeAmount values. Retain the selected end date and active account/classification filter. Remove a displayed transaction that no longer matches and show a warning when the edited transaction falls outside the current selection; do not fetch replacement transactions. Thus, if one of 300 displayed transactions leaves, retain 299. Reorder retained rows under the current list order when their timestamps change; do not evict an otherwise matching retained row merely because a fresh top-300 query might rank a different identity ahead of it. Navigation starts a fresh capped query and can fill available places again. Refresh reads committed values and does not trigger cumulative recalculation. It uses complete fresh DTOs, not a specialized delta response. The implemented service method is RefreshTransactions(TransactionRefreshParam): Date, up to 300 TransactionIds and at most one optional AccountId/CategoryId/CorrespondentId/ProjectId filter. TransactionRefreshInfo returns fresh complete Transactions and RemovedTransactionIds. It queries only those identities and never refills. Database cumulative maintenance still covers all affected later account entries, including undisplayed ones. Add/Update response shapes remain unchanged; exact post-edit overflow-indicator behavior remains unresolved. This supersedes the earlier instruction to re-run the full capped filter and refill after editing.

TemplateEntryInfo supplies AccountId, AccountName, CurrencyId, CurrencyName and Amount. TransactionEntryInfo also supplies Rate and CumulativeAmount. Confirmed 2026-10-02: expose CumulativeAmount as a non-nullable decimal in account-currency units in persisted transaction-entry read results, mapped from PM-007; do not expose the scaled database integer. This covers TransactionInfo entries returned by transaction reads and GetById. It is calculated output only and is absent from TransactionEntryParam and other save inputs. Template entries and aggregate AccountBalanceInfo do not acquire a per-entry cumulative field. DuplicateTransactionInfo already reuses TransactionEntryInfo, so its declaration also contains the field; an unsaved duplicate has no authoritative persisted cumulative balance and must not present the source balance as its own. Implementation choice (2026-10-03): unsaved duplicates return CumulativeAmount = 0; the value becomes authoritative only after persistence and recalculation. Reference names are display values; mutation parameter records carry identities and editable values, not commands to rename referenced entities. GetById uses the original identity; DuplicateTransaction and FromTransaction instead prepare unsaved copies. The recorded 2026-10-01 GetDefaultName used three nullable classification IDs/string output. CurrencyId input is retained; the later 2026-10-08 correction moves AccountNameAddCurrency to LocalConfig instead of a bool argument. CurrencyId may be null when AccountNameAddCurrency is false; a valid currency is required when true. It still does not persist changes. Currency-rate editing continues to use currency/date upsert and has no independent GetById contract. Configuration singletons retain parameterless GetConfiguration rather than entity-ID reads.

LocalConfigurationInfo and SaveLocalConfiguration contain AccountNameOrder, AccountNameSeparator, AccountNameAddCurrency, ConflictPriority and SyncTrigger. SystemConfigurationInfo contains read-only BaseCurrencyId, AmountPrecision and RatePrecision. No SaveSystemConfiguration or balancing selection. Dataset keys, identities and revisions are not editable Settings inputs. Local settings never synchronize.

Verification snapshot: the whole solution builds with zero warnings/errors and 1,220 Local tests pass after the folder/record refactoring. These tests cover existing behavior; GetById and tree reads remain NotImplementedException stubs, so this is not evidence of completed read behavior. XML-comment cleanup remains deferred at the user's request. Device timezone comes from local execution; GetById throws a not-found exception for unknown/deleted identities; exact exception class/error mapping remains TQ-07; no rule is inferred from the absence of code.

Operation continuity (2026-10-01): OP-021 (GetAccounts) and OP-032 (GetTemplates) are retired, with their read capability consolidated into OP-009. Their IDs remain reserved and must not be reused. Broad historical operation ranges refer only to active operations; account/template tree references resolve to OP-009, with the account currency-column variant OP-062. Full editor reads are declared separately through OP-063 and do not restore the retired list operations. OP-024 (PreviewRestoredName) is also retired and reserved; its capability is consolidated into OP-025 (GetDefaultName) in IAccountService.

Read-only System configuration operation (initialization belongs to dataset creation):

| OP | Service.operation | Profile | Input → output (proposed) | Contract |
| --- | --- | --- | --- | --- |
| OP-055 | Retired | - | - | Use Business ISettingsService (OP-071/072). ID reserved. |
| OP-056 | Retired: SVC-012.SaveConfiguration | - | - | SystemConfig has no Local-editable fields. ID reserved. |

## Validation and Error Contracts

Names below describe domain outcomes, not approved machine codes or HTTP statuses. Payload shape/transport mappings remain TQ-07. Business rules follow the prior approved BRD baseline plus explicit accepted corrections recorded in current BRD; remaining mechanics are proposed. No validation failure may be presented as successful saving/synchronization.

| Contract/error | Applies to | Trigger/rule | Observable result | Source/status |
| --- | --- | --- | --- | --- |
| Required value absent | OP-003/004/078/079/006/010–012/022/027/033/039 | Missing required input, empty identity, blank required name or missing account/group | Reject operation before mutation | BR-003/008/009/016/022/028 |
| Hierarchy invalid | OP-006/007/008/012 | Root mutation/source, descendant merge, move cycle, wrong type, nonempty deletion | Reject; do not alter hierarchy | BR-006/007 |
| Name conflict | OP-006/007/010–012/033 | Individual forbidden collision or bulk collision | Reject individual; repeatedly append `_1` to incoming bulk names | BR-008 |
| Protected reference | OP-013/018/023 | Classification/account/currency still used; base currency | Reject deletion | BR-011/013 |
| Account currency immutable | OP-022/043 | Attempt to change currency after first successful account save | Reject local change; sync must preserve chosen currency | BR-011/030 |
| Invalid numeric value | OP-016/017/022/027/033/037 | Nonpositive rounded rate or supported range exceeded | Error and existing data unchanged; no silent clipping | BR-017/018 |
| Invalid transaction | OP-027 | Missing/unknown entry account, invalid date/rate or invalid numeric value | Reject without changes in either state. Fewer than two valid entries or imbalance instead saves as Draft for both new and existing transactions. | BR-016–021 |
| Empty report selection | OP-037 | Any dimension has no selected elements/unassigned | Empty result with warning, not unrestricted | BR-023 |
| Missing report reference | OP-037/038 | Saved identity absent from actual tree | Ignore without rewriting definition; returning identity reactivates choice | BR-025 |
| Invalid saved report JSON | OP-037/038 and report definition loading | Saved JSON cannot be read as a valid definition | Show error; preserve stored JSON; never substitute empty/default settings | BR-028; confirmed 2026-10-08 |
| Report calculation failure after period save | OP-070 followed by OP-037 | Date save succeeded; subsequent calculation fails | Keep saved dates, show error and return to report list; no successful results popup | BR-028; confirmed 2026-10-08 |
| Report CSV export failure | UI export of OP-037 results | Saving the generated table to the chosen file fails | Keep results popup and generated rows, show error, allow explicit save retry | BR-028; confirmed 2026-10-08 |
| Cloud authorization failure | Master operations | Credentials or Owner scope rejected | Deny access without disclosing another Owner's data. Preserve the Local and pending changes. Authentication failure alone never breaks a link. | BR-005 |
| Interrupted Setup | UC-002-05/06, OP-079/083/046/047 | Failure or cancellation before or after installation | Before installation keep the standalone Local intact or retry Attach with a fresh key if no match exists. After installation reuse the linked Local even if acknowledgement was lost. | BR-002/005/038–041 |
| Incompatible schema | OP-001/079 | IncompatibleSchemaException with ExpectedVersion and ActualVersion | Preserve data. Block startup for incompatible LocalDb. For an incompatible selected Master, request an application update and return to the list. | BR-002/003 |
| Setup access failure | OP-001/076/077 | File lock, permission failure or inaccessible storage root | Offer Retry / Exit. Do not treat inaccessible data as missing or corrupt. | BR-002/003 |
| Waiting for master | OP-043 | Another call holds the same Owner lock, even for a different Master | Waiting message, no editing, cancellable unlimited healthy wait | BR-034/036 |
| Communication inactivity | OP-043–049 | No response/data for 30 seconds, healthy queue waiting excluded | Stop attempt; pre/post-publication state decides recovery | BR-036/038 |
| Conflict cannot be validly repaired | OP-043 | Existing policies cannot yield valid data | Explain issue/remedy; diagnostic log; preserve publication/recovery boundaries | BR-030/038 |
| Interrupted synchronization | OP-001/043 | Lost response or incomplete transfer | Open the last usable Local. Resubmit retained batches at the next ordinary synchronization. | BR-039 |
| Inactive registration | OP-043 | More than 90 elapsed days since the last successful synchronization activity, or registration if never acknowledged | At exactly 90 days the registration is valid. Remove expired registrations before applying batches. Reject an expired caller and complete cleanup. On definitive removal detach the Local and preserve its data and edits. | BR-041/042 |

## Security and Authorization

All operations use ROLE-001 as business principal; application-triggered operations act for that owner, not an invented administrator role. ROLE-002 has no API rights.

| Protected operations | Roles | Ownership/scope | Source | Enforcement decisions |
| --- | --- | --- | --- | --- |
| OP-001/075/080/081 | ROLE-001 | Local startup, currency selection, creation and switching | BR-001/002/004/017 | No cloud sign-in required. |
| OP-082/083/086 | ROLE-001 | List, publish or delete only for the authenticated Owner | BR-001/005 | A supplied Master key alone never authorizes access. |
| OP-079/085 | ROLE-001 | Register against an Active Master or remove the former registration under its original Owner | BR-001/005/041 | Verify ownership before accessing Master data. |
| OP-084 | ROLE-001 | Disconnect the selected Local with confirmation | BR-005 | Offline completion is independent of the best-effort OP-085 notification. |
| OP-005–040, OP-064–069 | ROLE-001 | Current local dataset; no app-opening authentication; business access gates apply | BR-002/034/039 | Gate enforcement/transaction integrity TQ-02/TQ-04 |
| OP-071/072 | ROLE-001 | Own Local settings and read-only System settings | BR-005 | Available between synchronization attempts |
| OP-043/046/047 | ROLE-001 | Validate the authenticated Owner, Master and registration. Acknowledge only the installed revision. | BR-005/038–041 | A Created Master restricts initial Download and activation to its originator. See the [lifecycle rules](#create-local-publish-and-activate). |
| OP-050–052 | ROLE-001/application for owner | Session diagnostics/log folder; no remote log-sharing API | BR-043 | Secret redaction/file permissions TQ-08 |
| OP-070 | ROLE-001 | Existing report in current local dataset; ordinary access and editing rules | BR-002/026/028/039 | Current Reporting handoff: atomic Business update, best-effort UI persistence and explicit failures |
| OP-074 | ROLE-001 | Existing report in current local dataset; same Local access rules as OP-037; no mutation | BR-002/026/028/039 | DTO-037/038 and current handoff: ordinary independent reads, no writes, UI-only guard |

**Future remote authentication scope.** The following requirements do not apply to local folder Setup.

BR-005 and the cloud authentication section above govern remote access. No DEHB password, password hash, fixed-lifetime synchronization token or per-copy credential file is required. Protect the provider token cache under the current Windows user, outside databases and settings JSON. Do not copy tokens to synchronization payloads or logs.

Read the configured Master URL at startup. Changes require restart. Require HTTPS except for localhost development. Missing or invalid configuration blocks remote access only. Never forward a cached token to a changed address. Require sign-in again and validate the trusted destination, original Owner and MasterDatasetKey before resuming the existing Local. Preserve the Local database, registration and pending changes on failure. Distinguish cancellation and network errors from rejected authorization.

#### Current pre-production initialization scope — confirmed 2026-10-08

The application is not in production. For these pre-release schema changes, including ReportGroup and new report/catalog fields, update the initial schema script and initial seed data and create databases from scratch. Do not implement a legacy-report conversion, assign groups to old development reports, or backfill their favorites/order. Include the sixth root and required fields/defaults directly in fresh initialization; optional sample data must follow the same schema. This documents the implementation approach and does not delete or recreate any database during requirements work. Previously agreed compatibility and migration rules remain requirements for later supported released schemas; the current change has no production upgrade path to support.

## Data and Integration Requirements

1. **Ownership:** one dataset owner; complete local business copy. Administration/credential registry is not a business snapshot. System configuration travels with business state; preserve Local settings across replacement.
2. **Identifiers:** use the confirmed shared GUID business-entity identity contract, including stable report references. Configuration identities follow PM-011/012: SystemConfig.Id is generated on Master and shared through merges; LocalConfig.Id is generated and retained on Local without merging. Remaining registration/operation identity choices retain their stated decision status; this decision does not replace integer snapshot Versions with GUIDs.
3. **Lifecycle/deletion:** apply the confirmed shared tracking and snapshot acknowledgement contracts. Full snapshots must not leak admin metadata or resurrect accepted deletion markers as live local rows. TQ-04 specifies safe preparation/installation.
4. **Master publication:** implemented inproc: serialize per Master; commit each batch with receipt and CurrentRevision; create standalone backup; UploadSnapshot before UploadMaster. Main database defines published revision; ignore unpublished higher snapshots. Acknowledge publishes only master.db. Azure integration deferred to next iteration.
5. **Transfer:** pin selected immutable version for a consistent download; safe local activation before receipt. Restart partial transfer. Keep prior outgoing data while outcome unresolved. OP-073 and its explicit discard flow are deferred. Confirm installed snapshot version, not merely latest master known. State machine and file switching TQ-04.
6. **Recovery:** resolve prior SyncKey before duplicate upload or disposal; recover latest master; repeat lost receipt safely. No explicit discard flow is included in the current increment. Inactivity never overrides preservation or recovery.
7. **Cleanup:** the in-process baseline retains persistent snapshots. The cloud target applies BR-032/041/045 and UC-009-06. Temporary working/download directories follow confirmed cleanup lifecycle. Retain registrations after failed or cancelled initial Download as specified in Setup.
8. **Catalog:** bundled Assets/currencies.json supplies permanent Id, Code, Symbol and EnglishName. Generated once from development RegionInfo; no runtime enumeration. Updates preserve IDs. Currency creation uses catalog identity; platform data does not rewrite saved metadata.
9. **Schema compatibility.** The current fixed-schema release rejects unsupported versions without mutation. The following migration notes concern future releases and do not activate automatic migration in Setup.

**Migration — confirmed 2026-10-08:** store a database schema version and check compatibility before normal database use or accepting/activating a downloaded copy. If the database is newer than this application supports, show Please update the application, block use of that database and leave it unchanged. For an older database, automatically execute a provided supported migration when available; apply the migration completely or roll it back. If no supported migration exists, explain the incompatibility, block use and leave the database unchanged. Never activate an incompatible downloaded copy. These checks do not replace existence-only local setup mode selection. The schema version is an increasing integer, separate from the application version, changed only when database compatibility changes. Persist the new schema version in the same transaction as the migration; rollback restores the old version as well. Schema-only migrations preserve existing unsynchronized changes and their modification flags and do not mark every record as user-modified. In version one, Local and Master schema versions must match before exchanging business changes. On mismatch, stop synchronization, preserve unsynchronized work and explain which side needs updating; do not automatically downgrade either database. Only the Master service migrates the Master database; a Local application never directly upgrades it. Store the application schema version in SQLite PRAGMA user_version, the application-managed integer in the database header; no extra version table is required. SQLite does not run application migrations automatically. Treat version 0 in an existing database as unrecognized unless an explicit migration supports its known structure; never merely stamp it as current. Create a new database's current structure and set its user_version together before making it available for use. The first released database structure is schema version 1. When an upgrade spans multiple versions, apply the required migrations sequentially within one transaction for the full chain; any step failure rolls back the entire upgrade, including its version changes. On migration failure, show the source/target schema versions and a short error, log technical details subject to the existing sensitive-data exclusions, and do not retry automatically. Check and migrate an existing Local database at application startup before opening Ledger or initiating automatic synchronization. Master migrations and synchronization use the same per-dataset exclusive lock, preventing concurrent modification of that dataset. Migrate Master using a separate candidate copy; make the candidate active only after success, leaving the current Master copy unchanged on migration failure. After a Master service update, migrate each dataset on its first access before processing synchronization. A successful Master migration publishes a new snapshot version; existing published snapshots remain unchanged. Migration alone is not successful synchronization, does not renew Local expiry and preserves pending batches. Concrete supported migration mappings, publication primitives and coordination with pending batches remain TQ-06. Reference: [SQLite user_version](https://www.sqlite.org/pragma.html#pragma_user_version).

Confirmed migration scenario: after Local1 and Master have migrated, a Local2 may still contain an older schema and unsynchronized business changes. Update the Local2 application, migrate its own existing database at startup while preserving those changes and flags, then synchronize once schema versions match. Do not replace Local2 with a fresh Master copy before merging its pending changes. Local1 migrates only its own database; the updated Master service owns the Master migration. Preserve pending batches for ordinary synchronization.
10. **Precision:** SQLite mapping must preserve approved decimal semantics, including exact rounded zero test. Use confirmed int64 scale 10,000 for persisted Amount/Rate; apply the confirmed decimal calculation bounds and reject overflow without mutation; binary floating approximation is not permitted to relax BR-018. No fixed performance limits inferred from SQLite choice.
11. **Report JSON:** evaluate persisted selection as-is against current tree. Explicit overrides survive moves, redundant state and missing IDs. Minimize only on explicit selection save. Report deletion deletes definition only; sync treats saved definition as business item.
12. **Integration scope:** current increment is inproc. Azure deferred to next iteration; host/UI integration pending. No bank import, AWS, browser/Apple work, multi-user administration or cloud backup implementation.

## Performance, Reliability, and Observability

| Requirement | Technical contract | Measurement context | Status/blocker |
| --- | --- | --- | --- |
| NFR-001 | Local OP-005–040 and standalone Setup work offline. Manual network actions may use any connection. Automatic network actions start on Wi-Fi. | Android/Windows; usable installed copy | Behavior confirmed; local boundary/adapters proposed |
| NFR-002 | Exact-zero active totals, protected identities/references/locks, owner checks | Save, merge and sync paths with aggregate validation | Rule confirmed; precision/auth/atomicity TQ-01–04 |
| NFR-003 | 30-second inactivity timer reset by response/data/progress; healthy queue no timeout | Start/end event and progress transport must be defined | TQ-04; no arbitrary overall deadline |
| NFR-004 | Retain pending batches and allow offline work between attempts | Lost response, interrupted download, missed acknowledgement and retry with new edits | BR-038 through BR-041. Verify single application per batch and installed revision. |
| NFR-005 | Latest report only until closure; apply the seven-day log window at startup only | New attempt overwrites report; log cleanup age boundary | Behavior confirmed; cleanup schedule and clock TQ-08 |
| SC-001 | Exercise UC-001/002 with creation/retry/open/reinstall/initial content | Detailed UC rows map approved BC acceptance criteria | Verification pending; contracts proposed |
| SC-002 | Exercise hierarchy/locking/rates/draft/active arithmetic cases | Include rounding, zero rate, duplicate account and overflow cases | Decimal/storage bounds and overflow rejection confirmed; exercise boundary failures |
| SC-003 | Exercise templates and report inheritance/current-data behavior | Empty/single-entry template; moved/missing/reappearing IDs; deletion of definition only | Serialization/editor mapping TQ-05 |
| SC-004 | Exercise concurrent-device conflicts, cancellation, lost responses and long offline intervals | Distinguish before publication, after publication, after installation/before receipt | Fault verification later; protocol TQ-04 |

No arbitrary latency/throughput/storage-capacity target is added. Diagnostic reports count received changes, not uploads or all rows in a replacement file. Confirmed report behavior (2026-09-28): show "Currency reordering" once per synchronization report if any currency receives a changed Order during synchronization. Do not count or emit one message per renumbered currency; omit the message when no received currency Order changed. Upload-only activity is not reported as received changes. Future only: a message such as "Reordering elements in group {name of group}", once per affected group when any of its elements receives a changed Order. Group-reordering messages are deferred and are not required in the current release; this deferral does not defer group/element ordering synchronization itself. Count derivation TQ-08 must retain that distinction.

## Assumptions and Open Technical Questions

For the redesigned Setup, the [architecture decision register](#operation-inventory-and-architecture-decisions) records the confirmed Local layout, display name, fresh initialization, replacement key and deletion record (TQ-18 through TQ-21). See [Master administration](#master-administration-database-and-contract-boundary) for the agreed Azure SQL registry, management boundary and hosting decision (TQ-22 through TQ-24).

These questions identify concrete draft contract gaps. They do not reopen settled BRD decisions. All proposals remain inactive until accepted in an exact TRD version. Owner: requesting user with technical design input.

| ID | Item / type | Affected contracts | Approval/handoff impact |
| --- | --- | --- | --- |
| TQ-01 | Partly resolved: display follows AmountPrecision/RatePrecision and SQLite Amount/Rate storage is int64 scaled by 10,000. Resolved: decimal calculation bounds, checked scaled-int64 storage conversion and rejection of overflow without mutation; no extra arbitrary amount cap. Open: Unicode definition of one separator. Account-name format is derived from the two stored settings in PM-012. BaseAmount derivation is confirmed in PM-007; initial-rate date and derived IsInitial are confirmed in PM-004. | PM-003–009/012; DTO-006–011/014/015; OP-016–037 | Only separator character-count semantics remain open in this item; numeric limits and failure policy are settled. BRD scale/rounding rules remain binding. |
| TQ-02 | Partly resolved: shared sync fields, entity revisions, configuration singleton identities and single-application local editing scope confirmed above; no local expected-revision token is required. Confirmed: separate UI actions call separate API operations, each persisting entity changes together with applicable sync flags; all rows affected by one reorder commit in one transaction or all roll back. Open: remaining identifier role/name alignment; local mutation deduplication is not promised: Add/Update/Delete failures are shown to the user and never automatically retried; user retries are explicit. Group, classification and account merges commit all dependent changes, source deletion and flags in one transaction; their multi-row boundary is confirmed. Each current state-changing local API action uses one AcceptChanges commit for its entire result; aggregate replacement and deletion boundaries are confirmed, including all affected rows and flags. | PM-001–012; L/W operations | Blocks schemas and mutation safety; never substitutes timestamps for sync outcomes. |
| TQ-03 | Partially resolved under BR-005 — External ID Email OTP, no DEHB synchronization token, no independent device authentication. Open items include trusted destination binding, MSAL tenant profile verification, refresh behavior, PM-011/012 migration and per-operation enforcement. | Future Azure Setup, PM-011–PM-013, DTO-019/021–023, OP-043/046/047 | No change to local Setup. |
| TQ-04 | Established inproc: typed SyncContainer, immutable batches, receipts/deduplication, per-batch transactions/revisions, stream download, snapshot-before-main publication, acknowledgement and temporary cleanup. Azure deferred to next iteration; host/UI and snapshot retention cleanup pending. Remote Setup and Administration hosting remain open. Retain registrations after failed or cancelled initial Download as specified in Setup. | PM-014-016; DTO-019/021-023; OP-003/004/043/046/047/076–079 | Inproc contracts established; full-product readiness not asserted. |
| TQ-05 | Tree contracts are settled as OP-005/009/062 and DTO-030–034. Separate editor reads are now declared through OP-063 and the code contract mapping below; implementations remain stubs.  Timezone source is resolved: local Business/Reporting use the device timezone; remote synchronization uses UTC, with no timezone parameter required. Configuration settings read/write fields are recorded in DTO-015/035; Business internal reads use IConfigOperation; Business owns OP-071/072 after Setup. Proposal/open: type-specific DTO/service selection for derived group/element models (no Kind enum), final DTO read/write split, exact exceeded-limit response shape, equal-timestamp ID tie-break comparison/direction and selected-date month-end/leap-day shifts, displayed-ID refresh input/output and operation assignment, post-edit overflow-indicator behavior, report technical proposals in TQ-17. | DTO-001–015/026; OP-005–042 | Blocks exposed shapes/editor contracts; saved JSON preservation rules unchanged. |
| TQ-06 | Future migration scope only. Confirmed: persist/check schema version before database use or downloaded-copy activation; unsupported newer database blocks with update message and no mutation; older database uses an available supported automatic migration, completely applied or rolled back; missing migration blocks unchanged. Confirmed: increasing integer version independent of application version, version change atomic with migration, and preservation of pending data/flags without blanket modification marking. Confirmed: matching Local/Master schemas before exchanging business changes, mismatch stops sync while preserving pending work and explaining the required update, no automatic downgrades, Master migrations owned solely by Master service. Confirmed: SQLite user_version storage, existing version 0 requires an explicit known-structure migration, and new databases establish current structure/version together before use. Confirmed: initial released schema version 1, sequential multi-version migration chain in one transaction with full rollback on failure, and source/target error reporting with diagnostic logging and no automatic retry. Confirmed: Local migration at startup before Ledger/automatic synchronization, shared per-dataset exclusive lock for Master migrations/synchronization, and candidate-copy Master migration with activation only after success. Confirmed: Master migration on first dataset access after service update, new snapshot publication without rewriting existing snapshots, and no sync-success/expiry-renewal/recovery-clear effect from migration alone. Current pre-production schema changes use revised initial scripts/data and fresh databases; no legacy-development migration mapping is required. Future supported-version migration mappings, publication primitives and already-pending synchronization recovery coordination remain open. | All PMs; snapshot operations | Blocks safe compatible local installation; no implementation schema inferred. |
| TQ-07 | Proposal/open: domain error DTO/code taxonomy and local/transport mappings; canceled/absent result representation. | All OPs | Observable BRD errors fixed; exact response contracts incomplete. |
| TQ-08 | Windows defaults to Logs beside the executable and allows a configured directory. Daily UTF-8 files and cleanup only at startup are confirmed. First Windows release is unpackaged in a writable folder. Confirmed: local-date filenames, offset-bearing local entry timestamps, retention of today plus six prior calendar dates, and exclusion of passwords/tokens/authorization headers. Open: other-platform log locations and latest report counts after full replacement. | DTO-024/025; OP-050–052 | Blocks diagnostic details; no new Share/Export feature. |
| TQ-09 | Confirmed: first Windows release runs unpackaged from a writable folder, delivered as ZIP with bundled .NET and Windows App SDK runtimes. Confirmed: ordinary managed .NET compilation without Native AOT, initial x64 package, executable-adjacent Data directory, release ZIP without user data and manual updates preserving data/logs/settings. Confirmed: Windows 11 only initially, same .NET major version as backend, stable explicitly pinned Windows App SDK/CommunityToolkit.Mvvm packages without previews. Open: exact compatible version pins/minimum Windows 11 build and verification workload; only propose capacity/latency limits if needed. Transaction reads OP-026/057–060 use a required inclusive end date and a fixed result cap defined by an application constant initially set to 300 transactions, returning the latest matching transactions newest first with a deterministic Transaction.Id tie-breaker and an exceeded-limit warning (confirmed 2026-10-02). No offset/page-number pagination is introduced; the earlier unlimited-list interpretation is superseded. | NFR-001–005/SC-001–004 | Bundled-runtime deployment is confirmed; exact platform/version verification remains open. No new business target. |
| TQ-10 | Template create/update/delete is confirmed under the shared Business lifecycle; entry collection replacement is the aggregate exception. Proposal to review: exact preview input/output requiredness; other invalid-input handling for OP-053/054; OP-020 is resolved for range validation: inclusive dates, initial rate excluded, and FromDate > ToDate throws a validation exception without changes. Self-merge is resolved for OP-007/053/054: equal IDs return immediately without exception or changes. Template CombineElements remains unsupported, with failure and no mutation. | UC-005-04; UC-006-04; OP-007/020/025/035/036/053/054/064/066–069 | These details are labeled proposals, not silent additions to BRD. Keep unsupported operations inactive until resolved. |
| TQ-11 | Resolved 2026-09-27: int32 Position, consecutive 0..N-1 on saving edited collections; preserve accepted positions during whole-aggregate sync. Scope excludes catalog element/group ordering. | PM-007/009; DTO-009/011; OP-027/033 | Entry ordering and DTO order representation resolved: list/array order maps to Position on save, confirmed 2026-10-01. |
| TQ-12 | Partly resolved: per-entity ModificationType flags, Local-wins flagged Order independent of content priority, int32 separate zero-based catalog sequences, normalization and GUID tie-breaks. Merged per-member Order values sort ascending with GUID tie-break, then normalize; changed intended placement is accepted. Canonical lowercase GUID strings with ordinal ascending comparison are confirmed. Order-only changes require synchronization, whether represented by uncaptured flags or a queued batch. Open: order transport and change-detection implementation. | PM-001/002/003/005/008; catalog DTOs and mutation/sync operations | Complete collection ordering protocol; BRD 0.218 BR-029 records the accepted independent ordering policy. |
| TQ-13 | Favorite behavior confirmed: default false, six roots non-favorite, ordinary Content sync and ancestor-path filtering. Inline stars, failure restoration and filter/selection rules are in Windows UI integration. Report persistence/projections remain TQ-16. | PM-001/002/003/005/008/010; catalog DTOs/mutations | Behavior resolved; new report fields still proposed. |
| TQ-14 | CumulativeAmount: cache scope, binary transaction ordering, atomic Add/Update/Delete maintenance, Confirmed deletion recalculation, zero Draft entry values, exclusion of Draft entries from cache lookups, recalculation on both Draft/Confirmed transitions and no synchronization flags from cache-only updates confirmed in PM-007. Atomic destination-account recalculation during account combination is confirmed in PM-005/OP-054. PM-007 confirms a complete local cumulative rebuild before a downloaded merged database becomes usable. Signed-int64 storage scaled by 10,000 and rejection of cumulative overflow with complete rollback are confirmed in PM-007. Exact binary GUID comparison is confirmed: unsigned lexicographic comparison of the 16 parameterless Guid.ToByteArray() bytes, identically in SQLite. Open: logical property type/nullability; stored values on retained deleted entries; Master cache representation and transfer exclusion; local rebuild orchestration and restart/recovery mechanics; higher-level maintenance method shapes, exact opening-balance DAL function declaration and absence representation, internal flush versus AcceptChanges semantics, exact command declarations and SQL. Opening-balance retrieval is confirmed: ICumulativeOperation calls the DAL lookup for the last live Confirmed entry strictly before the account/start boundary and passes the seed to ICumulativeAmountCommand; the DAL reports an absent predecessor and Business ICumulativeOperation converts absence to a zero seed. Service-owned transaction creation/commit/rollback through the unit of work in the same service function and the Service-to-Operation-to-Command call chain are confirmed; operations and commands have no transaction-context responsibilities. ICumulativeAmountCommand range/full-account variants, parameterized SQL execution and CumulativeAmountCommand placement in DataAccess.EntityFramework.SqLite are confirmed above. Initial affected-account/date-boundary and remaining merge proposals remain under discussion. | PM-007; OP-027/028/031/054/061/064/066–069; synchronization operations | Blocks complete cache lifecycle and implementation handoff; no CumulativeBaseAmount cache. |

| TQ-15 | Confirmed Windows UI behavior includes MVVM/CommunityToolkit.Mvvm, modal coordinator, per-call service scopes, decimal editing, date/time rules, flattened ListView columns/tree interactions, local synchronous operations, editor account-reference guards and refresh behavior. Remaining SDK/package selection and wiring are implementation tasks. Identify a concrete conflicting or missing contract before requesting further clarification; settled flows are not reopened. | Business-only Windows increment; applicable read/mutation contracts | Track implementation integration; deferred-domain gaps do not block Business by default. |
| TQ-16 | Open UI data/API changes: Reporting service/tree projection alignment; period-only OP-070/DTO-036; exact OP-072 request naming/return shape; window-state storage; report JSON/result/preparation contracts (TQ-17); current CSV formatting is specified. Preserve retired SVC-013 and OP-021/024/032 IDs. The four-rule cleanup on 2026-10-08 aligns BRD/TRD on Local default priority, no Currency.Description, calculation/display precision and Draft entry count; those contradictions are closed. Other listed contract gaps remain open. | PM-001/010/012; DTO-013/015/035/036; OP-025/039/041/042/055/056/070 | Blocks extensions/full alignment/handoff; business behavior stays source-backed while shapes/mechanisms are proposed. |

| TQ-17 | Reporting JSON, nullable dates, result DTOs, service split and ordinary-read policy are resolved by user decisions and implemented contracts. Current mapping and remaining warning gap are in Current Reporting UI handoff. | PM-010; DTO-012/013/014/036/037; OP-037–040/070/074 | Resolved for the current API; REP-REV-001 is closed by the user acceptance of generic warnings. Snapshot benchmarking is deferred as REP-FUT-001. |

## Complete Traceability Matrix

Each approved BRD ROLE, BC, BR, FR, NFR and SC receives one row. `Partial` means the business behavior is represented, but proposed types/DTOs/enforcement or open technical mechanisms prevent complete contractual coverage. It does not mean the business decision is unknown. `Non-system` applies only to the requirements approval role. No claim of complete implementation coverage is made.

| BRD ID | TRD ID(s) / section | Coverage | Notes |
| --- | --- | --- | --- |
| SC-001 | Performance, Reliability, and Observability; row SC-001 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| SC-002 | Performance, Reliability, and Observability; row SC-002 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| SC-003 | Performance, Reliability, and Observability; row SC-003 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| SC-004 | Performance, Reliability, and Observability; row SC-004 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| ROLE-001 | Security and Authorization, including OP-001/043/046/047/075/079–086 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| ROLE-002 | Role and Use-Case Traceability: approval is non-system | Non-system | No application endpoint; business approval only. |
| BR-001 | UC-001-04, UC-002-04 through UC-002-08, PM-011–014/017 | Partial | Owner and installation boundaries require remote verification. |
| BR-002 | UC-001-04, UC-002-04/05, OP-001/080/081 | Partial | Check startup, switching and preservation of the prior selection. |
| BR-003 | UC-002-05/06, OP-079/082/083 | Partial | The earlier Create / Connect sequence remains historical. |
| BR-004 | UC-001-04, OP-075/080 | Partial | Verify initial content in the installed Local. |
| BR-005 | UC-002-04 through UC-002-08, OP-043/046/047/071/072/079/082–086 | Partial | Check account selection, authorization and recovery. |
| BR-006 | PM-001/002; OP-005–OP-013 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-007 | PM-001/002; OP-005–OP-013 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-008 | PM-001/002; OP-005–OP-013 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-009 | PM-001/002/005/008; OP-005–OP-013/022/033 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-010 | PM-003–PM-005/012; OP-009, OP-014–OP-020, OP-022–OP-023, OP-025/030 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-011 | PM-003–PM-005/012; OP-009, OP-014–OP-020, OP-022–OP-023, OP-025/030 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-012 | PM-003–PM-005/012; OP-009, OP-014–OP-020, OP-022–OP-023, OP-025/030; OP-071/072 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-013 | PM-003–PM-005/012; OP-009, OP-014–OP-020, OP-022–OP-023, OP-025/030 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-014 | PM-003–PM-005/012; OP-009, OP-014–OP-020, OP-022–OP-023, OP-025/030 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-015 | PM-003–PM-005/012; OP-009, OP-014–OP-020, OP-022–OP-023, OP-025/030 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-016 | PM-004/006/007; OP-017/026–OP-031 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-017 | PM-004/006/007, OP-014/017/026–031/075/080 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-018 | PM-004/006/007; OP-017/026–OP-031 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-019 | PM-004/006/007; OP-017/026–OP-031 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-020 | PM-004/006/007; OP-017/026–OP-031 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-021 | PM-004/006/007; OP-017/026–OP-031 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-022 | PM-008/009; OP-009, OP-033–OP-036 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-023 | PM-010; DTO-012–DTO-014; OP-037–OP-040 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-024 | PM-010; DTO-012–DTO-014; OP-037–OP-040 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-025 | PM-010; DTO-012–DTO-014; OP-037–OP-040 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-026 | PM-010; DTO-012–DTO-014; OP-037–OP-040 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-027 | PM-010; DTO-012–DTO-014; OP-037–OP-040 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-028 | PM-010; DTO-012–DTO-014; OP-037–OP-040/070 | Partial | UI and period-only mutation mapped; ReportGroup/projections and TQ-15/16 remain partial. |
| BR-029 | PM-011–PM-016; OP-041–OP-048; Data and Integration Requirements; OP-071/072 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-030 | PM-011–PM-016; OP-041–OP-048; Data and Integration Requirements | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-031 | PM-011–PM-016; OP-041–OP-048; Data and Integration Requirements | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-032 | PM-011–PM-016; OP-041–OP-048; Data and Integration Requirements | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-033 | PM-011–PM-016; OP-041–OP-048; Data and Integration Requirements | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-034 | PM-011–PM-016; OP-041–OP-048; Data and Integration Requirements; OP-071/072 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-035 | PM-011–PM-016; OP-041–OP-048; Data and Integration Requirements | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-036 | PM-011–PM-016; OP-041–OP-048; Data and Integration Requirements | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-037 | PM-011–PM-016; OP-041–OP-048; Data and Integration Requirements | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-038 | PM-011–PM-016; OP-041–OP-048; Data and Integration Requirements | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-039 | PM-011–PM-016; OP-041–OP-048; Data and Integration Requirements | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-040 | PM-011–PM-016; OP-041–OP-048; Data and Integration Requirements | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-041 | UC-002-05/06, UC-009-06, PM-014, OP-043/047/079/083 | Partial | Verify the notice, the 90-day boundary and caller rejection before applying a batch. |
| BR-042 | UC-009-06, UC-010-04, retired OP-049 | Partial | Registration expiry preserves the Local and its edits. Forced replacement remains retired. |
| BR-043 | DTO-024/025; OP-050–OP-052 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BR-044 | Shared favorites; PM-001/002/003/005/008/010; Windows UI integration; TQ-13/16 | Partial | Favorite behavior confirmed; report persistence/projection extension proposed. |
| BR-045 | UC-009-06, PM-016, OP-043/046 | Partial | Include no-change synchronization. Preserve the current and in-use revisions. |
| BC-001 | UC-001-04, OP-075/080 | Partial | Standalone creation and initial content. |
| BC-002 | UC-002-04 through UC-002-08, OP-001/043/046/047/079/081–086 | Partial | Switching, attachment, publication, disconnection and deletion. |
| BC-003 | UC-003-01–UC-003-06; OP-005–OP-013 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BC-004 | UC-004-01–UC-004-09; OP-009, OP-014–OP-020, OP-022–OP-023, OP-025 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BC-005 | UC-005-01–UC-005-06; OP-026–OP-031, OP-057–OP-060, OP-061, OP-064/066–069 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BC-006 | UC-006-01–UC-006-04; OP-009, OP-033–OP-036 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BC-007 | UC-007-01–UC-007-02; OP-037 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| BC-008 | UC-008-01–UC-008-04; OP-038–OP-040/070 | Partial | UI and period-only mutation mapped; ReportGroup/projections and TQ-15/16 remain partial. |
| BC-009 | UC-009-01 through UC-009-06, OP-041–047/071/072 | Partial | Verify registration expiry and cleanup on a no-change synchronization. |
| BC-010 | UC-010-01 through UC-010-04, OP-043/046/047 | Partial | Verify restart, replay and recovery after a lost acknowledgement. |
| BC-011 | Former UC-011-01/02 and OP-049 | Retired | Expired-copy replacement removed on 2026-10-22. |
| BC-012 | UC-012-01–UC-012-02; OP-050–OP-052 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| FR-001 | UC-001-04, OP-001/075/080 | Partial | Verify initial content and offline use. |
| FR-002 | UC-002-04 through UC-002-08, OP-001/043/046/047/079/081–086 | Partial | Verify switching, Owner selection, recovery and retention of edits. |
| FR-003 | UC-003-01–UC-003-06; OP-005–OP-013 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| FR-004 | UC-004-01–UC-004-09; OP-009, OP-014–OP-020, OP-022–OP-023, OP-025 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| FR-005 | UC-005-01–UC-005-06; OP-026–OP-031, OP-057–OP-060, OP-061, OP-064/066–069 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| FR-006 | UC-006-01–UC-006-04; OP-009, OP-033–OP-036 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| FR-007 | UC-007-01–UC-007-02; OP-037 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| FR-008 | UC-008-01–UC-008-04; OP-038–OP-040/070 | Partial | UI and period-only mutation mapped; ReportGroup/projections and TQ-15/16 remain partial. |
| FR-009 | UC-009-01 through UC-009-06, OP-041–047/071/072 | Partial | Verify registration expiry and cleanup on a no-change synchronization. |
| FR-010 | UC-010-01 through UC-010-04, OP-043/046/047 | Partial | Verify restart, replay and recovery after a lost acknowledgement. |
| FR-011 | Former UC-011-01/02 and OP-049 | Retired | Local copies never expire due to inactivity. |
| FR-012 | UC-012-01–UC-012-02; OP-050–OP-052 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| NFR-001 | Performance, Reliability, and Observability; row NFR-001 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| NFR-002 | Performance, Reliability, and Observability; row NFR-002 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| NFR-003 | Performance, Reliability, and Observability; row NFR-003 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| NFR-004 | Performance, Reliability, and Observability; row NFR-004 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |
| NFR-005 | Performance, Reliability, and Observability; row NFR-005 | Partial | Behavior mapped; schema/operation proposals and applicable TQ items remain. |

## Development Handoff Readiness

**Setup / Databases, TRD 0.322.** TQ-18 through TQ-24 are resolved. The [migration and local test results](#where-to-resume) are recorded. Overall architecture approval and detailed contract review remain pending. Formal handoff remains **Not ready**. See the [recommended next steps](#recommended-next-steps).

Reporting approval on 2026-12-09: BRD 0.240 and TRD 0.276 are Approved for Reporting scope by the requesting user in this chat. Review TRD-F-001 is resolved by this scoped approval; TRD-F-002 is resolved at the contract level by the explicit Run/Enter mapping; TRD-F-003 is resolved by the updated delivery record. The earlier review describes pre-correction 0.275, not a new re-review of 0.276. Native acceptance is user-confirmed as recorded below. Subsequent implementation added the guarded runner Enter handler and passed the WinUI x64 build. The user closed the Reporting UI scope on 2026-12-09; no new native keyboard test is claimed. No full-product approval or fresh automated/agent-native verification is asserted. Earlier Master/Synchronization approvals retain their original scope only.

Historical assessment for TRD 0.238, 2026-11-12

- **Inproc increment: implemented; reviewed deletion-lifecycle bugs fixed.** Master and Synchronization business flow, typed exchange contracts, per-batch receipts/revisions, snapshot publication/download and acknowledgement are implemented. Implementation does not imply that every accepted requirement passes verification.
- **Completed corrections:** Currency aggregate deletion/restoration, atomic capture-time hard deletion, and downloaded Candidate deletion cleanup are recorded in [bugs](../bugs.md). Production fixes and focused regression verification implement the 2026-11-11 lifecycle decisions; see [verification](../reviews/2026-11-11-sync/bugfix-verification.md).
- **Integration:** host/UI wiring is pending. Azure integration is deferred to the next iteration. Persistent snapshot retention cleanup is deferred.
- **Other review decisions:** cumulative-amount overflow risk is accepted without a fix; IDiagnosticsService implementation is deferred functionality, at most medium severity.
- **Full-product handoff: Not ready.** Future Setup features, remote integration and other explicitly unresolved product contracts remain separate work. The old blanket blocker list does not describe the completed inproc contracts.
- **DTO/PM boundary:** persistent models are not operation inputs/outputs. Synchronization uses the confirmed typed SyncContainer and independent service/adapter DTOs; snapshot download returns a caller-owned stream. These are established inproc contracts, not unresolved proposals.
- **Traceability:** the full-product matrix retains partial coverage where applicable; no new full-product passing review is claimed.
- **Document approval:** TRD 0.236 is Approved for the agreed Master/Synchronization inproc requirements, including the confirmed Currency aggregate and deletion lifecycle. Remaining scope stays Draft/open. BUG-001 through BUG-003 were subsequently fixed under the user's implementation request; requirements approval alone does not assert implementation correctness.

## Tech Debt

### TD-001 — Preserve the original cause in custom exceptions

**Closed 2026-12-14** · Opened 2026-12-13 · [C# exception rules](../implementation/skills7.md#preserve-inner-exceptions-in-custom-c-exceptions)

All 12 custom backend exceptions derive from `BaseException` and expose paired constructors with and without a final `Exception? innerException`. Both forms preserve the same message and domain properties. The overload accepting the cause passes it to `base(message, innerException)`.

All five `catch` blocks that construct a custom exception pass the caught exception as the cause. The three corrected paths in Master cover synchronization document serialization, property mapping and numeric overflow. `CustomExceptionTests` verifies the original reference or a null `InnerException` for every constructor pair. `MasterSynchronizationAccessTests` and `SyncStateOperationTests` cover the three corrected paths.

### TD-002 - Consolidate application assets under `Assets/`

**Open, verification pending as of 2027-01-01.** The database template was renamed to `dehb-template.db`. [WinUI configuration](../../backend/Dehb.WinUi/appsettings.json) selects `Databases` for Local files. The [WinUI project](../../backend/Dehb.WinUi/Dehb.WinUi.csproj) has build and publish rules that supply `Assets/settings.json` and `Assets/uisettings.json` only if missing. Check the full [installation inventory](#boundaries-and-ownership), resource loading and preservation of both edited files and existing Local databases using [step 1](#recommended-next-steps).

### TD-003 - Review the Master working directory overloads used by Download

**Closed, 2026-12-26.** Retain both directoryPath overloads. A scoped caller can already own an open Master for the same key. Reusing the default directory would overwrite its working copy, return the cached unit and then close and remove that copy during Download cleanup. Each Download owns an isolated temporary directory. RepeatedDownloadsPreserveAnOpenWorkingCopyInTheSameScope covers this case alongside the existing cancellation and parallel download tests.

### TD-004 - Simplify `IStorageLockFactory` after removing the legacy Master flow

**Closed, 2027-01-01.** `IStorageLockFactory` exposes only `Acquire`. Both providers, all callers and tests now use it. `BlobStorageLockFactory` keeps `TryAcquire` private for lease retries. Both Master services share [one exclusive lock per Owner](#one-exclusive-lock-per-owner). Local tests cover contention, cancellation and release. Azure SDK substitutes verify lease retries and reuse of the persistent lock blob.

## Clarification Log

### 2026-12-29 - One lock per Owner

The requesting user confirmed that all Master service calls for one Owner must run sequentially, even across different Masters. For example, while one device synchronizes Master A, a second device using the same Owner must wait to download Master B. A different Owner can proceed immediately. This applies to OP-043/046/047/079/082/083/085/086.

### 2026-12-25 - One Master domain with two data access layers

The requesting user revised TQ-23 after reviewing the SQL transition during synchronization. Master.Contracts owns IMasterService and IMasterAdministrationService. Master.Impl uses the existing SQLite bookkeeping DAL and the separate Administration.DataAccess contracts and EF/Azure SQL implementation. Retire IMasterSetupService after moving its required behavior and callers. The Administration application domain is outside scope. Affected operations: OP-043/046/047/079/082/083/085/086.


### 2026-12-24 - Server domain and Setup interface boundary

The requesting user proposed keeping Synchronize, Download and Acknowledge on IMasterService, exposing Master management through IMasterAdministrationService, and making IMasterSetupService a server-only contract for SQLite setup work. The proposed inventory maps these responsibilities to OP-043/046/047/079/082/083/085/086. Exact method signatures remain under review.

### 2026-12-24 - Azure SQL Database for Administration

The requesting user selected Azure SQL Database for the shared administrative registry and retained SQLite for private bookkeeping databases that support disconnected work. This supersedes the earlier SQLite registry choice (TQ-22) and closes the placement question (TQ-24). TQ-23 continues to assign cloud Master management to Administration. The application service and data access contracts are under review.

### 2026-12-24 - Administration ownership, database scope and storage placement

The requesting user selected one administration database for all accounts, SQLite for v1 and contracts that can also support PostgreSQL or SQL Server (TQ-22). They assigned Master management to Administration, originally envisaged for Local settings (TQ-23, OP-082/083/086), and accepted DeletedMaster for durable owner-scoped proof of deletion (PM-018, TQ-20). Their question about a filesystem primary with Blob backups opens TQ-24.

### 2026-12-24 - WinUI installation assets for TRD 0.286

The requesting user specified the data and settings files under `Assets/` and the new template name `dehb-template.db`. Review of the WinUI project and output identified the additional `Icons/` directory and confirmed that WinUI loads `appsettings.json` beside the executable. The Windows installation layout and TD-002 record the result for BC-001/002.

### 2026-12-24 - Setup settings filename, Local name and fresh initialization

Source for all decisions below: the requesting user reviewing TRD 0.284 in the Setup / Databases discussion.

1. The user specified `settings.json` for the file that remembers the last successfully opened Local. See Windows installation layout and UC-002-04.
2. **Should each Local store its own name in `LocalConfig.DisplayName`?** Yes. TQ-18 is resolved for PM-012, UC-001-04, UC-002-05 and OP-080/081.
3. **Must the new Setup migrate data from the existing `Assets/local.db`?** No. Create databases from scratch. TQ-21 is resolved for UC-001-04, UC-002-04 and OP-080/081.

### 2026-12-24 - Setup architecture decisions for TRD 0.284

Source for all three answers: the requesting user, in the Setup / Databases review of TRD 0.283.

1. **Should an installation catalogue be the single source of the Local display name?** The user specified `Databases/` for the Local files and a file or setting for the last opened Local. The answer did not choose where to persist the display name. See TQ-18, UC-001-04, UC-002-04/05 and OP-080/081. The separate request to consolidate application assets is tracked under TD-002.
2. **Should a newer replacement get a fresh server key?** Yes. See TQ-19, UC-002-06 and OP-083.
3. **Should the owner-scoped deletion record be retained indefinitely?** Yes. See TQ-20, UC-002-08 and OP-086.

### 2026-12-08 — Cross-document Reporting reconciliation

- Source: explicit user request to align BRD and check contradictions, 2026-12-08.
- BRD 0.240 now records the accepted later behavior. Update current references, DTO-014 Name summary and UC/operation mappings; identify old Reporting drafts/logs as historical. Retain current architecture and canonical contracts as explicitly requested by the user; no new requirements or implementation changes.
- Affected items: DTO-014; UC-007-01/02, UC-008-01/03; OP-070/074; Reporting handoff/readiness. Current TRD 0.275 remains Draft.

Historical decisions in this log retain their original wording. Later explicit decisions and the current Reporting UI handoff supersede conflicting Reporting entries; old implementation results do not validate the revised target.
### 2026-12-07 — Combined failures, actual export path and warning ownership

- Question 1: "Якщо і Save dates, і Calculate завершилися error, показуємо calculation error разом із повідомленням про незбережені dates, потім повертаємося до Reports?"
- Accepted answer: yes.
- Question 2: "У CSV write error додаємо повний фактичний filepath, щоб користувач знайшов залишений partial file?"
- Accepted answer: yes; include the actual path after any collision suffix.
- Question 3: "У footer готового result показуємо лише ReportCalculationInfo.Warnings та UI warning про Save, без повторного додавання warnings із Prepare?"
- Accepted answer: yes.
- Affected items: Reporting runner/results/export error contracts. Active handoff prose was also reconciled against already accepted BRD/TRD decisions; no new rendering or workflow policy was inferred by that consolidation.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change. Historical tests are baseline evidence, not validation of the revised target.
### 2026-12-07 — Confirmed border color and fixed thickness

- Question 1: "JSON property називаємо reportResult.borderColor?"
- Accepted answer: yes.
- Question 2: "Початковий колір — темно-сірий #606060? Потім можна змінити на чорний #000000."
- Accepted answer: yes; default to #606060, editable in JSON.
- Question 3: "Thickness залишаємо fixed — 1 logical pixel, без окремого JSON property?"
- Accepted answer: yes.
- Affected items: Reporting UI appearance schema and cell borders.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Cell vertical alignment, numeric overflow and configurable borders

- Question 1: "Text у cells вирівнюємо вертикально по центру?"
- Accepted answer: yes.
- Question 2: "Якщо number не вміщується в задану column width — показуємо ellipsis і повне значення в tooltip, без зміни width/font size?"
- Accepted answer: yes.
- Question 3: "Borders фіксуємо як тонкі світло-сірі lines: 1 logical pixel, #D0D0D0, без окремих JSON settings?"
- Accepted answer: the user asks whether these are table borders, prefers a darker color (possibly black, explicitly uncertain), and requires that color in JSON. Do not treat black, #D0D0D0 or a specific thickness as confirmed. borderColor is an assistant-proposed key pending confirmation.
- Affected items: Reporting UI appearance schema and cell rendering.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Row height includes borders and padding

- Question: "Якщо rowHeight=28, уся row займає рівно 28 pixels. Text, внутрішні відступи та border розміщуються всередині цих 28. Тоді 100 rows займають рівно 2800 pixels, без додаткової висоти через borders або відступи. Так підходить?"
- Accepted answer: yes; rowHeight includes the complete row geometry.
- Affected items: Reporting UI appearance schema and section-height calculations.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Left-aligned tables and Rates header height

- Question 1: "Якщо columns разом вужчі за window, залишаємо їхні widths із JSON без stretching, а table — біля лівого краю?"
- Accepted answer: yes; tables always align left, never center, and column widths do not stretch.
- Question 2: "Власний column header у Rates має height=headerHeight, як верхній спільний header?"
- Accepted answer: no; use rowHeight like an ordinary row.
- Question 3 asked whether rowHeight includes borders/padding. The user requested an explanation; no answer or geometry rule is inferred.
- Affected items: Reporting UI table geometry and section heights.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Table borders, metadata overflow and column alignment

- Question 1: "Borders data tables: показуємо тонкі horizontal і vertical lines між cells? Metadata залишається без borders."
- Accepted answer: yes.
- Question 2: "Довгий metadata value, наприклад Name: залишаємо один рядок і розширюємо horizontal scrollable content, щоб прочитати повністю?"
- Accepted answer: no expansion; metadata must not be wider than the other tables. Show a tooltip for text that does not fit.
- Question 3: "Alignment: dates — по центру, amounts/rates — справа, text labels — зліва? Column headers вирівнюємо відповідно до їхніх data columns."
- Accepted answer: dates and strings left; numbers right; headers follow their data type. Centered dates are rejected.
- Affected items: Reporting UI results layout and table rendering.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Section titles, gaps and metadata column widths

- Question 1: "Section title займає одну row висотою rowHeight?"
- Accepted answer: yes.
- Question 2: "Між sections залишаємо відступ висотою однієї row — також rowHeight?"
- Accepted answer: yes; apply the spacing between adjacent sections.
- Question 3: "Metadata table: width першої column із labels беремо з columns.date, друга column із values займає решту ширини content?"
- Accepted answer: yes.
- Affected items: Reporting UI section geometry and metadata presentation.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Fixed typography values and bold section headings

- Question 1: "Початкові значення: rowHeight=28, fontSize=14 logical pixels?"
- Accepted answer: yes.
- Question 2: "Section titles і column headers — той самий font size, але bold? Totals уже погоджені як bold."
- Accepted answer: yes; keep one font size and use bold for titles, headers and totals.
- Question 3: "Якщо заданий rowHeight замалий для text, автоматично збільшуємо фактичну висоту до потрібної, не змінюючи JSON? Section height рахуємо з фактичної row height."
- Accepted answer: no automatic fitting; the user adjusts dimensions manually. Use configured rowHeight exactly.
- Affected items: Reporting UI appearance schema and section layout.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Report row height and font size

- Request: add rowHeight and fontSize alongside column widths; a sans-serif font such as Arial may be hardcoded.
- Accepted requirement: expose reportResult.rowHeight and reportResult.fontSize in portable JSON and use the report-specific row height when laying out sections. The font family is hardcoded sans-serif; Arial is the stated initial choice based on the user's example. No font-family setting is introduced.
- Open details: initial numeric values, title/header emphasis and handling of a row height too small for the configured font.
- Affected items: Reporting UI appearance schema and section layout; DTO-014 presentation only.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Tables per section with section-level virtualization

- Discussion: the user proposed one ItemsRepeater item per metadata/table/Rates section, with different heights, and compared custom drawing against ordinary table controls. Documentation research established that ItemsRepeater supports heterogeneous section templates/factories and recycling; it does not automatically virtualize rows inside one section.
- Accepted answer: use tables inside each section. The user notes that Hide empty rows can produce different table heights.
- Contract consequence: section-level virtualization replaces the previous all-UI-rows-at-once rule; each realized section still creates its own rows without nested row virtualization. Retain all calculated data in RAM. Compute or measure each section independently from its actual returned rows and layout dimensions. Do not recalculate hidden-row eligibility in UI.
- Sources: requesting user, this conversation, 2026-12-07; Microsoft ItemsRepeater documentation (https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/items-repeater); existing Calculate HideEmptyPeriods contract.
- Affected items: DTO-014 rendering; Reporting UI results workflow; BR-027 implementation mapping. No BRD or implementation change.
### 2026-12-07 — Full result rendering and shared save/calculation progress

- Question 1: use row virtualization while retaining the complete calculation result for CSV?
- Accepted answer: no; load/render all rows without virtualization. The user's concern about virtualization bugs is a preference rationale, not a verified general defect claim.
- Question 2: during Prepare, make runner × and Esc behave like Cancel and wait for operation cancellation before closing?
- Accepted answer: yes.
- Question 3: after accepted Run, close the runner and use one Calculating popup for asynchronous Save followed by Calculate, retaining save failure as a UI warning?
- Accepted answer: yes; the user asks where the warning appears. Clarification: the successful result footer on the left, separate from ReportCalculationInfo.Warnings; do not interrupt calculation for it.
- Affected items: Reporting runner, calculation interaction and result rendering; OP-037/070/074.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Compact CSV timestamps, collision suffixes and retained partial files

- Question 1: "Timestamp залишаємо до секунд: yyyy-MM-dd_HH-mm-ss?"
- Accepted answer: use yyyyMMdd_HHmmss instead.
- Question 2: "Якщо filename уже існує, автоматично додаємо _1, _2 тощо, без overwrite?"
- Accepted answer: yes; suffix the filename without overwriting existing files.
- Question 3: "Якщо запис завершився error, видаляємо створений цією спробою partial file? Result залишається відкритим для повторного Export."
- Accepted answer: do not delete the partial file; show the error. Existing result retention and retry behavior remain unchanged.
- Affected items: Reporting CSV workflow; SVC-008 export caller behavior.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change. BRD filename wording requires later alignment.
### 2026-12-07 — Direct CSV writing, close guard and missing From

- Question 1: "Закриття під час Export: тимчасово блокуємо Close, × та Esc до завершення запису файла?"
- Accepted answer: yes; keep results open until export finishes.
- Question 2: "Захист CSV: спочатку пишемо temporary file, після успіху замінюємо destination. Якщо запис упав, попередній файл залишається цілим. Підходить?"
- Accepted answer: rejected; add a timestamp to the filename and write directly to the permanent file. No temporary-file replacement workflow. Collision handling and partial-write cleanup need separate clarification.
- Question 3: "CSV Range: використовуємо текст from 2026-12-01 to 2026-12-31; якщо automatic From не визначився — from  to 2026-12-31, без вигаданої date. Підходить?"
- Accepted answer: represent missing From with a hyphen: from - to 2026-12-31.
- Affected items: Reporting CSV workflow; SVC-008; DTO-014 presentation.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Gray backgrounds, preparation cancellation and asynchronous export

- Question 1: "Background defaults: metadataBackgroundColor=#E7F1FF, contentBackgroundColor=#FFFFFF — світло-блакитні header/footer та біла середина. Підходить?"
- Accepted answer: use light gray for metadataBackgroundColor and very light gray for contentBackgroundColor instead. Initial #E0E0E0/#F5F5F5 values are an assistant-stated editable layout assumption, not exact user-specified values.
- Question 2: "Під час Prepare: dates і Run недоступні; Cancel скасовує preparation та закриває runner після завершення cancellation. Підходить?"
- Accepted answer: yes; await cancellation before closing.
- Question 3: "Export: SaveCsv і запис файла також виконуємо asynchronously; на цей час блокуємо повторний Export, щоб не запускати кілька одночасних exports. Підходить?"
- Accepted answer: yes; keep export asynchronous and prevent concurrent duplicate export actions.
- Affected items: OP-074; Reporting UI appearance/CSV workflows; SVC-008.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Asynchronous preparation and initial layout values

- Question 1: "Prepare також викликаємо asynchronously? Він читає database, тому runner не повинен зависати під час перевірки."
- Accepted answer: yes; keep the runner responsive during Prepare.
- Question 2: "Початкові JSON dimensions: reportEditor — 640 × 720, reportRunner — 480 × 240, reportResult — 1120 × 800 logical pixels. Приймаємо як стартові значення для перевірки layout?"
- Accepted answer: yes; the user may adjust them during layout verification.
- Question 3: "Для reportResult початково задаємо headerHeight=32, footerHeight=64, columns.date=140, columns.amount=140? Усі значення користувач зможе змінити в JSON."
- Accepted answer: yes; these are editable initial values in logical pixels.
- Affected items: OP-074; Reporting UI appearance contract and runner orchestration.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Per-operation scopes and responsive calculation

- Question 1: "Залишаємо окремий host call/scope для кожної operation, як уже працює UI?"
- Accepted answer: yes, with a question about automatic creation. Clarification: BusinessHost.Call explicitly creates the scope before resolving the service; merely instantiating a service does not create one. Each separate host operation receives a fresh scope and disposes it on completion/error.
- Question 2: "Warning про failure Save тримаємо в UI, окремо від ReportCalculationInfo.Warnings? Це повідомлення про збереження, а не calculation."
- Accepted answer: yes; keep the save warning in UI state, separate from result warnings.
- Question 3: "Для довгого Calculate використовуємо asynchronous host call, щоб Calculating popup залишався responsive та перемальовувався? Scope так само створюється на один виклик."
- Accepted answer: yes; keep the UI responsive and retain the operation's scope until asynchronous completion.
- Affected items: OP-037/070/074; Reporting UI orchestration and calculation interaction.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Appearance keys and date-save warning

- Question 1: accept columns.date/columns.amount, headerHeight/footerHeight, headerFooterBackgroundColor and contentBackgroundColor?
- Accepted answer: accept all except rename headerFooterBackgroundColor to metadataBackgroundColor. Its responsibility remains the shared background of the top and bottom regions; the metadata table is in the separately colored middle region.
- Question 2: after failed date saving but successful calculation, show Report dates could not be saved in the result footer?
- Accepted answer: yes.
- Question 3: use a new service scope for Calculate after a failed save?
- Response: the user asks whether UI orchestrates Prepare, Save, Calculate and how scopes are created. No additional scope requirement is inferred from this question.
- Evidence: BusinessHost.Call creates/disposes an IServiceScope for every invocation; BusinessHost.Synchronize uses a separate asynchronous scope. This is current host behavior, not a new Reporting implementation.
- Affected items: Reporting UI appearance contract; OP-037/070/074; Reporting UI handoff.
- Source: requesting user and read-only inspection of backend/Dehb.WinUi/Hosting/BusinessHost.cs, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Preparation retry, optional date persistence and appearance sections

- Question 1: "Помилка Prepare: runner залишається відкритим із введеними dates, error унизу, кнопка Run дозволяє повторити спробу. Підходить?"
- Accepted answer: yes; retain runner inputs and allow manual retry.
- Question 2: "Помилка збереження dates перед calculation: calculation не запускаємо; runner залишається відкритим із error та можливістю повторити збереження. Підходить?"
- Accepted answer: rejected; attempt calculation anyway, because remembering dates is desirable but not mandatory. Database unavailability can also make calculation fail; do not promise a result or bypass mandatory preparation validation.
- Question 3: "UI settings JSON: додаємо окремі sections reportEditor, reportRunner, reportResult? У перших двох — dimensions; у reportResult — dimensions, header/footer heights, column widths і два backgrounds."
- Accepted answer: yes; the user asks for proposed column/background key names, which remain unresolved.
- Affected items: OP-037/070/074; Reporting UI handoff; UI appearance contract.
- Source: requesting user, this conversation, 2026-12-07. The new business expectation for date persistence needs later BRD alignment; only TRD changes here. No implementation change.
### 2026-12-07 — Selection validation, UI-only guard and calculation date

- Question 1: "Validation: All=true разом із IncludeUnassigned=false або непорожніми exclusions — invalid definition, без автоматичного виправлення. Підходить?"
- Accepted answer: yes; reject the inconsistent definition without correction.
- Question 2: "Runner і зміни даних: поки runner відкритий, блокуємо synchronization/dataset replacement та інші зміни report inputs? Це дозволяє використати результат Prepare після натискання Run anyway."
- Accepted answer: block at UI level only; do nothing at the Business layer.
- Question 3: "Зміна дня: якщо між Prepare і Run anyway настала нова device-local date, виконуємо новий Prepare; якщо confirmation досі потрібне — показуємо актуальний warning і знову чекаємо Run anyway. Підходить?"
- Accepted answer: rejected; take the date at calculation start. Do not re-prepare or ask again merely because the day changed.
- Source precedence: the user's explicit numbered response supersedes the preceding interrupted generic yes.
- Affected items: DTO-012/037/038; OP-037/074; Reporting UI handoff; REP-FUT-001 unchanged.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Persisted All and Root selection mapping

- Question 1: "All = true зберігаємо лише для повного вибору, включно з Unassigned; для unchecked та indeterminate — false, а конкретний вибір описують IDs. Підходить?"
- Accepted answer: yes; All is true only for full selection, false for unchecked/partial selection.
- Question 2: "Приклад: вибрали все, потім зняли Cat1. Зберігаємо All=false, IncludeUnassigned=true, Root у IncludedGroupIds, Cat1 у ExcludedElementIds. Так зберігається inheritance для майбутніх Category. Підходить?"
- Accepted answer: yes; preserve Root inheritance plus descendant exclusions rather than enumerating current elements.
- Question 3: "Чи потрібно зберегти сумісність із наявними report JSON? Старе All=true, IncludeUnassigned=false означало весь tree без Unassigned; нове значення All змінює цей contract."
- Accepted answer: no compatibility is required. No migration or destructive data action is performed by this revision.
- Affected items: DTO-012 ReportSelectionInfo; conversion/validation; OP-037/074; Reporting UI handoff.
- Source: requesting user, this conversation, 2026-12-07. TRD only; no implementation change.
### 2026-12-07 — Reporting Name, All semantics and transient runner state

- Question 1: add Name to ReportCalculationInfo, captured by Calculate from the saved report and consumed by UI/SaveCsv without extra reads?
- Accepted answer: yes (previous user response in this conversation); record the accepted contract here.
- Question 2: preserve tree-only ReportSelectionInfo.All or rename it IncludeRoot, with UI All controlling that state plus IncludeUnassigned?
- Accepted answer: rejected. The user requires ReportSelectionInfo.All to mean Root plus Unassigned. UI keeps Root in the tree and All/Unassigned outside it; All toggles both, and deselecting a tree item makes Root and All indeterminate. Boolean persistence mapping and existing JSON compatibility need separate clarification.
- Question 3: keep Run anyway state only in runner RAM rather than adding a database field?
- Accepted answer: yes. No persisted confirmation field; popup closure or date changes discard its state.
- Affected items: DTO-012/014/037/038; OP-037/074; Reporting UI handoff; SVC-008.
- Source: requesting user, this conversation, 2026-12-07. Only TRD is revised; no BRD or implementation change and no full-document approval inferred.

Historical provenance only. Reporting entries before 2026-11-19 are superseded where they conflict with BRD 0.219 and the Reporting contract draft below.

### 2026-11-13 — Stage progress contract confirmed

- Question: is SynchronizationStage an enum, and are Complete and Cancelled excluded from it?
- Accepted answer: yes; the user accepted the explanation and asked to continue. Confirm the per-call IProgress<SynchronizationStage> contract and the seven proposed enum identifiers; Complete and Cancelled remain final SynchronizationOutcome values, while Cancelling remains UI state.
- Source: requesting user in this chat, 2026-11-13. Affected: OP-043, UC-009-02, WinUI progress contract, TQ-15. TRD Draft 0.248. No application code or test data changed; deferred work remains deferred.


### 2026-11-13 — Popup cancellation, result summary and sizing confirmed

- Source: requesting user in this chat, explicit acceptance of discussion items 2, 3 and 4.
- Accepted decisions: Escape/X request Cancel and wait through cleanup; a separate result popup shows outcome, reason/error, installed revision and Close; dimensions are stored in uisettings.json and selected during implementation.
- Item 1: the user asked whether IProgress<SynchronizationStage> is passed alongside CancellationToken and requested Microsoft's recommended pattern. This is clarification, not inferred approval of an API change.
- Affected: WinUI manual synchronization, UC-009-02, TQ-15. TRD Draft 0.247; application code unchanged.


### 2026-11-13 — Defer reload and Setup; use prepared test databases

- Question: should registration occur only on first attachment while later LoadLastVersion retains the existing LocalDatasetKey?
- Accepted answer: yes; registration belongs only to Setup. User additionally deferred LoadLastVersion implementation and replaced the first-load workaround with prepared Master and Local databases.
- Confirmed direction: tester starts with local.db and C:\Server\Master_<MasterDatasetKey>\master.db. Script 003 supplies Master test data; script 004 supplies Local test data. Test-data contents will be a separate discussion. Current repository numbering is three digits.
- Affected: UC-009-02, OP-043/073, WinUI manual synchronization, Data and Integration Requirements. Prior two-command and bootstrap proposals are superseded for this increment; registration-related revision semantics remain deferred.
- Source: requesting user in this chat, 2026-11-13. TRD Draft 0.246. Documentation only; no scripts, application code or databases changed.


### 2026-11-13 — Accepted inproc limitation and attachment proposal

- Source: requesting user in this chat. Accepted answer: sequential-only access is an inproc limitation and will be communicated to the tester. Azure is expected to use its cross-process Blob lease coordination.
- User proposal for review, not approval: register a new Local on Master, allocate a revision/snapshot, initialize and install Local without copying prior JSON, rebuild cumulative amounts and acknowledge. Recorded separately from the confirmed existing-Local reload contract.
- Affected: WinUI manual synchronization decisions, OP-073 discussion, snapshot revision rules and first-use integration. Exact first-attachment versus repeated-reload semantics remain open. TRD Draft 0.245; no application code changed.


### 2026-11-13 — Manual synchronization progress, shared Master and explicit reload

- Question carried forward: "Does a matching master.db/Local pair already exist, or must a deliberate one-time provisioning procedure be designed for the current Local data?"
- User answer/direction: start tester operation with Load Last Version; expose it beside Synchronize with Yes/No discard confirmation and the same cancellable progress popup. Share Download/installation/Acknowledge behavior with Synchronize. Future Setup creates a new Master or attaches to an existing one. This direction does not establish that an initialized Master or registrations already exist.
- Additional explicit decisions: accept spinner/stages; configure both in-process installations with absolute fileStorage:Root C:\Server; retain relative Azure object paths. Azure container URI and cross-process locking limitations are factual implementation clarifications, not newly approved implementation choices.
- Affected: UC-009-02, UC-010-02/03, OP-043/046/047/073, Data and Integration Requirements, WinUI manual synchronization section. New discard business behavior requires later BRD alignment; only TRD is edited as requested.
- Source: requesting user in this chat, 2026-11-13. TRD becomes Draft 0.244. User explicitly stopped discussion here; no implementation or further answers are inferred.


Historical decisions describe their dates. Superseded configuration, balancing selection, registration/attempt schemas, APIs, snapshot naming/retention and runtime currency catalog proposals are not active contracts; use the reconciled main sections and later decisions. The latest 2026-11-12 atomic capture/acceptance decision supersedes the 2026-11-11 snapshot-only Local cleanup rule. Version and readiness metadata were reconciled on 2026-11-11; Master/Synchronization inproc requirements are approved; remaining document scope stays Draft/open.

### 2026-10-08 — Backend alignment before WinUI

User corrected the implementation sequence: persistent models, Business and DAL must first match current BRD/TRD, including ReportGroup, configuration property names and fresh-database SQL. Report/ReportGroup now have persistent models, mappings, repositories and a distinct seeded root. LocalConfig and related projections use AccountNameOrder, AccountNameSeparator and AccountNameAddCurrency; account-name generation reads the flag and accepts the optional currency identity, requiring a live currency when enabled. Fresh SQLite scripts include the new tables/fields and user_version = 1. Existing System precision, Local conflict default, Currency/Rate description distinction and valid Draft entry-count behavior already match the confirmed rules. Report calculation, report UI and other deferred subdomain workflows are not implemented by this alignment. Existing databases are not modified; use the fresh initialization scripts as previously agreed.


### 2026-10-08 — Business-only increment and account-reference guards

User accepted tracking current account references in open existing transaction/template editors, checking every UI account-delete path before the service call, and removing protection when the editor closes. Persisted-reference checks remain in the service. User then requested a complete Business UI flow using an existing Local database and postponement of all other subdomains, including Reports, Synchronization and Help. Existing decisions are preserved; only actual Business integration gaps require further discussion.


### 2026-10-08 — Report failures

User agreed to all three report failure proposals: invalid saved JSON produces an error without replacing saved settings; calculation failure after successful date saving keeps those dates and returns to the report list with an error; failed CSV export retains the results popup and allows retry.

### 2026-10-08 — Blank currency-header numeric cells

User agreed after the USD heading example: currency-header Amount and BaseAmount are null, displayed/exported as empty cells rather than 0.00. Numeric data/subtotal/grand-total rows keep their existing BR-027 amount rules. This closes the remaining question from the report-row pack.

### 2026-10-08 — Remove report-result Key and Level

User accepted questions 2 and 3: remove Level because Kind supplies the display role, and remove Key because results are temporary/read-only. User requested explanation of question 1 about numeric cells in currency-header rows; that question remains open.

### 2026-10-08 — Flat report-result contract

User agreed to all three proposals: one flat ordered row list shared by display/CSV; explicit Data, Currency header, Currency subtotal and Grand total row kinds; warnings returned separately so they do not become CSV rows. Recorded in DTO-014/R and OP-037. No business calculation, stored report definition or AccountBalanceInfo change is implied.

### 2026-10-08 — Reports initialized from scratch

User accepted ReportGroup and report catalog fields under the same conventions as the other five catalogs, then clarified that the application is not in production. Update initial scripts/data and create fresh databases; the proposed conversion of old reports into the root with default favorite/order is not required. Future released-schema compatibility rules are not removed by this pre-production decision.

### 2026-10-08 — Account-name properties and currency validation

Source: requesting user explicitly agreed to conditional CurrencyId validation and selected AccountNameOrder, AccountNameSeparator and AccountNameAddCurrency. The order name is unchanged; the other two names replace DefaultAccountNameSeparator and AddCurrencyToAccountName in current contracts. The saved LocalConfig bool controls the suffix. Empty currency is allowed for name generation with the flag off; flag on requires a valid currency, and Restore default name is disabled until it is chosen. Historical names below remain provenance.

### 2026-10-08 — Flat Settings object and LocalConfig naming flag

Source: user correction to the three-question pack. Reuse the existing flat POCO with mixed Local/System properties. Save only editable fields. Add required bool LocalConfig.AddCurrencyToAccountName with existing default false, and read it in GetDefaultName through existing configuration access instead of accepting a bool argument. CurrencyId conditional validation was not answered and remains open. No application source was changed.

### 2026-10-08 — Settings service contracts

The requesting user agreed to the three proposed contracts: one Setup call reads Local/System settings; one Setup call saves both in one database transaction; IAccountService.GetDefaultName receives CurrencyId and AddCurrency bool alongside classification IDs, and Business resolves the currency code. Recorded as OP-071/072 and the OP-025 extension. Exact DTO layout and conditional currency requiredness are not inferred.

### 2026-10-08 — Four-rule consistency cleanup

Source: requesting user explicitly confirmed the four rules and requested cleanup. Updated current precision, Currency scope, PM-006 cardinality, transaction scenario and source-alignment notes. Previously accepted ordering and same-Local conflict exceptions now align with BRD 0.213. Historical superseded discussion remains below. Checklists reviewing BRD 0.212/TRD 0.222 remain historical; no full re-review or handoff approval is claimed.

### 2026-09-27 — Entity revisions, snapshot versions and shared sync schema

- Exact closing question: “should `IsModified` exist only in local storage, with Master merely reading the incoming flag?”
- Accepted answer: “We should have equal Dbs. Local and Master. It's OK for existence redundant fields, e.g. IsModified in MasterDb. So. I agree with this approach. Put it into TRD”.
- Source: requesting user in this chat, following explicit agreement on revisions, snapshot versions, pending DeleteVersion 0 and per-registration acknowledgements.
- Decision: identical business schemas, redundant Master IsModified, and the confirmed tracking/acknowledgement contracts above. Supersedes tentative timestamp/boolean deletion proposals and Draft 0.2 shared audit/revision fields.
- Affected IDs: PM-001–PM-016; DTO-003–DTO-011/013 and DTO-018–DTO-023; OP-043–OP-049; UC-010-02; TQ-02/TQ-04; Data and Integration Requirements.
- Draft 0.2 becomes Draft 0.3. This records acceptance of the stated decision only; full TRD approval remains outstanding.

### 2026-09-27 — Delete a local creation before first synchronization

- Exact question: “if an entity is created and deleted locally before its first sync, should Local hard-delete it immediately?”
- Accepted answer: “Yes. Obviously”.
- Source: requesting user in this chat.
- Historical decision: immediate local hard deletion; superseded on 2026-10-01 by soft deletion in application operations and physical cleanup during delta preparation. No Master deletion marker is needed for an entity whose creation was never captured. Existing reference validation and uncertain-outcome recovery rules remain binding.
- Affected IDs: PM-001–PM-010 shared lifecycle; OP-008/013/018/020/023/028/035/040 and OP-043; TQ-04.
- Draft 0.3 becomes Draft 0.4; full TRD approval remains outstanding.

### 2026-09-27 — Revision and snapshot integer width

- Exact question: “use **64-bit integers** for `EditRevision`, `DeleteVersion`, and snapshot versions?”
- Accepted answer: “correct”.
- Source: requesting user in this chat.
- Decision: signed 64-bit integers (`int64`) for entity revisions, DeleteVersion and all snapshot-version references, including AcknowledgedVersion; existing nullability and sentinel rules remain unchanged.
- Affected IDs: PM-001–PM-006/008/010–PM-016; DTO-004–DTO-009/011/013/018/019/021–DTO-023; TQ-02/TQ-04.
- Draft 0.4 becomes Draft 0.5; full TRD approval remains outstanding.

### 2026-09-27 — Initial acknowledged snapshot version

- Exact question: “use **`AcknowledgedVersion = 0` before the first successful snapshot installation**, since published versions start at 1?”
- Accepted answer: “0 is OK”.
- Source: requesting user in this chat.
- Decision: required int64 AcknowledgedVersion defaults to 0 locally and per Master registration; existing installation and receipt rules govern advancement.
- Affected IDs: PM-012/014; OP-003/004/047; TQ-04 and shared snapshot acknowledgement contract.
- Draft 0.5 becomes Draft 0.6; full TRD approval remains outstanding.

### 2026-09-27 — Stable GUID business identities

- Exact question: “Shall I record that rule in TRD?” Rule proposed: “GUIDs generated locally and preserved through synchronization”.
- Accepted answer: “Let's use GUID. It's significantly simpler”.
- Source: requesting user in this chat, after discussing independent auto-increment collisions and reference remapping across Local databases.
- Decision: apply the shared GUID identity contract above for persistent business entities and their references. Independent local creations must not be treated as the same entity because local numeric sequences overlap. Configuration singleton keys and registration/operation identifiers remain separate decisions.
- Affected IDs: PM-001–PM-010 and their relationship fields; TQ-02; Data and Integration Requirements.
- Draft 0.6 becomes Draft 0.7; full TRD approval remains outstanding.

### 2026-09-27 — Five hardcoded root identities

- Proposal accepted: “keep your five fixed root GUIDs”.
- Accepted answer: “Agree. Will use hardcoded 5 root entities ids”.
- Source: requesting user in this chat; exact values read from backend/Business.Models/Constants/RootsIds.cs.
- Decision: PM-001 records the five fixed root GUIDs as an exception to generated business identities; all Master and Local copies use those constants.
- Affected IDs: PM-001 and shared business identity contract; UC-001-03; OP-003/005.
- Draft 0.7 becomes Draft 0.8; full TRD approval remains outstanding.

### 2026-09-27 — Derived root indicator

- Exact proposal: “IsRoot is derived from the fixed root identity”; no stored boolean. An IsRoot() extension method was explained as an implementation option.
- Accepted answer: “agree”.
- Source: requesting user in this chat.
- Decision: remove IsRoot from persistent PM-001 fields; compute it by comparing the group Id with its type-specific fixed root Id. DTO-004 can retain a read-only derived projection.
- Affected IDs: PM-001; DTO-004; OP-005/006.
- Draft 0.8 becomes Draft 0.9; full TRD approval remains outstanding.

### 2026-09-27 — Derived group and element models

- Exact question: “keep separate persistent models for each group and element type, as your C# code does, rather than generic models with a stored Kind field?”
- Accepted answer: “enum Kind is bad approach. We should use derived classes. They are equals (5 groups, 3 element Category, Correspondent and Project). But it's more clean and gives possibility to and new derived entity in the future istead of expand Kind enum”.
- Source: requesting user in this chat.
- Decision: PM-001 and PM-002 define shared contracts for separate derived models; remove Kind enum fields. Dependent DTO proposals no longer assume Kind; their exact type-specific selection remains TQ-05. Physical table mapping is not selected.
- Affected IDs: PM-001/002, relationships to PM-005/008; DTO-001/004/005/010; TQ-05.
- Draft 0.9 becomes Draft 0.10; full TRD approval remains outstanding.

### 2026-09-27 — One table per concrete entity

- Exact question: “Concrete tables only: AccountGroup, CategoryGroup, etc. Each table includes inherited fields such as Id, Name, and sync fields. No base-class tables.” versus “Base and derived tables”; “Is that what you mean?”
- Accepted answer: “Not base and derived. Each entity has own subset of fields”. Earlier direction: “Yes. We should use each entity in it's own table. Table per type”.
- Source: requesting user in this chat.
- Decision: use the concrete-entity table layout above; shared bases have no persistent tables/rows. This resolves the physical inheritance-layout question left open in Draft 0.10, without selecting ORM configuration or scalar mappings.
- Affected IDs: PM-001–PM-010; shared persistent-model contract.
- Draft 0.10 becomes Draft 0.11; full TRD approval remains outstanding.

### 2026-09-27 — Derived transaction-entry BaseAmount

- Exact question: “Keep it derived as `Amount × Rate`, rounded to four decimal places using midpoint-to-even?”
- Accepted answer: “yes”.
- Source: requesting user in this chat.
- Decision: PM-007 defines BaseAmount as a calculated, non-persistent value with the existing BR-018 per-entry rounding rule. Remove the persistence-choice ambiguity from TQ-01 and align DTO entry shape E.
- Affected IDs: PM-007; DTO-009 entry shape E and consumers DTO-014; OP-027/031/037; TQ-01.
- Draft 0.11 becomes Draft 0.12; full TRD approval remains outstanding.

### 2026-09-27 — Transaction state values and draft save boundary

- Exact clarification question: “Should users now be allowed to save drafts with zero or one entry?”
- Accepted answer: “You are right, User cannot save transaction where enties.amount < 2. Don't need to change BRD”. In context, this confirms entry count below two remains unsavable.
- Source: requesting user in this chat, following the proposed values Draft = 1, Planned = 2, Confirmed = 3 and the instruction to reserve Planned for the future.
- Decision: PM-006 defines the enum representation and current save boundary. Confirmed maps to BRD active; Planned is reserved without first-release workflow; drafts retain all mandatory save constraints except balance. BRD unchanged.
- Affected IDs: PM-006/007; DTO-009; OP-027/031/037; UC-005-01–UC-005-03.
- Draft 0.12 becomes Draft 0.13; full TRD approval remains outstanding.

### 2026-09-27 — Undefined transaction state

- Exact question: “keep `NoValid = 0` as an unset value that cannot be saved, or rename it `Undefined = 0`?”
- Accepted answer: “`Undefined = 0`”.
- Source: requesting user in this chat.
- Decision: PM-006 names the unset value Undefined = 0; it cannot be a persisted transaction state. Existing Draft/Planned/Confirmed rules remain unchanged.
- Affected IDs: PM-006; DTO-009; OP-027.
- Draft 0.13 becomes Draft 0.14; full TRD approval remains outstanding.

### 2026-09-27 — Persistent entry ordering

- Exact question: “Should entry order survive saving and synchronization? If yes, I recommend storing Position.”
- Accepted answer: “Yes. We heed Position property in entries.”
- Source: requesting user in this chat.
- Decision: both TransactionEntry and TemplateEntry persist Position within their parent; save/load and aggregate synchronization preserve order. Numeric convention remains TQ-11; exact DTO serialization remains TQ-05.
- Affected IDs: PM-007/009; DTO-009/011; OP-027/033; TQ-05/TQ-11.
- Draft 0.14 becomes Draft 0.15; full TRD approval remains outstanding.

### 2026-09-27 — Consecutive entry positions, separate from catalog ordering

- Exact proposal: “Recalculate only when saving an edited collection; preserve positions during sync. Use that rule?” Consecutive integer positions were proposed as 0..N-1.
- Accepted answer: “Oh. You are talking about entrires. I though you were tacking about order of element in the group. I totally agree with entries in Template and Transaction. But I an not sure about elements in group”.
- Source: requesting user in this chat.
- Decision: apply the shared entry-order rule in PM-007 to both entry models. No catalog ordering strategy is selected by this answer.
- Affected IDs: PM-007/009; OP-027/033; TQ-11.
- Draft 0.15 becomes Draft 0.16; full TRD approval remains outstanding.

### 2026-09-27 — Synchronized catalog element ordering

- Exact question: “should catalog ordering synchronize across devices, or remain a local display preference?”
- Accepted answer: “Yes. Ordering should be the same for all devices”.
- Source: requesting user in this chat, discussing elements within groups.
- Decision: record shared synchronization scope above; representation and conflict/renumbering details remain TQ-12. No numbering strategy is inferred.
- Affected IDs: PM-002/005/008; TQ-12; shared persistent-model contract.
- Draft 0.16 becomes Draft 0.17; full TRD approval remains outstanding.

### 2026-09-27 — Separate catalog ordering merge

- Exact proposal: “preserving priority order [A, C], appending missing elements deterministically, then assigning consecutive integer Order values: [A, C, B]. Equal numeric order values would not mean duplicate entities.”
- Accepted answer: “agree”.
- Source: requesting user in this chat, following the instruction to synchronize Order separately, use priority database order and normalize collections with missing/duplicate positions.
- Decision: replace the earlier open ordering section with the separate ordering contract above; normalize after accepted membership merge and prevent order maintenance from overwriting content. Exact tie-breakers and order tracking remain open, not inferred approvals.
- Affected IDs: PM-002/005/008; shared tracking contract; UC-009-04; OP-043; TQ-12/TQ-04.
- Draft 0.17 becomes Draft 0.18; BRD alignment and full TRD approval remain outstanding.

### 2026-09-27 — GUID tie-breaks for catalog ordering

- Exact proposal: “Equal Order values in the priority collection: sort those elements by GUID ascending” and “Multiple elements missing from the priority collection: append them in GUID ascending order”; all devices use the same comparison rule.
- Accepted answer: “agree”.
- Source: requesting user in this chat, after confirming the two uses of GUID ordering.
- Decision: apply GUID ascending only to equal priority Order values and the appended missing-member list, as defined in the separate ordering contract. Canonical comparison representation remains open in TQ-12.
- Affected IDs: PM-002/005/008; OP-043; TQ-12.
- Draft 0.18 becomes Draft 0.19; full TRD approval remains outstanding.

### 2026-09-27 — Catalog Order integer type and range

- Exact question: “use Order: int32, numbered 0..N-1 within each group after normalization?”
- Accepted answer: “yes”.
- Source: requesting user in this chat.
- Decision: the shared catalog ordering contract defines required Order as int32 with consecutive zero-based values per group after normalization; prior merge and tie-break rules remain unchanged.
- Affected IDs: PM-002/005/008; OP-043; TQ-12.
- Draft 0.19 becomes Draft 0.20; full TRD approval remains outstanding.

### 2026-09-28 — Independent subgroup and element sequences

- Exact question: “Do you mean child groups and elements have separate ordering sequences within a parent—each 0..N−1—but both use the same separate-from-content sync rules?”
- Accepted answer: “use cannot see mix with subgroups and elements. So we should ordering separately subgroups 0..N and elements 0...N”.
- Source: requesting user in this chat.
- Decision: apply the shared ordering contract independently to direct subgroups and direct elements; no mixed list or shared index space. Preserve the previously accepted zero-based consecutive convention, using each collection's own count.
- Affected IDs: PM-001/002/005/008; OP-043; TQ-12.
- Draft 0.20 becomes Draft 0.21; full TRD approval remains outstanding.

### 2026-09-28 — Currency catalog ordering

- Exact question: “should currencies also have manual ordering with the same sync rules? Your Currency model already has Order.”
- Accepted answer: “Yes”.
- Source: requesting user in this chat.
- Decision: extend the shared catalog ordering contract to Currency, with its own dataset-wide zero-based int32 sequence and ordering synchronization separate from content. CurrencyRate ordering is not changed.
- Affected IDs: PM-003; currency DTO/mutation and sync contracts; OP-043; TQ-12.
- Draft 0.21 becomes Draft 0.22; full TRD approval remains outstanding.

### 2026-09-28 — Per-entity modification flags and deletion normalization

- Exact closing question: “I recommend normalizing locally after deletion and flagging the shifted elements. Agree?”
- Accepted answer: “agree”.
- Source: requesting user in this chat, following agreement to track reordered members individually with ModificationType flags and to prefer modified Local order regardless of content priority.
- Decision: replace IsModified with None=0, Content=1, Order=2 flags; record creation, reorder, movement and deletion-normalization rules in the shared contract. Supersede unconditional configured-priority ordering. Partial-sequence reconciliation remains explicitly unresolved in TQ-12.
- Affected IDs: shared tracking contract; PM-001–PM-006/008/010/011; catalog order PM-001/002/003/005/008; OP-043; TQ-04/TQ-12.
- Draft 0.22 becomes Draft 0.23; full TRD approval remains outstanding.

### 2026-09-28 — Reconcile concurrent catalog ordering

- Exact question: “when Local and Master ordering changes combine, accept sorting by merged Order, then GUID, followed by renumbering—even if this slightly changes the intended placement?”
- Accepted answer: “yes”.
- Source: requesting user in this chat.
- Decision: the shared ordering contract now defines sorting and normalization after per-member Local/Master Order selection. Concurrent placement shifts are acceptable. Canonical GUID comparison and transport remain unresolved.
- Affected IDs: PM-001/002/003/005/008; OP-043; TQ-12.
- Draft 0.23 becomes Draft 0.24; full TRD approval remains outstanding.

### 2026-09-28 — Canonical GUID ordering comparison

- Exact question: “for identical GUID comparison everywhere, compare canonical lowercase GUID strings ordinally—no culture-dependent sorting?”
- Accepted answer: “correct”.
- Source: requesting user in this chat.
- Decision: apply the shared canonical lowercase GUID string/ordinal ascending comparison contract to ordering tie-breaks and appended members across Master and all Locals. Physical identifier storage remains unaffected.
- Affected IDs: PM-001/002/003/005/008; OP-043; TQ-12.
- Draft 0.24 becomes Draft 0.25; full TRD approval remains outstanding.

### 2026-09-28 — Order-only changes require synchronization

- Exact question: “Should Order alone mark the database as having changes to synchronize?”
- Accepted answer: “Yes”.
- Source: requesting user in this chat; preceding input: “We can add "Currency reordering" to the report”.
- Decision: ModificationType != None indicates pending local synchronization work, including Order alone. Record the requested report label while retaining received-change reporting scope; exact report representation remains TQ-08.
- Affected IDs: shared ordering contract; UC-009-05; OP-043/050; DTO-019/024; TQ-04/TQ-08/TQ-12.
- Draft 0.25 becomes Draft 0.26; full TRD approval remains outstanding.

### 2026-09-28 — Single currency-reordering report message

- Exact question: “show Currency reordering once per sync when received currency order changed, rather than counting every renumbered currency?”
- Accepted answer: “yes.” Additional direction: “Generally in the future we can add something like Reordering elements in group {name of group}. We can put this single time in the report if any element is gotten new Order. But this is in the future”.
- Source: requesting user in this chat.
- Decision: one Currency reordering message per report when received currency Order changes; group-specific reordering messages are future work, not current-release requirements. Detailed report count derivation remains TQ-08.
- Affected IDs: DTO-024; OP-050; UC-012-01; TQ-08.
- Draft 0.26 becomes Draft 0.27; full TRD approval remains outstanding.

### 2026-09-28 — Rate lookup by device-local calendar date

- Confirmed explanation: UTC transaction storage; date-only currency rates; default/Restore Rate lookup by transaction date in current UI/device timezone; report calendar boundaries converted to UTC instants.
- Accepted answer: “agree. Make corrections”.
- Source: requesting user in this chat, explicitly authorizing BRD and TRD alignment after the UTC+8 example.
- Decision: correct PM-004 and OP-030, retain stored entry rate independence and add the January 1 example. BRD is controlled Draft 0.33; prior 0.32 approval does not cover it.
- Affected IDs: PM-004/006/007; UC-004-05; DTO-007/009/012; OP-030/034/037; TQ-05.
- Draft 0.27 becomes Draft 0.28; full-version approval remains outstanding.

### 2026-09-28 — Initial-rate date constant and derived marker

- Proposal: fixed initial-rate date, derived IsInitial, ordinary dates from 2001-01-01, hidden immutable initial date and non-deletable initial rate.
- Accepted correction: “Initial day rate. Let's make it 01-01-1970 or something else. SqLite doesn't support 0001-01-01. Maybe we should put this value into constants. All others statements are OK”.
- Source: requesting user in this chat. Use the explicitly suggested 1970-01-01 date as the shared constant.
- Decision: PM-004 defines the constant and derived marker. The selected date is an application convention, not a SQLite minimum-date constraint: SQLite documents date-function support from 0000-01-01 through 9999-12-31 (https://www.sqlite.org/lang_datefunc.html).
- Affected IDs: PM-004; DTO-007; OP-017/019/020; TQ-01.
- Draft 0.28 becomes Draft 0.29; full TRD approval remains outstanding.

### 2026-09-28 — Remove CurrencyLocked; currency immutable after creation

- Exact question: “Does closes the creating dialog mean successfully saves the new account? Canceling would create nothing.”
- Accepted answer: “yes”.
- Source: requesting user in this chat, following the explicit request to remove CurrencyLocked.
- Decision: PM-005 and DTO-008 no longer contain CurrencyLocked. Currency is editable before first successful account save only; transaction/template use no longer establishes a lock. Related mutation/sync contracts now preserve this invariant. BRD aligned as Draft 0.34.
- Affected IDs: PM-005/009; DTO-008; UC-004-07/006-01; OP-021/022/027/033/035/043; TQ-02.
- Draft 0.29 becomes Draft 0.30; full-version approval remains outstanding.

### 2026-09-28 — Template Description mirrors Name on each save

- Exact question: “Should the app copy Name → Description on every template save, including renaming, or only when creating the template?”
- Accepted answer: “every”.
- Source: requesting user in this chat, after choosing both Description and Comment with Description hidden in version 1.
- Decision: PM-008 persists hidden Description and visible optional Comment. Every template save copies final Name to Description; applying a template continues to copy Comment to the transaction. BRD aligned as Draft 0.35.
- Affected IDs: PM-008; DTO-011; UC-006-01; OP-033/034/036.
- Draft 0.30 becomes Draft 0.31; full-version approval remains outstanding.

### 2026-09-28 — Description and Comment semantics

- Exact question: “Keep a comment on each rate, for notes such as bank exchange rate or manual estimate, separate from the currency's own comment?”
- Accepted answer: “yes”, with clarification that Description is a mandatory long name for groups/elements and Rate, Template and Transaction comments are optional.
- Source: requesting user in this chat.
- Decision: add optional CurrencyRate.Comment in PM-004 and DTO-007; document common Description/Comment semantics without changing hidden Template.Description behavior. BRD aligned as Draft 0.36.
- Affected IDs: PM-001/002/004/005/006/008; DTO-007; OP-017/019.
- Draft 0.31 becomes Draft 0.32; full-version approval remains outstanding.

### 2026-09-28 — Simplified visible text fields

- Accepted direction: mandatory Name, optional Description, remove Comment; replace rate Comment with Description. Transaction replacement and Template.Description-to-Transaction.Description copying confirmed by “yes”; visibility clarified as “no hidden”.
- Source: requesting user in this chat.
- Decision: align schemas, DTO nullability, save validation and copy operations with BRD-009/022. Template.Description is visible and independent; no automatic Name copy. Historic clarification entries are retained as superseded provenance.
- Affected IDs: PM-001–PM-006/008; DTO-004–DTO-009/011; UC-003/004/005/006; OP-006/010/022/029/033/034/036.
- Draft 0.32 becomes Draft 0.33; BRD aligned as Draft 0.37; full-version approval remains outstanding.

### 2026-09-28 — Favorite content flag

- Exact question: “Should favorites synchronize across devices as ordinary content changes, using ModificationType.Content and the configured conflict priority?”
- Accepted answer: “yes”, following the request to keep favorite flags and filtering for groups/elements in version 1.
- Source: requesting user in this chat.
- Decision: add the shared IsFavorite contract for PM-001/002/005/008. Track changes as Content, not Order. BRD aligned as Draft 0.38; remaining scope/default/filter details are explicit in TQ-13.
- Affected IDs: PM-001/002/005/008; BR-044 trace; TQ-05/13.
- Draft 0.33 becomes Draft 0.34; full-version approval remains outstanding.

### 2026-09-28 — Currency favorites

- Exact question: include currencies in favorites too? Your Currency model already has IsFavorite.
- Accepted answer: yes.
- Source: requesting user in this chat.
- Decision: currencies support favorites and filtering with the same ordinary Content synchronization and configured conflict-priority rules as groups/elements.
- Affected IDs: PM-003; currency DTOs/mutations; BR-044 trace; TQ-13.
- Draft 0.34 becomes Draft 0.35; full-version approval remains outstanding.

### 2026-09-28 — Favorite default

- Exact question: should IsFavorite default to false for newly created items?
- Accepted answer: yes.
- Source: requesting user in this chat.
- Decision: new favorite-capable items default to IsFavorite = false; existing favorite values and synchronization rules are unchanged.
- Affected IDs: PM-001/002/003/005/008; TQ-13.
- Draft 0.35 becomes Draft 0.36; full-version approval remains outstanding.

### 2026-09-28 — Root groups remain non-favorite

- Exact question: may users mark root groups as favorites, or should roots always remain non-favorites?
- Accepted answer: non favorite.
- Source: requesting user in this chat.
- Decision: all five root groups have IsFavorite fixed to false; the general favorites feature does not relax root protection.
- Affected IDs: PM-001; shared favorites contract; TQ-13.
- Draft 0.36 becomes Draft 0.37; full-version approval remains outstanding.

### 2026-09-28 — Ancestor paths in favorites filtering

- Exact question: when filtering favorites, show non-favorite parent groups only as navigation paths to favorite descendants? They would remain non-favorites.
- Accepted answer: yes.
- Source: requesting user in this chat.
- Decision: retain necessary ancestor paths without changing IsFavorite; do not treat navigation ancestors as favorite matches.
- Affected IDs: BR-044 trace; favorites contract; TQ-13.
- Draft 0.37 becomes Draft 0.38; full-version approval remains outstanding.

### 2026-09-28 — Favorites-only children

- Exact question: when opening a favorite group with the filter active, show only favorite descendants, or all its children?
- Accepted answer: only favorite.
- Source: requesting user in this chat.
- Decision: keep the filter active inside favorite groups; retain only favorite descendants and their necessary navigation ancestors, without inherited favorite status.
- Affected IDs: BR-044 trace; favorites contract; TQ-13.
- Draft 0.38 becomes Draft 0.39; full-version approval remains outstanding.

### 2026-09-28 — Immutable precision settings and balancing button

- Accepted sequence: separate APr/RPr; round each BaseAmount to APr; offer a base-currency balancing entry for any difference only when the user clicks Add balancing entry.
- Final answer: configured at the creating. Set in System config. User cannot change them. So user cannot change Base currency, APr, RPr.
- Source: requesting user in this chat.
- Decision: record creation-time immutable settings and the explicit balancing action; prior fixed-four-place/no-assisted-adjustment rules are superseded. Precision ranges/defaults, balancing-account configuration details and physical scaling remain unresolved.
- Affected IDs: PM-004/007/009/011; OP-003/027/042; TQ-01/05; BR-017/018.
- TRD Draft 0.39 becomes 0.40; full-version approval remains outstanding.

### 2026-09-28 — Precision bounds and defaults

- Exact question: what allowed ranges and defaults should APr and RPr have?
- Accepted answer: 0-4. ARr - 2 default, RPr - 4 default. ARr is interpreted as APr in context.
- Source: requesting user in this chat.
- Decision: both precisions accept integer values 0 through 4 inclusive; APr defaults to 2 and RPr defaults to 4. Creation-time immutability remains unchanged.
- Affected IDs: PM-011; TQ-01; creation/configuration contracts.
- TRD 0.40 becomes Draft 0.41; full-version approval remains outstanding.

### 2026-09-28 — Display precision and SQLite scaling

- Exact question: remove DisplayDecimalPlaces and display amounts using APr and rates using RPr?
- Accepted answer: Yes. And for SqLite we use 4 digits scale.
- Source: requesting user in this chat, following scaled-integer SQLite storage discussion.
- Decision: remove independent display precision; fixed SQLite INTEGER scaling is 10,000 for Amount/Rate regardless of APr/RPr. Calculation rounding remains governed by APr/RPr; BaseAmount stays derived.
- Affected IDs: PM-004/007/009/011; DTO-015; TQ-01.
- TRD 0.41 becomes Draft 0.42; full-version approval remains outstanding.

### 2026-09-28 — Shared balancing-account setting

- Exact question: store the balancing-account selection in System config, shared across devices?
- Accepted answer: yes.
- Source: requesting user in this chat.
- Decision: the base-currency balancing-account selection belongs to synchronized System configuration. Selection/default and unavailable-account behavior remain unresolved.
- Affected IDs: PM-011; DTO-015; TQ-05; balancing action contract.
- TRD 0.42 becomes Draft 0.43; full-version approval remains outstanding.

### 2026-09-28 — Initialize rebalancing account and handle its deletion

- User direction: create five roots plus one rebalancing account in the root group during initialization; if deleted, explain that automatic rebalancing cannot proceed and ask the user to choose a rebalancing account in Settings.
- Source: requesting user in this chat; replaces the suggestion to start with an empty selection.
- Decision: create/select an ordinary base-currency account in Account root; missing/deleted account blocks the assisted action without modifying the transaction and displays the Settings guidance. Ordinary reference-based deletion protection remains.
- Affected IDs: PM-005/011; UC-001-03; OP-003/023/042; balancing action; TQ-05.
- TRD 0.43 becomes Draft 0.44; full-version approval remains outstanding.

### 2026-09-29 — Initial rebalancing account name

- Question: use "Rebalancing" as its initial name?
- User answer: "yes".
- Decision: the base-currency account created in the Account root during initialization has initial Name = Rebalancing.
- TRD 0.44 becomes Draft 0.45. Full-version approval remains outstanding.

### 2026-09-29 — Nullable balancing-account selection

- Question: Next: I suggest nullable `BalancingAccountId`. When the selected account is deleted, clear it to `null`. The user selects a replacement in Settings. Agree?
- User answer: agree. Is `BalancingAccountId` property of SystemConfig?
- Source: requesting user in this clarification conversation.
- Decision: nullable GUID selection belongs to synchronized SystemConfiguration; clear it on deletion of the selected account.
- Affected IDs: PM-011; TQ-05.
- TRD 0.45 becomes Draft 0.46; full-version approval remains outstanding.

### 2026-09-29 — Base currency in SystemConfiguration

- Question: Next: `BaseCurrencyId` placement is still marked as proposed. I recommend storing it in `SystemConfig`, alongside `APr`, `RPr`, and `BalancingAccountId`. Required GUID, selected during initialization, then immutable. Agree?
- User answer: Obviously.
- Source: requesting user in this clarification conversation.
- Decision: confirm required GUID BaseCurrencyId in SystemConfiguration, selected during initialization and immutable afterward.
- Affected ID: PM-011.
- TRD 0.46 becomes Draft 0.47; full-version approval remains outstanding.

### 2026-09-29 — Derive default account-name format

- Question: Next: account-name format. We already store component order and separator. I suggest deriving `DefaultAccountName` from those settings instead of storing a duplicate format string. Agree?
- User answer: Yes. Of course. We should store some kind of `DefaultAccountNameOrder` and `DefaultAccountNameSepatator`.
- Source: requesting user in this clarification conversation.
- Decision: store order and separator; derive the format. Normalize the spelling to DefaultAccountNameSeparator.
- Affected IDs: PM-012; DTO-015 (proposed field names aligned); TQ-01.
- TRD 0.47 becomes Draft 0.48; full-version approval remains outstanding.

### 2026-09-29 — Account-name order enum

- Question: Next: represent the order as an enum with six values, one for each permutation of Correspondent, Category, and Project?
- User answer: agree
- Source: requesting user in this clarification conversation.
- Decision: DefaultAccountNameOrder is an enum with exactly six permutation values; retain the existing Correspondent,Category,Project default. Numeric assignments remain unresolved.
- Affected ID: PM-012.
- TRD 0.48 becomes Draft 0.49; full-version approval remains outstanding.

### 2026-09-29 — DatasetKey naming and representation

- Source: requesting user in this clarification conversation.
- User direction: `SystemConfig.DatasetKey` as Guid.ToString(). Use Id as primary key, {Entity}Id as foreign key, and another suffix, preferably Key, for other identifiers.
- Decision: record this explicit naming/type correction; DatasetKey is a string, not the SystemConfiguration primary key. Align corresponding dataset identifier names/types in proposed schemas. The earlier proposal to generate once, preserve across copies and reject mismatches is not treated as accepted by this correction.
- Affected IDs: PM-011/013/014/016; DTO-017; TQ-02.
- TRD 0.49 becomes Draft 0.50; full-version approval remains outstanding.

### 2026-09-29 — DatasetKey lifecycle

- Question: For its lifecycle: generate once during initialization, preserve across Master/Local copies, and reject sync between different dataset keys. Agree?
- User answer: Agree.
- Source: requesting user in this clarification conversation.
- Decision: confirm DatasetKey initialization, preservation and mismatched-dataset rejection.
- Affected IDs: PM-011; TQ-02.
- TRD 0.50 becomes Draft 0.51; full-version approval remains outstanding.

### 2026-09-29 — LocalCopyKey identity and lifecycle

- Question: Next: identity of a Local database copy. I suggest `LocalCopyKey`, stored in `LocalConfig` and registered on Master: string generated with `Guid.NewGuid().ToString()`; created when registering a new Local copy; preserved when sync replaces its database; a fresh installation gets a new key. Agree?
- User answer: agree
- Source: requesting user in this clarification conversation.
- Decision: confirm LocalCopyKey name, string representation, placement and lifecycle. Align corresponding proposed DTO fields without approving their complete shapes.
- Affected IDs: PM-012/014/015; DTO-016/017/019/020/022/023.
- TRD 0.51 becomes Draft 0.52; full-version approval remains outstanding.

### 2026-09-29 — Master, Local and synchronization key names

- Question: Next: use `SyncKey` for a synchronization operation, also generated with `Guid.NewGuid().ToString()`. Reuse it for retries of that operation; generate a new key for the next operation. This prevents a retry from applying changes twice. Agree?
- User answer: Agree. But let's slightly rename: MasterDatasetKey, LocalDatasetKey, SyncKey.
- Source: requesting user in this clarification conversation.
- Decision: rename DatasetKey to MasterDatasetKey and LocalCopyKey to LocalDatasetKey, preserving their accepted placement and lifecycle; confirm SyncKey as a generated GUID string reused for retries of the same operation. Align active schema and prose references; retain historical clarification logs. Proposed DTO shapes and detailed durable sync protocol remain unresolved.
- Affected IDs: PM-011–016; DTO-016–020/022–024; synchronization and recovery contracts.
- TRD 0.52 becomes Draft 0.53; full-version approval remains outstanding.

### 2026-09-30 — Global revision per accepted delta batch

- User direction: use one incrementing merge revision for all entities changed in that merge; new A, edited B and deleted C all receive revision 16 when the previous merge revision was 15.
- Question: I recommend one revision per newly accepted delta batch (`SyncKey`), rather than one per HTTP request containing several batches. Retrying an already accepted batch does not allocate another revision. Is that what you mean by each merge?
- User answer: >>I recommend one revision per newly accepted delta batch — Totally agree
- Source: requesting user in this clarification conversation.
- Decision: replace per-entity increments with global per-batch revision allocation, preserving entity revision comparison and independent snapshot Version.
- Affected IDs: shared tracking contract PM-001–006/008/010/011; PM-015; OP-043; TQ-04.
- TRD 0.53 becomes Draft 0.54; full-version approval remains outstanding.

### 2026-09-30 — Same-Local content-conflict priority

- Question: Next: confirm your priority rule—if the entity current revision came from the same `LocalDatasetKey`, incoming content wins despite a revision mismatch; otherwise, use configured priority?
- User answer: Confirm
- Source: requesting user in this clarification conversation.
- Decision: activate the same-Local exception using the source of the current entity revision in the accepted batch mapping; retain business validation and independent Order handling.
- Affected IDs: shared tracking contract PM-001–006/008/010/011; PM-015; OP-043; TQ-04. BRD priority wording requires downstream alignment.
- TRD 0.54 becomes Draft 0.55; full-version approval remains outstanding.

### 2026-09-30 — Zero revision for submitted creation

- Proposal: EditRevision null means new/never submitted; 0 means creation submitted with unknown Master revision; positive means a known Master revision. Atomically save the outgoing creation batch and set the local row to 0 before sending; preserve 0 after failure and use soft deletion until the outcome is known.
- Question: Shall we adopt this?
- User answer: Yes. Adopt
- Source: requesting user in this clarification conversation, following the requirement that later batches edit or soft-delete an entity possibly present on Master.
- Decision: adopt the three states and durable pre-send transition; preserve creation semantics in the original batch and process later edits/deletions in batch order.
- Affected IDs: shared tracking contract PM-001–006/008/010/011; PM-015; OP-043; TQ-04.
- TRD 0.55 becomes Draft 0.56; full-version approval remains outstanding.

### 2026-09-30 — Clear captured flags when saving the batch

- Question: Once changes are saved in a delta batch, clear their local ModificationType flags in the same local transaction. The saved batch remains pending until successful sync. Later edits set the flags again, so the next batch contains only newer changes. Sync is needed when queued batches exist or any modification flags are set. Agree?
- User answer: Agree
- Source: requesting user in this clarification conversation.
- Decision: adopt atomic batch capture and captured-flag clearing; use queued batches OR uncaptured flags for pending-sync detection. Supersede clearing only after installation. Updated 2026-10-01: also include new entities with EditRevision null; creation initializes ModificationType to None.
- Affected IDs: shared tracking/order contracts; PM-015; OP-043; TQ-04/TQ-12.
- TRD 0.56 becomes Draft 0.57; full-version approval remains outstanding.

### 2026-09-30 — Unified snapshot Revision and field names

- User direction: use EditRevision / DeleteRevision; define Revision in BRD or TRD and check assignment rules. EditRevision null (new) or 0 (unknown Master revision) is set on Local; >=1 is assigned by Master. DeleteRevision null (alive) is set on both, 0 (soft deletion) on Local, >=1 on Master.
- Source: requesting user, following agreement that each accepted batch produces a snapshot.
- Decision: define one snapshot Revision counter; rename DeleteVersion to DeleteRevision throughout active contracts. Clarify that Local can copy positive values from Master, that ordinary edits retain known revisions, and that accepted deletion sets both fields to the same Revision. Preserve historical logs.
- Affected IDs: shared tracking and snapshot contracts; PM-001–016; OP-043–049.
- TRD 0.57 becomes Draft 0.58; full-version approval remains outstanding.

### 2026-09-30 — Code names, Report and Currency description

- User direction: remove Description from Currency; rename SavedReport to Report; use the existing code names Date, DateTime, AmountPrecision and RatePrecision; fix TRD and add an explanation.
- Source: requesting user in the persistent-model review chat, 2026-09-30.
- Decision: apply the requested names throughout active model and corresponding DTO contracts; preserve date/UTC and precision semantics. Remove Currency.Description from PM-003, DTO-006 and currency editing; keep CurrencyRate.Description. PM-010/DTO-013 become Report/ReportInfo without changing their purpose or stable IDs.
- BRD impact: BRD 0.49 BR-009/BR-013 still mention currency descriptions and need alignment before full approval. No BRD or code change is included in this TRD-only correction.
- Affected IDs: PM-003/004/006/010/011; DTO-006/007/009/013/015; UC-004-03; OP-016/038 and shared precision/report references.
- TRD 0.58 becomes Draft 0.59; full-version approval remains outstanding. Historical clarification records remain unchanged.

### 2026-09-30 — SnapshotRevision naming

- User direction: rename AcknowledgedVersion to SnapshotRevision, following confirmation that it identifies the last successfully installed snapshot and maps to C# long.
- Source: requesting user in the persistent-model review chat, 2026-09-30.
- Decision: use SnapshotRevision in all active contracts, including LocalConfiguration (PM-012), LocalRegistration (PM-014), snapshot acknowledgement and deletion-marker retention rules. Type remains required int64 (C# long), initially 0. Local records successful installation; Master advances its per-Local value only after installation confirmation. This is not the latest published Master revision unless that snapshot has been installed and acknowledged.
- Other snapshot fields (Version, PublishedVersion, InstalledVersion) retain their existing names. Historical clarification entries retain the former name.
- TRD 0.59 becomes Draft 0.60; full-version approval remains outstanding.

### 2026-09-30 — Local conflict default and Report.Json

- User direction: make ConflictPriority.Local the default; rename DefinitionJson to Json.
- Source: requesting user in the persistent-model review chat, 2026-09-30.
- Decision: PM-012 defaults ConflictPriority to Local, matching LocalConfig. PM-010 uses Json for its required JSON instructions string, matching Report. Report behavior, field type/nullability and stable IDs remain unchanged.
- BRD impact: BRD 0.49 BR-029 still states default Master; this user decision supersedes that default for the revised TRD. BRD alignment remains outstanding before full approval.
- Affected IDs: PM-010/012; configuration default under DTO-015 and OP-041/042.
- TRD 0.60 becomes Draft 0.61; full-version approval remains outstanding. Historical clarification entries remain unchanged.

### 2026-09-30 — Configuration singleton identities

- Question: should each configuration row receive a generated GUID at creation and retain it through database replacement, with SystemConfig.Id shared across copies and LocalConfig.Id remaining local?
- Accepted answer: app must have a single SystemConfig and single LocalConfig; SystemConfig.Id is generated on Master and the app merges SystemConfig; LocalConfig.Id is generated on Local and the app does not merge LocalConfig.
- Source: requesting user in the persistent-model clarification chat, 2026-09-30.
- Decision: record required GUID Id fields, singleton cardinality and generation authority in PM-011/012; retain their identities under the existing synchronization/replacement lifecycles. Close configuration singleton-key choices in TQ-02. Other concurrency and mutation questions remain open.
- Affected IDs: PM-011/012; TQ-02; Data and Integration Requirements.
- TRD 0.61 becomes Draft 0.62; full-version approval remains outstanding.

### 2026-09-30 — Single-application local editing

- Question: can two editors modify the same item simultaneously on one device, or does the app allow only one editor at a time?
- Accepted answer: one user per database and one app; external SQLite edits through another editor are the user's responsibility.
- Source: requesting user in the persistent-model clarification chat, 2026-09-30.
- Decision: no separate local optimistic-concurrency token or expected-revision check. Remove proposed expected-revision fields from DTO-003/010 and the stale-local-revision error. External concurrent database modifications are unsupported. Keep cross-device sync conflict handling, transaction integrity, recovery and the existing editing block during sync/wait.
- Affected IDs: PM-001–012; DTO-003/010; local operation profiles and error contracts; TQ-02.
- TRD 0.62 becomes Draft 0.63; full-version approval remains outstanding.

### 2026-09-30 — Confirm enum names and numeric assignments

- Question: use the existing enum numeric values in code as the definitive TRD values?
- Accepted answer: yes, for Business.Models/Enums; record the values in TRD, check the rename DefaultAccountNameOrder to AccountNameOrder and the addition of Undefined = 0.
- Source: requesting user in this clarification chat; inspected all five enum files and LocalConfig on 2026-09-30.
- Decision: record all five enums in the confirmed enum table. Rename the active PM-012 and DTO-015 property to AccountNameOrder, matching LocalConfig. Close the unresolved numeric assignments. Keep current defaults and reserved/unset meanings; preserve historical wording in earlier clarification entries.
- Affected IDs: PM-006/012; shared tracking; DTO-009/015 and other projections using these enums.
- TRD 0.63 becomes Draft 0.64; full-version approval remains outstanding.

### 2026-09-30 — Separate reporting clarification from edit and sync work

- Question: should Report.Json include a format version, for example Version = 1?
- User direction: discuss reporting later as a standalone feature; the current three properties are enough; now identify issues in edit mode and synchronization.
- Decision: leave report format details for a separate discussion. Keep Id, Name and Json with existing shared sync tracking; do not add a JSON format-version requirement. Continue clarification of edit and sync contracts. No reporting behavior is removed or marked fully approved.
- Source: requesting user in this clarification chat, 2026-09-30.
- Affected IDs: PM-010; DTO-012/013; reporting portion of TQ-05/TQ-06.
- TRD 0.64 becomes Draft 0.65; full-version approval remains outstanding.

### 2026-09-30 — Separate actions save entity changes with sync flags

- Clarification: drag-and-drop reorder, add, edit and setFavorite are separate UI actions calling separate API functions; each function saves its result to SQLite.
- Exact follow-up question: should the IsFavorite change and ModificationType.Content flag save together, so a failure cannot save the favorite without its sync flag?
- Accepted answer: correct; set the favorite, combine Content into ModificationType, then update the entity through its repository.
- Source: requesting user in this clarification chat, 2026-09-30.
- Decision: entity content changes and applicable sync flags persist together within their individual API operation. Existing bits are preserved. This confirms the entity-and-flags boundary, not one transaction across separate UI actions; multi-row operation boundaries remain open.
- Affected IDs: shared L/W profile; favorite contract; PM-001/002/003/005/008; TQ-02.
- TRD 0.65 becomes Draft 0.66; full-version approval remains outstanding.

### 2026-10-01 — Atomic reorder save

- Exact question: should all rows changed by one reorder call save in one SQLite transaction, so failure leaves the previous order intact?
- Accepted answer: yes; the app updates each child row and then calls the unit of work once to accept changes.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: one reorder operation persists all changed Order values and applicable modification flags together. Failure rolls back the entire reorder. Row-by-row updates are preparation for the single commit, not independent commits. Existing Content flags remain set. This does not combine separate API actions.
- Affected IDs: shared catalog-order contract; PM-001/002/003/005/008; L/W profile; TQ-02.
- TRD 0.66 becomes Draft 0.67; full-version approval remains outstanding.

### 2026-10-01 — Entry replacement, rate upsert and category merge

- User directions: fix the remaining DTO Comment fields; transaction/template edits delete the old entries and create a full new set, generating IDs on add/edit; rate upsert finds by currency and date without an ID; category merge replaces CategoryA with CategoryB in all Accounts and deletes CategoryA. Missing API functions will be discussed after these topics.
- Source: requesting user in the service-interface review chat, 2026-10-01.
- Decision: entry row IDs remain persistence identities but are regenerated on aggregate replacement and are absent from entry DTOs. Existing parent identity and entry-order requirements remain. Rate upsert uses CurrencyId plus Date; it updates the matching row or creates one. Record category merge without inferring merge semantics for other entity types. TransactionParam and CurrencyRateParam use Description to match the existing text-field contract.
- Cross-artifact impact: BRD rate duplicate wording and category-merge scope need alignment before full approval; BRD is not revised here.
- Open: entry-order DTO representation, aggregate/category-merge multi-row atomicity, other CombineElements types and detailed rate deletion contract. Missing API coverage discussion is deferred until these topics are settled.
- Affected IDs: PM-002/004/007/009; DTO-007/009/011/027; OP-017/027/033/053; UC-004-05; TQ-02/05/10.
- TRD 0.67 becomes Draft 0.68; full-version approval remains outstanding. Earlier entry-identity decisions are superseded only as specified above.

### 2026-10-01 — CombineElements for all account classifications

- Question: does the same reference-replacement rule apply to merging Projects and Correspondents?
- Accepted answer: yes, for CombineElements; each Account has Correspondent, Category and Project, and the user can replace one element with another in all Accounts.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: extend the established source-to-destination replacement and source-deletion contract to all three classification types. Update only the matching account classification; preserve other classifications and account names. Retain OP-053 and DTO-027 identities, naming them CombineElements and ClassificationMerge. Account and Template merge behavior remains unconfirmed.
- Affected IDs: PM-002/005; DTO-027; OP-053; TQ-02/10.
- TRD 0.68 becomes Draft 0.69; full-version approval remains outstanding.

### 2026-10-01 — Replace account references within the same currency

- Question: should IAccountService.CombineElements support merging Accounts?
- Accepted answer: it substitutes one account with another in all TransactionEntries and TemplateEntries, but both accounts must have the same currency.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: record account-reference replacement and the same-currency precondition in PM-005 and OP-054. Apply existing entry-value/order and parent-aggregate tracking rules. This does not change the currencies of accounts or perform conversion. Source-account deletion after replacement is not inferred and remains an explicit question.
- Affected IDs: PM-005/006/007/008/009; DTO-028; OP-054; TQ-02/10.
- TRD 0.69 becomes Draft 0.70; full-version approval remains outstanding.

### 2026-10-01 — Delete source account after replacement

- Exact question: after replacement, should the source account be deleted, like the source classification?
- Accepted answer: yes.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: after replacing all source-account references in transaction and template entries, delete the source Account through the existing deletion/tracking lifecycle and retain the destination. Existing balancing-account deletion behavior continues to apply. Close the source-deletion question; atomicity and invalid/self-merge handling remain open.
- Affected IDs: PM-005/011; OP-054; TQ-10.
- TRD 0.70 becomes Draft 0.71; full-version approval remains outstanding.

### 2026-10-01 — Template CombineElements is unsupported

- Question: should template merging be supported, or should that operation be unavailable for templates?
- Accepted answer: the inherited function is a stub that throws NotSupportedException; the user will determine how to exclude it from ITemplateService.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: Template CombineElements is not a supported operation. Calls fail without changing data or sync flags. Close the Template merge-semantics question in TQ-10; no interface restructuring or implementation change is requested. TemplateGroup merging and Account replacement inside TemplateEntries remain separate supported behavior.
- Affected IDs: PM-008; OP-053 scope note; TQ-10.
- TRD 0.71 becomes Draft 0.72; full-version approval remains outstanding.

### 2026-10-01 — Same-identity merge returns without changes

- Exact question: if source and destination IDs are identical, should supported merge functions reject the call without changes?
- Accepted answer: simple return from the function without any exceptions.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: supported group, classification and account merge calls with equal IDs return immediately as a no-op, without mutations or synchronization-flag changes. Supersede the proposed self-merge rejection. Unsupported Template CombineElements behavior remains unchanged.
- Affected IDs: DTO-010/027/028; OP-007/053/054; shared operation profiles; TQ-10.
- TRD 0.72 becomes Draft 0.73; full-version approval remains outstanding.

### 2026-10-01 — One transaction per supported merge

- Exact question: for a real merge, should all reference replacements and source deletion commit together through one AcceptChanges call?
- Accepted answer: yes.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: each supported group, classification or account merge commits all affected rows, dependent changes, source deletion and applicable synchronization flags together. Failure rolls back the entire merge. Equal-ID calls remain no-ops without a commit. Other API actions are not combined into this transaction.
- Affected IDs: PM-001/002/005/006/008/011; OP-007/053/054; shared L/W profile; TQ-02.
- TRD 0.73 becomes Draft 0.74; full-version approval remains outstanding.

### 2026-10-01 — Entry DTO list order determines Position

- Exact question: for transaction/template entry DTOs, use their list order to assign Position = 0..N-1 on save, avoiding a separate order property in each input entry?
- Accepted answer: yes.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: list/array order defines the intended entry order. Save generates replacement rows with Position equal to each zero-based index; entry input DTOs need neither IDs nor Position/Order fields. Read projections preserve persisted Position order. Empty templates have no positions to assign. Close the entry-order representation question in TQ-05/TQ-11; synchronization still preserves the accepted whole aggregate and its order.
- Affected IDs: PM-007/009; DTO-009/011, nested E/T shapes; OP-027/033; TQ-05/11.
- TRD 0.74 becomes Draft 0.75; full-version approval remains outstanding.

### 2026-10-01 — Commit the complete local API action once

- Exact question: when editing a transaction/template, should deleting old entries, inserting replacements, and updating the parent sync flag commit together in one AcceptChanges?
- Accepted answer: yes; each function must use AcceptChanges at least once, and in the current app the user sees only one call per function.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: every successful state-changing local function persists its complete result; current actions use one commit boundary, including dependent rows and sync flags. Confirm whole-aggregate entry replacement and deletion boundaries. Existing no-op returns and unsupported/invalid calls do not commit; reads/previews remain non-mutating. Separate synchronization/setup durability stages retain their existing contracts.
- Affected IDs: shared L/W profile; OP-016/027/033 and other local mutations; TQ-02.
- TRD 0.75 becomes Draft 0.76; full-version approval remains outstanding.

### 2026-10-01 — Delete rates in a range, excluding the initial rate

- Clarification: deleting rates is a separate UI button/action and API call.
- Exact question: should that button delete one selected rate or all rates in a selected date range?
- Accepted answer: all rates, except initial.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: OP-020 selects by currency and date range and deletes all matching ordinary rates. Always exclude the initial rate without rejecting the range because it includes that row. Preserve stored entry rates. Use the existing deletion tracking and single-commit rule. Keep OP-020 identity, rename its logical operation to DeleteRates, and define proposed DTO-029 packaging for the existing selector fields.
- Open: inclusive/exclusive endpoints and reversed-range handling. No missing-API work is started.
- Affected IDs: UC-004-05; PM-004; DTO-003/029; OP-020; TQ-10.
- TRD 0.76 becomes Draft 0.77; full-version approval remains outstanding.

### 2026-10-01 — Inclusive rate-deletion dates

- Exact question: should both boundary dates be included, so October 1–5 also deletes rates dated October 1 and October 5?
- Accepted answer: yes.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: rate deletion selects FromDate <= Date <= ToDate and always excludes the initial rate. Equal endpoints select one calendar date. Reversed-range handling remains open.
- Affected IDs: PM-004; DTO-029; OP-020; TQ-10.
- TRD 0.77 becomes Draft 0.78; full-version approval remains outstanding.

### 2026-10-01 — Reject reversed rate-deletion ranges

- Exact question: if FromDate > ToDate, should the function return without changes or throw a validation exception?
- Accepted answer: throw exception.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: reject reversed rate-deletion ranges with a validation exception before deleting rows or changing sync metadata. No commit occurs. Keep inclusive endpoints, same-date selection and initial-rate exclusion unchanged; do not invent an exception class or code.
- Affected IDs: PM-004; DTO-029; OP-020; TQ-10.
- TRD 0.78 becomes Draft 0.79; full-version approval remains outstanding.

### 2026-10-01 — GetAllGroups operation name

- User direction: discuss missing functions one by one; agree to GetTree but name it GetAllGroups.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: confirm OP-005 and rename it GetAllGroups for each group type. Preserve its group-hierarchy meaning, root-once rule and stable operation ID. Exact DTO shape remains proposed; no service-interface implementation is included in this decision.
- Affected IDs: OP-005; SVC-002; DTO-001/002/004 references.
- TRD 0.79 becomes Draft 0.80; full-version approval remains outstanding.

### 2026-10-01 — Groups-only and groups-with-elements reads

- Prior accepted answer: GetAllGroups returns a flat list including the root, with ParentId and Order, and the UI builds the hierarchy.
- Proposal accepted: keep GetAllGroups for parent/destination selection; use GetAllGroupsWithElements for browsing and selecting Categories, Correspondents and Projects; remove the separate GetElements operation for these three catalogs.
- Accepted answer: agree.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: retain OP-005 as the groups-only read and revise OP-009 into the combined read, preserving its classification browsing purpose and existing use-case links. Add Order to the group projection and introduce proposed DTO-030 packaging for the combined result. Exact combined-result nesting is not inferred as approved. Account/Template reads are not changed by this decision.
- Affected IDs: OP-005/009; SVC-002/003; DTO-002/004/005/030; TQ-05.
- TRD 0.80 becomes Draft 0.81; full-version approval remains outstanding.

### 2026-10-01 — Combined group reads include Accounts and Templates

- Exact question: should GetAllGroupsWithElements also cover Accounts and Templates?
- Accepted answer: I think yes.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: extend OP-009 to all five catalog types. Each call returns one type's groups and corresponding elements. Extend the proposed DTO-030 item mappings to AccountParam / AccountInfo and TemplateParam / TemplateInfo. Do not change record mutation contracts. Combined-result packaging and retention of separate GetAccounts/GetTemplates remain open.
- Affected IDs: OP-005/009/021/032; DTO-008/011/030; TQ-05.
- TRD 0.81 becomes Draft 0.82; full-version approval remains outstanding.

### 2026-10-01 — Retire separate Account and Template list reads

- Exact question: can we remove separate GetAccounts and GetTemplates reads too, since their lists can come from the combined result?
- Accepted answer: yes.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: remove OP-021 and OP-032 from the active operation catalog and reserve their IDs as retired. Redirect use-case, DTO-consumer and traceability references to OP-009 GetAllGroupsWithElements. Preserve account projection content and template entry content/order in the combined result. No mutation operations are removed.
- Affected IDs: OP-009/021/032; DTO-001/002/008/011/030; BC-004/006; TQ-05.
- TRD 0.82 becomes Draft 0.83; full-version approval remains outstanding.

### 2026-10-01 — Confirm GetAvailableCurrencies

- Exact question: GetAvailableCurrencies returns the system currency catalog for adding currencies, one item per ISO code with Name and Symbol; keep this function?
- Accepted answer: yes.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: confirm OP-014 and its name. Preserve the previously confirmed system culture/region source, first-per-ISO deduplication and offline behavior. This is a read with no persistence; exact DTO packaging remains proposed.
- Affected IDs: OP-014; SVC-004; DTO-006 via DTO-002.
- TRD 0.83 becomes Draft 0.84; full-version approval remains outstanding.

### 2026-10-01 — Confirm GetAllCurrencies

- Exact question: GetAllCurrencies returns all currencies already added to this database, including the base currency, in Order sequence, replacing the name GetCurrencies; agree?
- Accepted answer: agree.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: rename OP-015 to GetAllCurrencies and confirm its all-currencies scope, inclusion of the base currency and ascending persisted Order. Preserve the operation ID and read-only behavior; exact DTO packaging remains proposed.
- Affected IDs: OP-015; SVC-004; DTO-001/002/006.
- TRD 0.84 becomes Draft 0.85; full-version approval remains outstanding.

### 2026-10-01 — Confirm GetRates scope and ordering

- Exact question: should GetRates return all rates for one currency, including its initial rate, sorted by Date descending?
- Accepted answer: I think yes.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: confirm OP-019 as a read of all rates for the selected currency, including the initial rate, in descending Date order. Preserve the initial-date hiding rule in the UI and read-only behavior. Exact selector DTO packaging remains proposed.
- Affected IDs: OP-019; SVC-004; DTO-001/002/007.
- TRD 0.85 becomes Draft 0.86; full-version approval remains outstanding.

### 2026-10-01 — Separate Local and System configuration services

- Question: keep PreviewDefaultName as a service function, generating an account name from selected classifications and Local naming settings without saving?
- Accepted answer: yes; create ILocalConfigService for this function and ISystemConfigService for similar functions.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: confirm OP-025 under SVC-009 LocalConfigService and introduce SVC-012 SystemConfigService with the user-selected interface names. Split the previous configuration service ownership: OP-041/042 cover Local, and proposed OP-055/056 cover System. Separate DTOs and exact read/write names remain to be discussed. No unspecified System helper is invented. OP-024 PreviewRestoredName ownership remains unchanged pending clarification.
- Scope: requirements/service-contract design only; no C# interface files are created in this discussion turn.
- Affected IDs: SVC-009/012; OP-025/041/042/055/056; DTO-015; TQ-05.
- TRD 0.86 becomes Draft 0.87; full-version approval remains outstanding.

### 2026-10-01 — One account default-name function

- Question: keep separate PreviewDefaultName and PreviewRestoredName functions, or use one function for both account creation and restoring a default name?
- Accepted answer: "So. We leave only single functions. Give the name GetDefaultName. And put this functions into IAccountService".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: OP-025 becomes IAccountService.GetDefaultName; retire OP-024 without reusing its ID. Both UI actions use the supplied classification selections and current Local naming settings to generate a name without saving. LocalConfigService and SystemConfigService retain their configuration responsibilities. This supersedes the previous placement of OP-025 in ILocalConfigService.
- Scope: TRD service-contract design; C# interfaces unchanged.
- Affected IDs: SVC-005/009; OP-024/025; DTO-003/008/026; UC-004-09; TQ-05.
- TRD 0.87 becomes Draft 0.88; full-version approval remains outstanding.

### 2026-10-01 — Filtered transaction reads

- Exact question: "Should it return transactions for a selected date range, with an optional account filter?"
- Accepted answer: "I think yes. We should return with appropriate filter by range. It will be performance hole if we return whole set".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: confirm OP-026 with a required date range and optional account filter; filter before loading and return complete entries for matching transactions. Pagination and result-size limits remain unresolved.
- Affected IDs: OP-026; DTO-001; TQ-09.
- TRD 0.88 becomes Draft 0.89; full-version approval remains outstanding.

### 2026-10-01 — Separate transaction read functions; no pagination in version 1

- Exact question: "Should GetTransactions support pagination, loading results in batches?"
- Accepted answer: "No in the first version." User additionally requested ITransactionService.GetTransactions, GetTransactionsByAccount, GetTransactionsByCategory, GetTransactionsByCorrespondent and GetTransactionsByProject, each filtered by range.
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: retain OP-026 for range-only reads; add OP-057–OP-060 for the four selected-element reads. All require date ranges and return complete matching transaction aggregates without pagination in version 1. This supersedes the optional account filter on OP-026. Exact DTO packaging and date-range boundary/validation details remain unresolved.
- Affected IDs: OP-026/057–060; DTO-001/002/009; BC-005; UC-005-01/03; FR-005; TQ-05/09.
- TRD 0.89 becomes Draft 0.90; full-version approval remains outstanding.

### 2026-10-01 — Transaction read date boundaries

- Exact question: "For the range: include both selected days in full, using the device timezone, and throw if From > To—agree?"
- Accepted answer: "yes".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: apply inclusive calendar dates in the current device timezone to all five transaction read functions; interpret UTC timestamps using the corresponding local-day boundaries. A reversed range throws a validation exception before querying. Reads do not save or call AcceptChanges.
- Affected IDs: OP-026/057–060; DTO-001.
- TRD 0.90 becomes Draft 0.91; full-version approval remains outstanding.

### 2026-10-01 — Duplicate transaction for editing

- Exact question: "Next: ITransactionService.DuplicateTransaction(id). Copies accounts, amounts, rates and description; sets date/time to now. Returns an unsaved transaction for editing. Saves only when the user presses Save. Agree?"
- Accepted answer: "yes".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: confirm OP-029 as preparation of an unsaved transaction for editing; preserve copied stored rates and entry order, set DateTime to now, and persist only through the normal transaction-add operation when Save is selected.
- Affected IDs: OP-029; DTO-003/009.
- TRD 0.91 becomes Draft 0.92; full-version approval remains outstanding.

### 2026-10-01 — Name the rate lookup GetRate

- Exact question: "Next: ITransactionService.RestoreRate(accountId, date). Returns the latest rate for the account’s currency on or before that date. UI puts it into the entry; database changes only on Save. Agree?"
- Accepted answer: "GetRate".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: rename OP-030 to ITransactionService.GetRate. Preserve the existing lookup behavior and stable operation ID; this naming correction introduces no persistence changes.
- Affected IDs: OP-030; DTO-026.
- TRD 0.92 becomes Draft 0.93; full-version approval remains outstanding.

### 2026-10-01 — Account balances for version 1

- Exact question: "Should your Accounts screen show balances, or only account names and properties?" Explanation: GetBalances calculates each account balance from confirmed transactions up to the selected day.
- Accepted answer: "I see. Yes we need it".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: confirm OP-031 for the Accounts screen in version 1, returning cumulative balances through the end of the selected date from Confirmed transactions. Keep detailed DTO shape and service ownership proposed; do not reopen deferred reporting.
- Affected IDs: OP-031; DTO-001/014; UC-005-06; TQ-05.
- TRD 0.93 becomes Draft 0.94; full-version approval remains outstanding.

### 2026-10-01 — Two balance functions in TransactionService

- Exact question: "Should GetBalances(date) belong to IAccountService, since it returns account balances?"
- Accepted answer: "I think to the TransactionService.2 functions GetBalancesForAllAcounts(date) GetBalanceForAccount(accountId, date)".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: keep both functions in ITransactionService. Rename OP-031 to GetBalancesForAllAccounts(date), correcting the spelling of Accounts, and add OP-061 GetBalanceForAccount(accountId, date). Preserve the confirmed cumulative calculation through the selected date from Confirmed transactions; results use AccountBalanceInfo.
- Affected IDs: OP-031/061; SVC-006; DTO-001/014; UC-005-06; BC-005; FR-005; TQ-05/10.
- TRD 0.94 becomes Draft 0.95; full-version approval remains outstanding.

### 2026-10-01 — Balance results in both currencies

- Exact question: "Should each result contain the balance in the account’s currency only, or also in the base currency?"
- Accepted answer: "in both".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: both OP-031 and OP-061 return an account-currency amount and a base-currency amount for each account. Apply the established sum of Amount and sum of per-entry rounded BaseAmount using stored entry rates; exact DTO packaging remains proposed.
- Affected IDs: OP-031/061; DTO-014; TQ-05.
- TRD 0.95 becomes Draft 0.96; full-version approval remains outstanding.

### 2026-10-01 — Unknown account in balance lookup

- Exact question: "If GetBalanceForAccount receives an unknown account ID, should it throw an exception?"
- Accepted answer: "yes".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: OP-061 throws an exception for an unknown accountId instead of returning a zero balance. Exception type/transport mapping remains proposed.
- Affected IDs: OP-061; TQ-10.
- TRD 0.96 becomes Draft 0.97; full-version approval remains outstanding.

### 2026-10-01 — Apply template into an unsaved transaction

- Exact question: "Next: ITemplateService.ApplyTemplate(templateId). Returns an unsaved transaction with template accounts, amounts and description, date/time set to now, and applicable rates. User edits it, then saves or cancels. Agree?"
- Accepted answer: "agree".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: confirm OP-034 under ITemplateService as preparation of an unsaved transaction, with DateTime set to now and applicable rates. Preserve entry order; Save uses normal transaction validation and persistence, while Cancel makes no changes.
- Affected IDs: OP-034; DTO-003/009; UC-006-02.
- TRD 0.97 becomes Draft 0.98; full-version approval remains outstanding.

### 2026-10-01 — Prepare template from a transaction

- Exact question: "Next: ITemplateService.FromTransaction(transactionId). Returns an unsaved template copied from a transaction: accounts, amounts and description. User chooses its name and group, then saves or cancels. Agree?"
- Accepted answer: "agree".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: confirm OP-036 under ITemplateService as preparation of an unsaved template. Preserve accounts, amounts, description and entry order; user supplies name/group and saves through the normal template-add operation or cancels without changes.
- Affected IDs: OP-036; DTO-003/011.
- TRD 0.98 becomes Draft 0.99; full-version approval remains outstanding.

### 2026-10-01 — Read the single Local configuration

- Exact question: "Next: ILocalConfigService.GetConfiguration(). Returns the single Local configuration for the settings screen. No ID parameter needed. Agree?"
- Accepted answer: "correct".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: confirm OP-041 name, ownership and parameterless read of the single Local configuration. Exact Local response DTO remains proposed.
- Affected IDs: OP-041; SVC-009; DTO-015; TQ-05.
- TRD 0.99 becomes Draft 0.100; full-version approval remains outstanding.

### 2026-10-01 — Save the single Local configuration

- Exact question: "Next: ILocalConfigService.SaveConfiguration(settings). Updates the single Local configuration, without an ID parameter. Validates settings and calls AcceptChanges once. These settings do not synchronize. Agree?"
- Accepted answer: "correct".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: confirm OP-042 name, ownership and update of the single Local configuration without an Id parameter. Validate settings and commit once under the established mutation/no-op rules; Local settings remain outside synchronization. Exact DTO shapes remain proposed.
- Affected IDs: OP-042; SVC-009; DTO-015; TQ-05.
- TRD 0.100 becomes Draft 0.101; full-version approval remains outstanding.

### 2026-10-01 — Matching System configuration functions

- Exact question: "Next: ISystemConfigService.GetConfiguration(). Returns the single System configuration. No ID parameter; saves nothing. Agree?"
- Accepted answer: "ISystemConfigService should contain the same 2 fucctions".
- Source: requesting user in this clarification chat, 2026-10-01.
- Decision: confirm ISystemConfigService.GetConfiguration() and SaveConfiguration(settings), matching the Local service function names and absence of an Id parameter. Retain established System-specific rules: synchronized settings, Master-generated identity, immutable base currency and precisions, and one commit with sync tracking for a successful state-changing save.
- Affected IDs: OP-055/056; SVC-012; DTO-015; TQ-05.
- TRD 0.101 becomes Draft 0.102; full-version approval remains outstanding.

### 2026-10-01 — Shared lightweight trees and account currency column

- Source: requesting user, this chat, 2026-10-01; current Business.Contracts tree records/interfaces reviewed in place.
- Accepted decision: all five trees share Name, Description and IsFavorite columns, with Order reflected only by row placement. Account tree additionally shows CurrencyName. GetAllGroups and renamed GetTree belong to generic IGroupService; IAccountGroupService also exposes GetAccountsTree.
- Selection flow: opening the correspondent chooser from an account editor, selecting an element and closing the chooser updates the editor selection; account persistence remains a separate save action.
- Applied: retain OP-009 identity while renaming to GetTree; add OP-062 for the account variant. Replace former full editor projections in tree results with the shared lightweight DTOs reflected in code. Retired operation IDs remain reserved.
- Review gap: current AccountInfo omits classifications and GetTree omits template entries; no separate read of existing account/template edit data is declared. Record this under TQ-05 without inventing or approving a new API.
- Affected IDs: OP-005/009/062; DTO-004/005/008/011/030–034; UC-003-02; TQ-05.
- TRD 0.102 becomes Draft 0.103; full-version approval remains outstanding.

### 2026-10-01 — Record reviewed read/update segregation and DTO refactoring

- Request: "Do you need to add some notes to the TRD/BRD. If need, write these notes".
- Source: requesting user and the service/DTO changes reviewed in this chat, 2026-10-01.
- Decision: record IUpdateEntityService and IReadEntityService composition, Guid GetById, shared versus account-specific tree/edit DTOs, plural folders, record inputs, configuration shapes and current ICurrencyRateService.GetRate ownership. Add OP-063 for the per-entity editor-read family; reserve all retired IDs.
- Read-contract gap is closed at declaration level only. Tree/GetById implementations remain stubs; passing builds/tests do not establish their behavior. Unknown/deleted-ID semantics and device-timezone transport remain open.
- BRD unchanged: these are technical contract and implementation-status notes within existing business scope.
- Affected IDs: OP-030/041/042/055/056/063; DTO-015/031–034; TQ-05/10.
- TRD 0.103 becomes Draft 0.104; full-version approval remains outstanding.

### 2026-10-01 — Bulk transaction deletion contract

- Request: add the existing ITransactionService.DeleteTransactionList function to TRD.
- Added OP-064 with the existing List<Guid> input and Task result; no new DTO or C# changes.
- The shared local-action rule applies: all selected aggregates, entries and synchronization flags commit once or all roll back.
- Null/invalid/missing/deleted-ID rejection, duplicate normalization and empty-list no-op are proposed validation choices, not previously confirmed behavior. Recorded under TQ-10.
- Updated UC-005-04, transaction capability/function traceability and authorization coverage. TRD 0.105 becomes Draft 0.106; full-version approval remains outstanding.

### 2026-10-01 — Business-first completion and configuration ownership

- Source: requesting user in this chat, 2026-10-01.
- Accepted directions: "Business can read configuration only. But the main write operations are in Setup.Contracts"; "remove References from Configs ... leave only Foreign kyes"; add IConfigService returning all settings in one read-only DTO; "At first finish Common (Business) Subdomain. And start implementation. Then we can continues with others."
- Recorded current subdomain ownership, ID-only configuration relationships and OP-065/SVC-013/DTO-035. Account balances remain in Business. The existing deletion-integrity exception remains unchanged.
- Sequence: resolve Business decisions through discussion, implement Business next, then continue other subdomains. Remaining questions are not silently approved.
- TRD 0.106 becomes Draft 0.107. BRD unchanged because this records technical ownership, existing contracts and work sequence; business scope is unchanged.

### 2026-10-01 — Align transaction Draft rules with BRD 0.51

- Source: accepted Business clarification in this chat, recorded in BRD 0.51 BR-016/019/022.
- Draft relaxes only entry count and balancing. Every present entry requires a valid account, positive rate and numeric amount (zero allowed). Empty/single-entry and unbalanced transactions may save as Draft whether new or previously Confirmed. Dates and numeric validation remain mandatory.
- Updated PM-006, DTO-009, UC-005-01/02, UC-006-02, OP-034 and validation outcomes. Existing non-nullable entry AccountId/Amount/Rate contracts remain appropriate; no nullable draft-entry fields are required.
- Drafts have no accounting contribution, show a persistent warning and remain available for later repair. No code changes in this clarification turn.
- TRD 0.107 becomes Draft 0.108; previous full-document approval remains outstanding.

### 2026-10-01 — Local timezone requires no API parameter

- Discussion: whether Business needs a supplied timezone context for local calendar dates.
- Accepted direction: "Responsibility of remote served is only Sync feature. It requires only UtcNow. All reports, operations are making on the local device."
- Source: requesting user, this chat, 2026-10-01.
- Resolved TQ-05 timezone source: local operations use the device timezone directly; persisted transaction timestamps and remote synchronization timestamps remain UTC. Local date boundaries must still honor daylight-saving offsets.
- No additional timezone contract or method parameter is required. The previously created CalculateReport.TimeZoneKey is unnecessary under this decision; remove it when Reporting contracts are next aligned, without expanding the current Business implementation scope.
- Affected: PM-004/006; OP-026/030/031/034/037/057–061; TQ-05. TRD 0.108 becomes Draft 0.109. No code changes in this turn.

### 2026-10-01 — GetById missing or deleted identity

- Exact question: "GetById(id) receives an unknown or deleted ID. I recommend throwing a 'not found' exception, rather than returning null or an empty DTO. Agree?"
- Accepted answer: "exception".
- Source: requesting user, this chat, 2026-10-01.
- Updated OP-063 for all entity read services: unknown/deleted IDs throw a not-found exception. Concrete exception naming and transport mapping remain TQ-07; bulk-delete behavior is a separate decision.
- TRD 0.109 becomes Draft 0.110. No code changes in this clarification turn.

### 2026-10-01 — Filter-based bulk deletion and critical failure

- Source: requesting user, this chat, 2026-10-01.
- Direction: bulk deletion uses filter criteria, for example a date range and account matching at least one transaction entry, instead of exact transaction IDs. Validate the filter at the beginning and raise an exception if invalid; no matches is a successful no-op.
- Failure question: "If the database fails during deletion, we must roll back everything. Should that failure still throw an exception?"
- Accepted answer after SQLite transaction clarification: "In this case yes. We cannot make bulk delete. service throws critical exception".
- Updated OP-064, UC-005-04 and TQ-10. Database failure rolls back the complete batch, including synchronization tracking; the caller receives a critical exception. No partial success.
- Exact filter contract remains under discussion. Existing C# ID-list signature has not been changed. TRD 0.110 becomes Draft 0.111.

### 2026-10-01 — Five bulk-delete filter variants

- Exact question: "should bulk deletion use the same five filter variants as transaction reads?" Date range alone, or date range plus Account, Category, Correspondent or Project.
- Accepted answer: "yes. It's good idea".
- Source: requesting user, this chat, 2026-10-01.
- Updated OP-064 and added OP-066–069, preserving OP-065 for configuration reading. Date semantics and entry/account-classification matching follow the corresponding read operations. Whole-transaction deletion, no-match success and atomic rollback remain binding.
- Updated transaction traceability and authorization coverage. C# signatures require alignment before implementation. TRD 0.111 becomes Draft 0.112.

### 2026-10-01 — Missing configuration is a critical failure

- Exact question: "if IConfigService.GetConfiguration() finds the System or Local configuration row missing, I recommend a critical exception, rather than inventing default settings. Agree?"
- Accepted answer: "correct".
- Source: requesting user, this chat, 2026-10-01.
- Updated OP-065: either missing singleton causes a critical exception; no partial/default response or implicit configuration creation. Concrete exception class and mapping remain TQ-07.
- TRD 0.112 becomes Draft 0.113. No code changes in this clarification turn.

### 2026-10-01 — Bulk-delete filter identities must exist

- Exact question: "a bulk-delete filter contains an unknown or deleted Account/Category/Correspondent/Project ID. Should that count as an invalid filter and throw before deletion?"
- Accepted answer: "yes. It's invalid filter".
- Source: requesting user, this chat, 2026-10-01.
- Updated OP-066–069 shared filter validation: reject unknown/deleted filter identities before deletion; no mutation or commit. An existing valid filter with no transaction matches is still a successful no-op. Removed this resolved ambiguity from TQ-10.
- TRD 0.113 becomes Draft 0.114. No code changes in this clarification turn.

### 2026-10-01 — Transaction-read filter identities must exist

- Exact question: "should transaction reads use the same rule? For example, GetTransactionsByAccount throws for an unknown/deleted account, but returns an empty list for an existing account with no matching transactions."
- Accepted answer: "yes. It OK".
- Source: requesting user, this chat, 2026-10-01.
- Updated shared OP-057–060 read validation for Account, Category, Correspondent and Project filters: unknown/deleted identities are invalid filters and throw; valid identities without matching transactions return an empty list. No mutation or commit.
- TRD 0.114 becomes Draft 0.115. No code changes in this clarification turn.

### 2026-10-01 — Missing target on Update or single-record Delete

- Exact question: "Update or single-record Delete receives an unknown or already-deleted ID. I recommend a not-found exception, with no changes saved. Agree?"
- Accepted answer: "agree".
- Source: requesting user, this chat, 2026-10-01.
- Added the shared Business mutation rule: unknown/deleted targets raise a not-found exception without changes or commit. Currency/date upsert and filtered deletion retain their separate semantics.
- TRD 0.115 becomes Draft 0.116. No code changes in this clarification turn.

### 2026-10-01 — Transaction state is output-only

- Exact question: "TransactionParam currently contains State. But Business determines Draft or Confirmed from valid entries and their balance. I recommend removing State from the save input. Keep it in TransactionInfo for display. Agree?"
- Accepted answer: "agree".
- Source: requesting user, this chat, 2026-10-01.
- Updated DTO-009 and OP-027: TransactionParam omits State; Business derives state on Add/Update. TransactionInfo retains State. Invalid entries still reject saving; Draft is not a client-selected validation bypass.
- Code alignment is pending the Business implementation phase. TRD 0.116 becomes Draft 0.117.

### 2026-10-01 — Decimal and storage numeric limits

- Exact question: "numeric limits. I recommend using decimal calculations and rejecting any value or calculation that exceeds supported calculation/storage limits, leaving data unchanged. No additional arbitrary amount cap. Agree?"
- Accepted answer: "yes".
- Source: requesting user, this chat, 2026-10-01.
- Updated precision/calculation policy and TQ-01. Decimal calculations and the existing signed-int64 scaled storage bounds define limits; overflow rejects without partial mutation. No arbitrary business cap. Separator character-count semantics remain open separately.
- TRD 0.117 becomes Draft 0.118. No code changes in this clarification turn.

### 2026-10-01 — Validate referenced entities on Business saves

- Exact question: "Add/Update references another entity—for example, an account's group or a transaction entry's account. I recommend rejecting unknown or deleted referenced entities with a validation exception, saving nothing. Agree?"
- Accepted answer: "argee" (agreement).
- Source: requesting user, this chat, 2026-10-01.
- Added shared Add/Update reference validation: supplied unknown/deleted references reject the entire save without data or synchronization-flag changes. Optional null references remain allowed by their contracts; Update target identity retains its not-found behavior.
- TRD 0.118 becomes Draft 0.119. No code changes in this clarification turn.

### 2026-10-01 — No automatic retries of local writes

- Exact question: "I recommend no automatic retry of Add/Update/Delete after failure. Show the error; the user can retry. This avoids accidentally repeating an Add. Synchronization keeps its separate retry rules. Agree?"
- Accepted answer: "correct."
- Source: requesting user, this chat, 2026-10-01.
- Updated the L/W profile and TQ-02: local Add/Update/Delete failures surface to the user without automatic retry. Explicit user retries remain allowed; no general Add idempotency guarantee is introduced. Synchronization retry/recovery remains governed by its durable operation identity.
- TRD 0.119 becomes Draft 0.120. No code changes in this clarification turn.

### 2026-10-01 — One CRUD lifecycle with aggregate entry replacement

- Question context: whether deleting a template follows aggregate deletion/tracking without changing previously created transactions.
- Accepted direction: "We use same rules for creating, updating, deleting. There is only one exception. Transactions and Templates are aggregate. In another words properties of transactions user can update, but list of entries must be deleted and created from scratch. This is only difference. All others are the same".
- Source: requesting user, this chat, 2026-10-01.
- Recorded the shared Business CRUD lifecycle and the aggregate editor-update exception. Parent identity remains; all old entries are replaced with new entries in submitted order, atomically with parent fields and tracking. Existing entity-specific invariants remain.
- Closed the separate DeleteTemplate proposal in OP-035, UC-006-04, PM-008 and TQ-10. TRD 0.120 becomes Draft 0.121. No code changes in this turn.

### 2026-10-01 — Align Business model and API declarations before implementation

- User request: make appropriate persistent-model, API/BFF interface and DTO changes before service implementation.
- TransactionParam no longer accepts State; TransactionInfo and the persistent Transaction retain the derived state. Existing entry account/amount/rate fields remain non-nullable, and empty entry collections already support the approved Draft rules.
- ITransactionService now declares DeleteTransactions and the four ByAccount/ByCategory/ByCorrespondent/ByProject variants. DeleteTransactionList(List<Guid>) is removed. Shared read/update/delete and configuration contracts document the accepted failure rules.
- DAL LocalConfig now includes ConflictPriority, SyncTrigger and SnapshotRevision, with bidirectional scalar mapping. Existing database schema migration and service behavior are implementation work; no database was migrated here.
- Template input documents full entry replacement. TransactionState documentation permits Confirmed-to-Draft transitions. These declarations do not implement validation, arithmetic, deletion or aggregate persistence behavior.
- TRD 0.121 becomes Draft 0.122. Earlier clarification log entries describing pending alignment are historical; this entry records the completed declaration alignment.

### 2026-10-01 — Standardize the Business subdomain name

- Accepted direction: use Business as the subdomain name, matching Business.Contracts, Business.Impl and Business.Models.
- Source: requesting user, this chat, 2026-10-01: "Agree. Make changes in TRD".
- Updated subdomain naming. Verbatim historical user quotations remain unchanged; scope and behavior are unchanged.
- TRD 0.122 becomes Draft 0.123.

### 2026-10-02 — CumulativeAmount scope, binary order and atomic save

- Source: requesting user, this clarification chat, 2026-10-02.
- Scope question: "should we cache both `CumulativeAmount` and `CumulativeBaseAmount`?" Accepted answer: "No. Only `CumulativeAmount` . `CumulativeBaseAmount` doesn't make sense".
- Ordering question: "Proposed order: `Transaction.DateTime` → `Transaction.Id` → entry `Position`. Each entry stores the account balance **including that entry**. Agree?" Accepted answer: "correct. But one note . It should be binary order for `Transaction.Id` , not ToString()".
- Atomicity question: "Next: save transaction changes and recalculate affected cumulative amounts **in the same database transaction**. If either fails, roll back both. Agree?" Accepted answer: "agree".
- Updated PM-007 in place with the accepted cache rule and Add/Update boundary; removed conflicting active no-stored-running-balance wording. Preserved existing base-currency read outputs. Initial maintenance proposals and remaining contract details are explicitly unresolved under TQ-14.
- Affected IDs: PM-006/007; OP-027/031/061; TQ-14. No implementation changes.
- TRD 0.123 becomes Draft 0.124; full-version approval remains outstanding.

### 2026-10-02 — Draft cache values and state transitions

- Exact question: "Next: Draft transactions contribute nothing. I suggest storing **0** in their `CumulativeAmount` fields and excluding them from cache lookups. Agree?"
- Accepted answer: "Agree. And if transaction was in confirmed state but now is in draft we should recalculate cumulative amount. And vise versa".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated the PM-007 cache rule in place: Draft entries store zero and cannot supply a cached preceding balance; Confirmed-to-Draft removes the old contribution, and Draft-to-Confirmed adds the new contribution, recalculating affected cumulative amounts within the agreed atomic Update boundary. Removed these resolved gaps from TQ-14.
- Affected IDs: PM-007; OP-027/031/061; TQ-14. No implementation changes.
- TRD 0.124 becomes Draft 0.125; full-version approval remains outstanding.

### 2026-10-02 — Atomic cumulative recalculation on transaction deletion

- Exact question: "Next: deleting a Confirmed transaction also recalculates subsequent cumulative amounts for its accounts, within the same database transaction. Agree?"
- Accepted answer: "agree".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated PM-007, OP-028 and the shared filtered-deletion contract: remove the deleted Confirmed contribution and recalculate affected subsequent account cumulative amounts, atomically with deletion and synchronization evidence. The existing whole-batch rollback rule remains binding for filtered deletion. Removed deletion maintenance from TQ-14; stored values on retained deleted entries remain unresolved.
- Affected IDs: PM-007; OP-028/064/066–069; TQ-14. No implementation changes.
- TRD 0.125 becomes Draft 0.126; full-version approval remains outstanding.

### 2026-10-02 — Cache-only updates do not set synchronization flags

- Exact question: "Next: recalculating cached values must **not mark later transactions as modified for synchronization**. Only actual transaction edits set sync flags. Agree?"
- Accepted answer: "correct".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated PM-007 in place: cache-only maintenance does not mark parent transactions as modified or set synchronization flags; existing flags from actual edits are preserved. Removed cache-only synchronization tracking from the unresolved items in TQ-14. Master representation and rebuild lifecycle remain separate open topics.
- Affected IDs: PM-007; OP-027/028/064/066–069; TQ-14. No implementation changes.
- TRD 0.126 becomes Draft 0.127; full-version approval remains outstanding.

### 2026-10-02 — Atomic cumulative recalculation on account combination

- Exact question: "Next: when combining accounts, entries move to the destination account. Its cumulative amounts must be recalculated in the same database transaction as the account combination. Agree?"
- Accepted answer: "agree".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated PM-005 and OP-054 in place, with a PM-007 cross-reference: destination cumulative-amount recalculation commits or rolls back together with account combination. Existing contribution, ordering, Draft-zero and cache-only synchronization rules apply; actual account-reference changes still mark their parent aggregates under the established contract. Removed account-replacement maintenance from TQ-14.
- Affected IDs: PM-005/007; OP-054; TQ-14. No implementation changes.
- TRD 0.127 becomes Draft 0.128; full-version approval remains outstanding.

### 2026-10-02 — Rebuild downloaded merged database before normal use

- Exact question: "Next: after downloading a merged database, rebuild cumulative amounts locally **before making that database available for use**. Agree?"
- Accepted answer: "agree".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated PM-007 with the local rebuild prerequisite and OP-046 with its cross-reference. All accounts are rebuilt under the established cumulative rules before normal use; incomplete or failed rebuilding cannot expose the downloaded database for use. Existing sync/recovery outcomes remain unchanged. TQ-14 retains implementation and restart/recovery mechanics as unresolved.
- Affected IDs: PM-007; OP-046; TQ-14. No implementation changes.
- TRD 0.128 becomes Draft 0.129; full-version approval remains outstanding.

### 2026-10-02 — Account-scoped SQLite cumulative command variants

- Decision context: the user reviewed EF projections, per-entry parameterized updates and SQLite running-sum UPDATE statements, including an account/date-filtered calculation seeded with the preceding cumulative balance.
- Accepted direction: "We are using ICumulativeAmountCommand for update CumulativeAmount for each TransactionEntry which belonges to the particular amount"; "We should have 2 version. With range and initial value of CumulativeAmount (from the last previous TransactionEntry) and without range and 0 as initial value of CumulativeAmount"; "Implementation of this CumulativeAmountCommand must be in the DataAccess.EntityFramework.SqLite project."
- Source: requesting user, this clarification chat, 2026-10-02. "Particular amount" is interpreted as the particular account discussed immediately beforehand.
- Updated PM-007 with the two account-scoped command variants, seed semantics and explicit SQLite implementation placement. Updated TQ-14 to distinguish the settled DAL approach from outstanding mapping, bounds, declaration, retrieval and orchestration details. Existing atomicity and synchronization rules remain binding.
- Affected IDs: PM-007; TQ-14. No implementation changes.
- TRD 0.129 becomes Draft 0.130; full-version approval remains outstanding.

### 2026-10-02 — Consolidate cumulative discussion and remaining decisions

- Request: "cool. Put all this info in the TRD. Do you have another questions?"
- Source: requesting user, this clarification chat, 2026-10-02.
- Consolidated the original account/date-boundary and Master-cache directions, named service/operation proposals, selected command context, range SQL pattern, parameterization, outer transaction mechanics, SQLite isolation, numeric and ordering prerequisites, performance considerations, alternatives and inspected implementation status under PM-007. Kept proposals and provider facts separate from the already accepted contracts; no blanket approval of unresolved choices is inferred.
- Updated TQ-14 with the internal-flush/AcceptChanges clarification. The next decision is the cache storage range and overflow policy needed by the selected integer-SQL approach.
- Affected IDs: PM-007; TQ-14. No implementation changes.
- TRD 0.130 becomes Draft 0.131; full-version approval remains outstanding.

### 2026-10-02 — Cumulative scaled-int64 storage and overflow rejection

- Exact question: "One important question: **store `CumulativeAmount` as signed `long`, scaled by 10,000, like Amount?** A cumulative balance can overflow even when individual amounts fit. I recommend rejecting the operation and rolling back everything on overflow. Agree?"
- Accepted answer: "agree".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated the PM-007 schema rule and numeric discussion note in place: signed-int64 scaled storage, cumulative range enforcement, rejection and complete outer rollback on overflow. Removed physical storage and overflow-policy uncertainty from TQ-14 while retaining the unresolved logical property type/nullability and implementation validation.
- Affected IDs: PM-007; OP-027/028/054/064/066–069; TQ-14. No implementation changes.
- TRD 0.131 becomes Draft 0.132; full-version approval remains outstanding.

### 2026-10-02 — Service owns transaction; operation calls command

- Clarification context: the proposed opening-balance retrieval flow mentioned the same outer transaction. The user clarified ownership rather than accepting opening-balance retrieval responsibility.
- Accepted direction: "Transaction is responsibility of Service. Operation and command don't know context. We should create transaction in the service via uow and commit in the same function. Inside this function app makes call of operation, operation makes call of command".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated PM-007 and the transaction discussion in place: service creates and completes the transaction through the unit of work in the same function; it calls the operation, which calls the command. Operation and command do not manage transaction context. Infrastructure supplies shared transaction participation. Superseded the command-level transaction check shown in an earlier illustrative code example. Opening-balance retrieval ownership remains unresolved.
- Affected IDs: PM-007; TQ-14. No implementation changes.
- TRD 0.132 becomes Draft 0.133; full-version approval remains outstanding.

### 2026-10-02 — Exact binary transaction GUID ordering

- Exact question: "Yes—**exact binary GUID ordering**. I propose comparing the 16 bytes returned by `Guid.ToByteArray()` from first to last. The first differing byte decides the order. SQLite must use the same byte sequence for sorting. Agree?"
- Accepted answer: "agree".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated the existing PM-007 cumulative ordering rule in place: compare parameterless Guid.ToByteArray() bytes lexicographically as unsigned bytes, identically in SQLite, and reverse that order for predecessor lookup. Removed binary-comparison uncertainty from TQ-14. This decision does not replace the separate catalog-order string comparison or select a global GUID storage migration.
- Affected IDs: PM-007; TQ-14. No implementation changes.
- TRD 0.133 becomes Draft 0.134; full-version approval remains outstanding.

### 2026-10-02 — DAL predecessor lookup supplies the range command

- Exact question: "Next: should **`ICumulativeOperation` read the preceding balance through a DAL query and pass it to the command**? The service still owns the transaction."
- Accepted answer: "Yes. We should have DAL function, where we can find "last" cumulative amount. Then pass it to the command".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated PM-007 in place: a read-only DAL function finds the last live Confirmed account entry before the inclusive start timestamp under the established descending date/binary-ID/Position ordering; ICumulativeOperation obtains its cumulative value and supplies the command. The established zero seed for an absent predecessor and service-owned outer transaction remain binding. Removed retrieval ownership from unresolved TQ-14 items; exact declaration details remain open.
- Affected IDs: PM-007; TQ-14. No implementation changes.
- TRD 0.134 becomes Draft 0.135; full-version approval remains outstanding.

### 2026-10-02 — Business supplies zero for an absent predecessor

- Exact question: "Next: should the DAL function return **zero directly when no previous entry exists**?"
- Accepted answer: "no. It's business responcibility".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated PM-007 and TQ-14 in place: DAL reports absence; Business ICumulativeOperation supplies zero when absent and passes the opening value to the command. Keep a found zero cumulative amount distinguishable from no predecessor. Exact return representation remains to be declared; defaulting ownership is settled.
- Affected IDs: PM-007; TQ-14. No implementation changes.
- TRD 0.135 becomes Draft 0.136; full-version approval remains outstanding.

### 2026-10-02 — Expose cumulative amount in transaction-entry read DTOs

- Request: "BTW. We should add CumulativeAmount to all appropriate DTOs".
- Source: requesting user, this chat, 2026-10-02.
- Added non-nullable decimal CumulativeAmount to the existing TransactionEntryInfo read record, matching the business model's account-currency representation. TransactionInfo consumes this shared entry DTO; DuplicateTransactionInfo also reuses it, but unsaved results cannot represent a persisted running balance. TransactionEntryParam, template DTOs and account-level totals remain unchanged because the cache is derived per persisted transaction entry, not writable data.
- Updated DTO-009 and the current read-contract mapping. No transaction-result mapper or transaction service implementation was found to populate the new field; persistence/recalculation and actual read projection remain future implementation work. Exact unsaved-preview semantics remain unresolved rather than copying a source cumulative value as valid for a duplicate.
- Affected IDs: DTO-009; PM-007; OP-026/029/057–060/063. TRD 0.136 becomes Draft 0.137; full-version approval remains outstanding.

### 2026-10-02 — Reload the current filtered transaction list after save

- Decision context: changing the fifth displayed transaction can change later cumulative amounts and can also change filter membership or ordering.
- Recommendation accepted: "reloading the current filtered list after a successful save"; recalculation covers all affected later database entries, while reloading only reads updated results.
- Accepted answer: "Agree".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated UC-005-03 and OP-027, with the read/DTO refresh rule beside the transaction projection contract. The client re-runs the active filter after successful commit rather than patching individual changed rows; save response shapes and unpaged version-one reads remain unchanged. The edited use case now follows the already-confirmed PM-006 Draft transition policy instead of its superseded rejection wording.
- Affected IDs: UC-005-03; DTO-009; OP-026/027/057–060. No implementation changes.
- TRD 0.137 becomes Draft 0.138; full-version approval remains outstanding.

### 2026-10-02 — Latest-first capped date-range transaction lists

- User direction: navigate by calendar or chosen-start date periods, configure a maximum transaction count (example 300), and show only that many results plus a warning when the requested range exceeds the limit.
- Exact decision question: "First decision: when more than 300 transactions match, which 300 should appear? I recommend the **latest 300**, displayed newest first, with transaction ID as the deterministic tie-breaker. Agree?"
- Accepted answer: "agree".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated shared transaction reads, DTO-002, OP-026/057–060, list-refresh scope and TQ-05/09. Preserve complete entry aggregates and cumulative history outside the display cap. Record period-definition and setting/DTO questions, plus proposed limit + 1 overflow detection, separately from accepted latest-first selection. No C# declarations or implementation changed; response wrapper alignment remains pending.
- Affected IDs: DTO-002/009; OP-026/057–060; TQ-05/09. BRD alignment remains outstanding.
- TRD 0.138 becomes Draft 0.139; full-version approval remains outstanding.

### 2026-10-02 — Transaction list cap is a constant

- Exact question: "Next: should this limit belong to **Local configuration**, so each device can choose its own value?"
- Accepted correction: "It's contant".
- Source: requesting user, this clarification chat, 2026-10-02.
- Updated the capped-read and refresh contracts plus TQ-05/09: the maximum transaction count is a fixed application constant, with no Local/System configuration field or settings UI. The numeric value remains unresolved because 300 was previously an example. Historical references to a configurable cap are superseded.
- Affected IDs: OP-026/057–060; TQ-05/09. No implementation changes.
- TRD 0.139 becomes Draft 0.140; full-version approval remains outstanding.

### 2026-10-02 — Initial transaction list cap of 300

- Exact question: "Should its value be **300 transactions**?"
- Accepted answer: "At the beginning yes. After that I will check performance and may be change this value".
- Source: requesting user, this clarification chat, 2026-10-02.
- Set the initial constant to 300 transactions in the capped-read contract and TQ-09; removed the numeric-value question from TQ-05. A later value change may follow the user's performance checks; no automatic tuning or runtime configuration is introduced. The limit applies to transactions, with complete entry collections and the already agreed latest-first selection and overflow warning.
- Affected IDs: OP-026/057–060; TQ-05/09. No implementation changes or performance measurements.
- TRD 0.140 becomes Draft 0.141; full-version approval remains outstanding.

### 2026-10-02 — Fresh selected-date navigation; no refill after editing

- User proposal: select a date and load up to 300 transactions through it; Today and +/- week/month/quarter/year buttons navigate. If an edit moves a transaction outside the selection, warn and retain 299 without filling the empty place.
- Decision context: the assistant distinguished fresh date-navigation reads from fresh complete reads of displayed IDs after edits, compared delta responses, and recommended fresh data rather than delta transfer.
- Accepted answer: "fresh". Source: requesting user, this chat, 2026-10-02.
- Updated shared reads, DTO-001, OP-026/057–060, UC-005-03, refresh behavior and TQ-05/09. Selected-date navigation replaces the earlier From/To list selection; filtered bulk deletion retains its separate range contract. Post-edit refresh preserves displayed membership except removals and never refills automatically. Retained rows receive fresh complete DTOs. Exact refresh contract and date-shift edge cases remain unresolved.
- No code changed. TRD 0.141 becomes Draft 0.142; full-version approval and BRD alignment remain outstanding.

### 2026-10-06 — Windows UI alignment started from BRD 0.175

- User authorization: "Let's start TRD", following the completed UI discussion. Repository instructions authorize expanding TRD as requirements stabilize. Source is Draft BRD 0.175 and individual confirmations; no full-version approval is inferred.
- TRD 0.159 becomes Draft 0.160. Replaced obsolete picker routing with five final modes across six catalogs and source-linked screen/service responsibilities. Aligned credentials-first Continue/Create/Back, Settings, reports, synchronization, Help and window behavior in existing use-case IDs.
- ReportGroup/report favorites and Local Add currency are required concepts with new persistence/DTO fields explicitly proposed. Existing five root GUIDs remain; the sixth identity/migration is unresolved.
- Recorded the missing selected currency in the documented OP-025 input and atomic Settings-save gap. Added distinct logical period-only mutation OP-070 with proposed DTO-036; it must preserve saved selection IDs and every non-date setting.
- Added TQ-15/16 for Windows foundations, controls, data/API extensions and existing source inconsistencies. Retired IDs stay reserved. Historical code snapshots are not current implementation verification. Handoff remains Not ready.
- Only TRD was edited. BRD, backend source, staged WinUI scaffold, SQL assets and tests are unchanged. No implementation or formal approval is claimed.

### 2026-10-06 — MVVM accepted; dialog/coordinator explanation requested

- Source: requesting user, this conversation: "OK. Agree with MVVM", following the comparison of WinUI XAML/code-behind and a separate ViewModel with Blazor component files.
- Decision: adopt the MVVM pattern for Windows UI. Layout/bindings are the View; initialization/UI-specific events remain code-behind; separate ViewModels hold state/commands; authoritative rules/persistence stay in the in-process services.
- Package/version remains proposed because acceptance names MVVM, not a specific library. The user requested technical questions one at a time and asks what a popup coordinator and ContentDialog mean; no dialog-hosting or DI-lifetime acceptance is inferred.
- Affected items: Windows UI integration, UI foundations and TQ-15. No business requirement, DTO/model/operation, backend code or scaffold change.
- TRD 0.160 becomes Draft 0.161; no full-document approval is inferred.

### 2026-10-06 — Owned dialog windows and shared popup coordinator accepted

- Exact question: "Agree with this approach?", after explaining one shared coordinator for the popup chain, owned WinUI windows for nested editors/pickers and ContentDialog for simple confirmations.
- Accepted answer: "agree."
- Source: requesting user, this conversation. Confirmed dialog hosting/coordination. A single coordinator manages opening, active-chain/routing checks, blocked parents and focus on closing. Each editor/picker keeps its own UI and ViewModel.
- The user then asks whether service lifetime means singleton UI popups. This is a clarification request, not acceptance of per-action Business/DAL scopes or singleton popup registration. Scope lifetime and toolkit/package remain open; technical questions continue one at a time.
- Affected items: Windows UI integration, UI foundations and TQ-15. No business/model/DTO/API or application-code changes.
- TRD 0.161 becomes Draft 0.162; no full-document approval is inferred.

### 2026-10-06 — Scoped Business/DAL graph with one scope per call

- User's clarification: DAL reads are AsNoTracking but writes attach entities; a subsequent call can otherwise encounter an entity already tracked. DbContext has Scoped lifetime, created for the API call and disposed at its end; repositories and services must also be scoped.
- Source: requesting user, this conversation. Confirmed existing scoped DbContext/repository/Business registrations and the call boundary. WinUI applies the equivalent explicit scope per logical service call, awaits it before disposal, and keeps only detached/materialized editor data between calls.
- Preserve a shared context within one call, but never retain its tracked entities/context/scoped services into the next public UI service call. Popup lifetime and the single coordinator are independent; no singleton popup registration is inferred. Existing compatible Shared singleton helpers remain unchanged.
- Updated UI foundations and TQ-15. The service-lifetime decision is settled; exact scope-runner wiring, toolkit/package and other UI technical gaps remain open.
- TRD 0.162 becomes Draft 0.163. No full-document approval or application-code change is inferred.

### 2026-10-06 — CommunityToolkit.Mvvm selected

- Source: requesting user, this conversation: "yes. obviously. manual looks awful", after the manual INotifyPropertyChanged setter and CommunityToolkit.Mvvm ObservableObject/ObservableProperty comparison.
- Decision: use CommunityToolkit.Mvvm for UI ViewModel notification/command infrastructure. WinUI examples use the documented generated partial-property form. Compatible package version remains undecided; no package installation or application-code change occurs in this turn.
- Updated UI foundations/TQ-15 and recorded the next unaccepted proposal: reusable decimal-preserving amount/rate input. Numeric business rules and precision remain unchanged.
- TRD 0.163 becomes Draft 0.164; no full-document approval is inferred.

### 2026-10-06 — Reusable decimal input selected

- Exact question: "We write the component once and reuse it in every amount/rate field. Agree with this approach?", after explaining that TextBox is built in, its decimal parsing/precision/validation behavior is application-owned, and NumberBox.Value is double.
- Accepted answer: "agree".
- Source: requesting user, this conversation. Use the reusable TextBox-based component for amount/rate input with direct decimal parsing, Windows regional separators and configured precision. Existing numeric business validation and empty-value rules remain binding.
- Updated Windows UI integration, UI foundations and TQ-15. Control choice is settled; detailed editing/commit behavior and other control choices remain open. No BRD, model/DTO/API, application code or package changes.
- TRD 0.164 becomes Draft 0.165; no full-document approval is inferred.

### 2026-10-06 — Built-in date and minute-only time controls selected

- User decision: "CalendarDatePicker - OK. TimePicker. Let's change requirements. Will use without seconds TimePicker is OK".
- Source: requesting user, this conversation. Use built-in CalendarDatePicker and TimePicker, keeping the 24-hour clock and replacing transaction UI HH:mm:ss with HH:mm.
- BRD 0.175 becomes Draft 0.176 to record the changed business display/input requirement. No custom seconds-capable time control is required. Existing UTC timestamp storage is not redefined, and existing seconds are not silently assigned a truncation policy; new/edited/unchanged time commit semantics remain TQ-15.
- Updated Windows UI integration, date/time controls and TQ-15. Report default-name timestamps, numeric precision, service contracts and application code remain unchanged.
- TRD 0.165 becomes Draft 0.166. No full-document approval or implementation authorization is inferred.

### 2026-10-06 — Seconds-on-save rule accepted

- Exact question: "Next: I propose seconds = 00 for new transactions or when time changes. If an existing transaction's time stays unchanged, preserve its stored seconds. Agree?"
- Accepted answer: "agree".
- Source: requesting user, this conversation. New/changed time saves seconds as 00; an unchanged existing time retains its stored seconds. The minute-only TimePicker must not make opening the editor or changing other fields count as a time change.
- Updated date/time controls and removed the seconds policy from TQ-15's open items. BRD 0.176 becomes Draft 0.177. UTC storage, existing data, report default-name format and date-only semantics remain unchanged.
- TRD 0.166 becomes Draft 0.167. No full-document approval, schema/API change or application-code change is inferred.

### 2026-10-06 — Flattened ListView tree accepted; indentation pending

- Source: user's TreeGrid.png and generic row-ViewModel proposal, followed by explicit agreement to visible collection binding, all-ancestor visibility with preserved expansion flags, nullable report check state and arrow-only expansion.
- Selected a ListView-based flattened hierarchy with application-owned row templates and visibility projection. Recorded mutually exclusive group/element rows, identity/parent association, aligned columns and retained existing tree interactions.
- User's item 3 says: "If we can make intention via monospace font, it's ok for me". Keep the exact indentation method open; do not infer approval of layout padding or a required monospace font.
- Updated Windows UI integration and TQ-15; BRD 0.177 becomes Draft 0.178 for confirmed interaction behavior.
- TRD 0.167 becomes Draft 0.168. No full-document approval, schema/API change or implementation completion is inferred.

### 2026-10-06 — Layout spacer indentation confirmed

- Requesting user accepted an empty first-column layout spacer sized as IndentLevel multiplied by a shared step. Normal fonts work; other columns retain their alignment. The illustrative 16-unit step is not a fixed requirement.
- TRD 0.168 becomes Draft 0.169. No full-document approval or application implementation is inferred.

### 2026-10-06 — Selection after collapse confirmed

- Requesting user agreed: when collapsing a group hides the selected row, select that group; selection elsewhere stays unchanged.
- Resume discussion in batches of three related questions at the user's request.
- TRD 0.169 becomes Draft 0.170. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Tree/table headers and overflow confirmed

- User accepted stationary column headers without sorting and single-line text with ellipsis/full-text tooltips. User rejected horizontal scrolling: users should make columns narrower. The full-text tooltip portion is historical and superseded by the 2026-10-20 command-only tooltip contract.
- Width-configuration details remain open; no automatic resizing policy is inferred.
- TRD 0.170 becomes Draft 0.171. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Column setup and local preferences confirmed

- User accepted all three proposals: Columns popup with editable widths and Apply/Cancel, local per-view width persistence separate for main screens and selection popups, and Restore defaults.
- TRD 0.171 becomes Draft 0.172. No full-document approval or application implementation is inferred.

### 2026-10-06 — Percentage column widths and limits confirmed

- User accepted widths expressed as percentages totaling 100%, proportional resizing with the window, minimum widths protecting essential controls, and fixed column order with all columns visible in version one.
- The minimum-viewport fallback is still open; no horizontal scrolling is introduced.
- TRD 0.172 becomes Draft 0.173. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Minimum window width and cell alignment confirmed

- User accepted the minimum usable window/popup width and the proposed text/control alignment, adding that the currency-name string in the Account tree must be centered.
- User requested an explanation of the proposed deep-nesting indentation cap. It is not approved; finish this clarification before the next question batch.
- TRD 0.173 becomes Draft 0.174. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Fixed eight-level visual indentation cap confirmed

- User specified a constant limit of 8 indentation steps. Every deeper row is displayed at level-8 indentation; the underlying hierarchy is unchanged. This replaces the pending proposal for a width-dependent cap.
- TRD 0.174 becomes Draft 0.175. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Tree arrow-key navigation confirmed

- User accepted all three keyboard proposals: Up/Down moves through visible rows; Right expands or enters an expanded group; Left collapses or navigates to its parent, with no parent navigation at the root.
- TRD 0.175 becomes Draft 0.176. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Tree activation and checkbox shortcuts confirmed

Historical decision: the current Windows UI interaction contract supersedes the popup resizing/placement and Enter-to-edit portions, respectively. Other unaffected decisions remain applicable.

- User accepted Enter matching double-click, Home/End selecting the first/last visible row, and Space toggling a report-tree checkbox with partial becoming fully checked.
- TRD 0.176 becomes Draft 0.177. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Tree refresh and failure behavior confirmed

- User accepted refresh on reactivation after saved catalog changes, retaining tree state subject to existing explicit reveal rules, and keeping old rows with Retry after refresh failure while disabling editing and selection confirmation. Cancel/Close remains available.
- TRD 0.177 becomes Draft 0.178. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Synchronous ordinary local loading and saving confirmed

- User rejected additional local loading UI and the proposed save-time busy controls, requesting synchronous execution because SQLite operations are expected to be fast. Do not infer removal of existing validation/error or refresh-failure rules; remote synchronization/setup keeps its distinct flows.
- TRD 0.178 becomes Draft 0.179. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Decimal editing and validation boundaries confirmed

- User accepted unfinished text during typing, validation/precision/rounding on focus loss or Save, and preserving invalid text with a field-level error while preventing Save until corrected.
- TRD 0.179 becomes Draft 0.180. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Plain numeric editing and focus behavior confirmed

- User accepted select-all on entering an amount/rate field and focusing the first invalid field on Save while preserving other entered values. User corrected editing to plain unformatted text, without regional formatting; formatting occurs after focus loss.
- Editing decimal separator remains to be clarified before closing this question batch.
- TRD 0.180 becomes Draft 0.181. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Dot decimal separator for editing confirmed

- User chose a dot as the decimal separator in plain amount/rate editing text, independent of Windows regional settings. Regional display formatting still applies after leaving a valid field.
- TRD 0.181 becomes Draft 0.182. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Numeric paste, keypad and syntax confirmed

- User accepted plain dot-decimal paste with surrounding whitespace ignored and currency/grouping symbols rejected, numeric keypad decimal normalized to dot, and simple decimal numbers without expressions or scientific notation.
- TRD 0.182 becomes Draft 0.183. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Popup placement, resizing and saved dimensions confirmed

Historical decision: the current Windows UI interaction contract supersedes the popup resizing/placement and Enter-to-edit portions, respectively. Other unaffected decisions remain applicable.

- User accepted all three proposals: center over parent within the monitor work area; resize tree pickers, transaction/template editors and report results while keeping simple forms fixed; remember dimensions locally by popup type and catalog/mode for tree pickers, reopening centered.
- TRD 0.183 becomes Draft 0.184. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Main-window-only minimize and manual monitor adjustment

- User rejected stack minimization/restoration and automatic accommodation for a smaller monitor. Only the main window has a minimize button; users close all popups before adjusting the main window. This supersedes the prior automatic work-area position adjustment.
- User questioned the need for a taskbar. Clarify Windows taskbar terminology before selecting its application representation.
- TRD 0.184 becomes Draft 0.185. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Main-window Windows taskbar icon confirmed

- After clarification of Windows taskbar terminology, user accepted a normal taskbar icon for the main window and no separate popup icons. This does not introduce popup minimization or a stack-minimize command.
- TRD 0.185 becomes Draft 0.186. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Local JSON UI preferences confirmed

- User accepted local JSON storage under the Windows user profile without synchronization; save column widths on Apply, popup dimensions on closing, main-window geometry on exit; fall back to defaults for missing/invalid UI settings without affecting bookkeeping data.
- TRD 0.186 becomes Draft 0.187. No full-document approval or implementation completion is inferred.

### 2026-10-06 — Drag reorder, invalid-drop feedback and edge scrolling confirmed

- User accepted sibling reordering with an insertion line, keeping separate group/element sequences; invalid destinations show a not-allowed cursor with no mutation; dragging near viewport edges scrolls the tree. Existing move/merge gestures and mode restrictions remain binding.
- TRD 0.187 becomes Draft 0.188. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Favorites reordering allowed; placement specified

- User rejected disabling reorder under Favorites only. Insert immediately after the preceding visible sibling in the full sequence, or first when dropped at the start. The stated initial Order of 1 needs reconciliation with the existing zero-based Order contract.
- The other two questions in this batch, Escape canceling only a drag and retaining hover-expanded groups, remain unanswered; no approval is inferred.
- TRD 0.188 becomes Draft 0.189. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Drag cancellation and start-position clarification

- User answered yes to the first-position clarification, interpreted as retaining stored Order = 0 rather than changing numbering, and agreed to Escape canceling only the drag and preserving hover-expanded groups.
- TRD 0.189 becomes Draft 0.190. No full-document approval or implementation completion is inferred.

### 2026-10-07 — CSV structure and invariant values confirmed

- User accepted comma-separated CSV with quoting of commas, quotes and line breaks, and numbers with a decimal dot/no thousands grouping/configured precision plus yyyy-MM-dd dates, independent of Windows settings.
- User answered English to the UTF-8 with BOM proposal. Encoding and intended label language require clarification; no encoding approval is inferred.
- Affects report CSV under BR-028, UC-007-01 and TQ-16. TRD 0.190 becomes Draft 0.191. No full-document approval or implementation completion is inferred.

### 2026-10-07 — English technical text and original business language

- User clarified that all technical information in reports, logs and similar outputs is English; business information is in the user language. Preserve stored business text without translation. This resolves the language question, not CSV byte encoding.
- TRD 0.191 becomes Draft 0.192. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Report CSV UTF-8 with BOM confirmed

- User answered totally agree to using UTF-8 with BOM for CSV exports so business text supports any language. Previously confirmed English technical labels and unmodified business text remain binding.
- Affects report CSV under BR-028, UC-007-01 and TQ-16. TRD 0.192 becomes Draft 0.193. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Export layout, filename and summary encoding confirmed

- User accepted all three proposals: CSV header first with the complete report table and no title/date-range preamble; suggested ReportName_yyyyMMdd_HHmmss.csv using export time with forbidden filename characters replaced and user override; synchronization summary TXT in UTF-8 with BOM containing the displayed summary.
- Affects BR-028/043, UC-007-01, UC-012-01 and TQ-16. TRD 0.193 becomes Draft 0.194. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Empty exports, zero totals and report row ordering

- User accepted all three proposals: empty results remain exportable as headers only; include groups with matching transactions even when totals cancel to zero, excluding groups with no matches; date groups chronological and classification groups in catalog tree order, with CSV retaining displayed order.
- Affects BR-023/026/027/028 and UC-007-01. TRD 0.194 becomes Draft 0.195. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Report currency order, Unassigned and full paths

- User accepted currency catalog order and Unassigned first when matching data exists, then accepted full classification paths after clarification that these appear in report result grouping labels and CSV, not catalog trees or editors.
- Affects BR-026/027/028 and UC-007-01. TRD 0.195 becomes Draft 0.196. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Report sections, totals and negative amount presentation

- User accepted currency headings followed by rows with no expand/collapse, bold currency subtotals after sections and grand total at the bottom under existing calculation rules, and minus signs for negative amounts rather than parentheses.
- Affects BR-026/027/028 and UC-007-01. TRD 0.196 becomes Draft 0.197. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Executable-adjacent daily diagnostic logs

- User accepted daily UTF-8 yyyy-MM-dd.log files and seven-day cleanup at startup and daily, correcting the location to an application-created Logs directory beside the executable.
- On 2027-01-01 the requesting user replaced scheduled cleanup with one explicit cleanup during startup. The filename and seven-day window are unchanged.
- File location is accepted; deployment compatibility with read-only MSIX installation directories needs clarification. No fallback or packaging change is inferred.
- Affects BR-043, OP-051/052 and TQ-08/09. TRD 0.197 becomes Draft 0.198. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Unpackaged first Windows release confirmed

- User accepted running the first Windows version unpackaged from a writable folder, resolving the executable-adjacent Logs location compatibility question. Runtime bundling and delivery format remain unselected.
- Affects Windows deployment and TQ-08/09. TRD 0.198 becomes Draft 0.199. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Diagnostic log clock, retention boundary and secret exclusion

- User accepted all three proposals: local-date filenames and local timestamps with UTC offsets; keep today plus the preceding six calendar dates; exclude passwords, authentication tokens and authorization headers while including operation names and error details.
- Affects BR-043, OP-051/052 and TQ-08. TRD 0.199 becomes Draft 0.200. No full-document approval or implementation completion is inferred.

### 2026-10-07 — ZIP delivery and bundled runtimes confirmed

- User accepted ZIP application-folder delivery and bundled .NET/Windows App SDK runtimes. On the x64 proposal, user replied that this is .NET and compiled libraries will not be distributed; clarify managed compilation versus native dependency architecture before selecting a target.
- Affects Windows deployment and TQ-09. TRD 0.200 becomes Draft 0.201. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Managed .NET compilation and initial x64 delivery

- User agreed to ordinary .NET compilation without Native AOT and an x64 ZIP initially, after clarification of IL versus architecture-specific runtime/native dependencies.
- Affects Windows deployment and TQ-09. TRD 0.201 becomes Draft 0.202. No full-document approval or implementation completion is inferred.

### 2026-10-07 — Local database location and manual update delivery

- User accepted all three proposals: local SQLite database under Data beside the executable; release ZIP excludes user databases/logs/personal settings; manual updates replace application files with the app closed while preserving data/logs/settings, without a version-one built-in updater.
- Affects Windows deployment and TQ-09. Schema compatibility/migration remains TQ-06. TRD 0.202 becomes Draft 0.203. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Database compatibility and automatic migration policy

- User accepted all three proposals: stored schema version checked before opening/accepting a downloaded copy; unsupported newer schema shows Please update the application without changing the database; older schema uses a provided migration automatically, fully applied or rolled back, with no mutation when no migration is available.
- Affects all persistent models, snapshot operations and TQ-06. Representation and synchronization upgrade coordination remain open. TRD 0.203 becomes Draft 0.204. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Schema-version integer, atomicity and pending changes

- User accepted all three proposals: an increasing schema-version integer separate from application version and changed only for compatibility changes; update that integer in the migration transaction; preserve pending changes and synchronization flags during schema-only migrations without marking all records modified.
- Affects all persistent models, migration contract and TQ-06. Physical version storage and synchronization coordination remain open. TRD 0.204 becomes Draft 0.205. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Schema compatibility at synchronization and Master ownership

- User accepted all three proposals: matching Local/Master schema versions before exchanging business changes; mismatch stops synchronization with pending work preserved and an explanation of which side needs updating, without automatic downgrade; only the Master service migrates Master.
- Affects migration/snapshot operations and TQ-06. TRD 0.205 becomes Draft 0.206. No full-document approval or implementation completion is inferred.

### 2026-10-08 — SQLite user_version and initial database handling

- User conditionally accepted all three proposals if SQLite has built-in user_version. SQLite documentation confirms that application-managed header integer. Record its use, explicit known-structure migration for existing version-0 databases, and current structure/version creation together before new database use.
- Affects migration contract and TQ-06. TRD 0.206 becomes Draft 0.207. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Initial schema version and multi-step migration failures

- User accepted version 1 for the first released schema, sequential migrations within one transaction for the entire upgrade chain, and source/target versions plus a short error with technical logging and no automatic retry on failure.
- Affects migration contract and TQ-06. TRD 0.207 becomes Draft 0.208. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Local startup and isolated Master migration

- User accepted all three proposals: check/migrate Local before Ledger or startup sync; serialize Master migration with synchronization using the same per-dataset lock; migrate a candidate Master copy and activate it only after success, preserving the current copy on failure.
- Affects migration/snapshot contracts and TQ-06. TRD 0.208 becomes Draft 0.209. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Master upgrade trigger, snapshot version and sync status

- User accepted migration on first dataset access after updating Master service, publication as a new snapshot with older snapshots unchanged, and no successful-sync/expiry-renewal/Recovery-required reset merely from migration.
- Affects migration/snapshot contracts and TQ-06. TRD 0.209 becomes Draft 0.210. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Non-expired Local2 upgrade with pending business changes

- User confirmed the explained sequence: update Local2 application, migrate its existing local database preserving pending changes/flags, then synchronize with matching Master schema. Never replace it from Master before merging those changes. The explanation explicitly assumes Local2 is not expired and retains Master-service migration ownership.
- Affects migration acceptance scenario and TQ-06. TRD 0.210 becomes Draft 0.211. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Windows 11 and stable runtime/package policy

- User answered No to needing Windows 10, Yes to using the backend .NET major version, and agreed to stable explicitly versioned Windows App SDK/CommunityToolkit.Mvvm packages without previews.
- Affects Windows deployment and TQ-09/15. Exact compatible versions remain to be selected. TRD 0.211 becomes Draft 0.212. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Sync-only remembered token authorization

- User clarified that authorization is for synchronization, not local work, then accepted a server-issued remembered token without saving the password, current-user Windows DPAPI protection, and login again on expired/rejected authorization while preserving local data and pending changes.
- Affects BR-005 and TQ-03. TRD 0.212 becomes Draft 0.213. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Per-Local tokens and same-account reauthorization

- User accepted all three proposals: independent authorization token per registered Local copy; read-only existing login and empty password for reauthorization to the same Master account; canceling login cancels sync but preserves local work and offline access subject to existing expiry/recovery rules.
- Affects BR-005 and TQ-03. TRD 0.213 becomes Draft 0.214. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Token file, missing-token recovery and network failures

- User accepted a separate DPAPI-protected token file under the Windows user profile outside database/UI JSON, reauthentication for missing/unreadable tokens retaining the current Local registration/database, and keeping tokens on connection failures rather than treating those failures as rejected authorization.
- Affects BR-005 and TQ-03. TRD 0.214 becomes Draft 0.215. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Random token, hashed Master storage and replacement

- User accepted all three proposals: cryptographically random 256-bit token with no login/business data; Master persists only its SHA-256 hash associated with owner and Local registration; successful reauthorization replaces and invalidates only that Local copy's previous token.
- Affects authentication contracts and TQ-03. Token encoding, exact schema and lifetime remain open. TRD 0.215 becomes Draft 0.216. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Token lifetime, authoritative clock and ownership scope

- User accepted all three proposals: fixed 90-day token lifetime from issue without per-sync extension, Master UTC clock determines expiration, and every synchronization request checks token ownership of the owner/Master dataset/Local registration. Token lifetime is distinct from Local-copy expiry.
- Affects BR-005 and TQ-03. TRD 0.216 becomes Draft 0.217. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Login case/space rules and exact passwords

- User accepted all three proposals: case-insensitive login matching; trim leading/trailing login spaces before account lookup/creation; case-sensitive password with no trimming or other normalization.
- Affects BR-003/005 and TQ-03. TRD 0.217 becomes Draft 0.218. No full-document approval or implementation completion is inferred.

### 2026-10-08 — PasswordHasher, rehash after login and temporary throttling

- User accepted ASP.NET Core PasswordHasher with salted hash storage, upgrading old hashes after successful verification when requested by the hasher without changing the password, and temporary throttling of repeated failed login attempts without permanent account lockout.
- Affects BR-005 and TQ-03. Exact work factors and throttle policy remain open. TRD 0.218 becomes Draft 0.219. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Login throttling removed from version one

- User rejected all three throttle-detail questions, specifying no limit in the first version. This supersedes the earlier acceptance of temporary throttling; remove attempt limits, cooldowns and failed-attempt lockout from active version-one requirements. Accepted password hashing and rehash behavior remain unchanged.
- Affects BR-005 and TQ-03. TRD 0.219 becomes Draft 0.220. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Master endpoint configuration and token address boundary

- User accepted all three proposals: local-file Master URL configuration without a UI editor, HTTPS for remote connections with HTTP only for localhost development, and reauthorization on address changes without sending the saved token to a different address or losing local data/pending changes.
- Affects BR-005, cloud connection/authentication contracts and TQ-03. TRD 0.220 becomes Draft 0.221. No full-document approval or implementation completion is inferred.

### 2026-10-08 — Endpoint reload, configuration errors and dataset identity

- User accepted all three proposals: read Master URL at startup with restart required for file changes; missing/invalid URL reports a synchronization configuration error without blocking otherwise permitted local work; reauthorization at a different server must match the existing MasterDatasetKey, not merely the login.
- Affects BR-005 and Master connection/authorization contracts. TRD 0.221 becomes Draft 0.222. No full-document approval or implementation completion is inferred.

## Approval

- **Setup / Databases and related synchronization and cleanup.** The requesting user approved the business scope in BRD 0.262 on 2026-12-24. TRD 0.303 points to the editable C# contract set for Rider review. The requesting user will revise the declarations before approval. Detailed signatures and overall architecture approval remain pending.

- Current decision: **Approved for Master/Synchronization inproc; remaining scope Draft/open**.
- Exact TRD version: **0.236**.
- Approver: requesting user, project owner.
- Decision date: **2026-11-11**.
- Source: explicit confirmation in this review conversation ("nfr", Ukrainian "так" typed in English keyboard layout) of the proposed scoped approval.
- Approved scope: agreed Master/Synchronization inproc requirements, including per-batch revisions/snapshots, immutable batches/retry, Candidate preparation/installation, and Currency aggregate deletion/restoration with snapshot-only Local hard deletion.
- Exclusions: unresolved Setup, remote authorization, Azure, host/UI and other full-product contracts remain open.
- Known defects in [bugs](../bugs.md) remain open. Requirements approval does not assert implementation correctness, passing tests or full-product readiness. No production fixes are performed by this metadata update.

### 2026-10-03 — Initial cumulative implementation and validation

- Authorization: requesting user, "Cool. Can we start implementation?" Implement the agreed cumulative maintenance and selected-date transaction reads. This is scoped implementation authorization, not approval of all outstanding TRD proposals.
- Added ICumulativeService.Rebuild for outer callers and internal ICumulativeOperation full/ranged methods. IAppUnitOfWork exposes only repositories. ITransactionEntryRepository.GetPrevious supplies the nullable preceding amount through the EF repository implementation. ICumulativeAmountCommand is injected directly into CumulativeOperation; its implementation resides in DataAccess.EntityFramework.SqLite. Business supplies zero for an absent predecessor.
- TransactionService owns begin/save/recalculate/commit and rollback in the same function. Add, replacement Update, both Draft/Confirmed transitions, Delete and uncapped filtered deletion maintain affected account histories. Account combination rebuilds the destination within its service-owned transaction. Operation and command never inspect transaction context.
- The SQLite command uses one parameterized statement per account. Its window SUM includes an artificial opening-balance row, keeping arithmetic integral and raising overflow rather than promoting an overflowing seed-plus-sum expression to floating point. Deleted entry caches are left untouched; all live Draft caches in scope become zero. Cache writes do not alter synchronization flags.
- All SQLite Guid properties, including primary keys and required/nullable foreign keys, use 16-byte Guid.ToByteArray() BLOB storage. String dataset keys remain TEXT. Amount and CumulativeAmount use signed int64 scaled by 10,000. Existing database files require migration; this change does not migrate or overwrite them. General schema migration remains separate work.
- Implemented full fresh DTO reads, constant MaxTransactionListCount = 300, 301-row overflow detection, newest-first ordering and refresh by displayed IDs without refill. Refresh returns removed IDs for the UI warning; it does not recompute navigation LimitExceeded. The UI should retain navigation metadata until the next navigation query. DateOnly boundaries use the local time zone and are translated to UTC; stored transaction timestamps must be UTC.
- Rebuild completes atomically for all live accounts. The synchronization download/publish workflow must invoke it before exposing a candidate database; that workflow and restart recovery are not implemented in this change. Frontend date-navigation buttons and warning presentation remain UI work.
- Validation: full solution builds with zero warnings/errors; 2,253 existing service tests, 45 existing business unit tests and 10 new local SQLite tests pass. SQLite tests cover binary ID/Position order, Draft/deleted exclusion, ranged seed behavior, old/new account/date changes, state transitions, deletion, uncapped bulk deletion, 300-row navigation/no-refill refresh, account combination, and atomic overflow rollback for add/update/combine.
- Historical statements above that describe these particular contracts or implementations as pending are superseded by this implementation record. Remaining TQ items outside this scope retain their prior status. Account base-currency totals remain calculated from historical entries; no CumulativeBaseAmount was introduced.

### 2026-10-03 — Repository lookup and independent command injection

- User correction: move GetPrevious to ITransactionEntryRepository and remove ICumulativeAmountQuery. The lookup retains its nullable result, scalar projection, ordering and filtering; Business still supplies zero when no predecessor exists.
- IAppUnitOfWork exposes repositories only, alongside its inherited unit-of-work lifecycle. ICumulativeAmountCommand is constructor-injected into CumulativeOperation independently. Service-owned transaction boundaries remain unchanged.


### 2026-10-03 — Dispose context after rollback

- User confirmed that rollback must dispose DbContext. UnitOfWork disposes the transaction and context in finally blocks, including when rollback fails. It does not clear the change tracker to permit context reuse.
- After rollback, callers must discard the service scope and resolve a new scope/context for further work or an explicit retry. SQLite overflow tests verify that the old context rejects use and that a fresh context sees the rolled-back database state.


### 2026-10-03 — Complete Business reads and numeric mappings; correct settings ownership

- User explicitly confirmed existing Business behavior: clearing persisted BalancingAccountId belongs to Setup, potentially through a remote API. Business can only read settings and correct its own detached read result. This supersedes historical decisions requiring Business deletion/combination to clear settings atomically.
- Implemented IAccountGroupService.GetAccountsTree with live groups/accounts, stable ordering, currency labels and detached results. Implemented and registered IConfigService.GetConfiguration through the existing ConfigOperation; missing singleton data fails, and unavailable balancing-account references produce null without writes.
- SQLite now maps TransactionEntry.Rate, CurrencyRate.Rate and TemplateEntry.Amount using exact signed int64 scaling by 10,000, in addition to TransactionEntry.Amount and CumulativeAmount. The same checked converter rejects excess fractional digits and overflow. Existing database schema/data migration remains required separately.


### 2026-10-03 — Remove public Business configuration service

- User correction: Business uses IConfigOperation internally; external configuration access belongs to Setup. Removed Business IConfigService, ConfigService, its DI registration and its two service-facing SQLite tests. IConfigOperation and its DTO remain available for internal use.
- Retired SVC-013 and OP-065 without reusing their IDs. Earlier decisions introducing the public Business service are superseded. No configuration endpoint or registration existed in Dehb.WebApi, so no Web API code required removal.


### 2026-10-03 — Expose transaction and account-tree Web API operations

- Added routes for every ITransactionService operation: aggregate add/update/delete, all five selected-date lists, all five range deletions, displayed-ID refresh, duplication, and both account-balance reads. Added the separate /account-groups/get-accounts-tree read with currency labels.
- Ordinary reads use GET; mutations use POST with JSON inputs. /transactions/refresh-transactions is a read-only POST accepting TransactionRefreshParam because up to 300 GUIDs can exceed common request-line limits. No recalculation or save occurs during refresh. HTTP handlers delegate Business validation and transaction ownership to the service.
- Verified route initialization and HTTP binding using an in-memory ASP.NET Core host, including populated entry lists, 300 refresh IDs, DateOnly account filtering, bulk-delete identity/date forwarding and account-tree service dispatch. No new decision about balancing-editor or favorites-filter ownership is inferred from this API change.


### 2026-10-03 — Frontend owns favorites filtering

- User confirmed that filtering by IsFavorite belongs to the frontend. Business supplies flags and hierarchy identities; the frontend retains favorite rows and necessary ancestor paths under BR-044. This is not an unfinished Business service.


### 2026-10-03 — Frontend owns the unsaved balancing-entry action

- User confirmed that Add balancing entry is a frontend responsibility. On explicit click, the frontend calculates the rounded base-currency total and appends its negative using the configured balancing account and Rate = 1. The existing missing/deleted-account warning and no-change rule remain binding.
- This only changes unsaved editor data. Business validates the complete submitted transaction and derives its state during the ordinary Add/Update operation. No additional Business service or Web API endpoint is required. Earlier unresolved ownership notes are superseded.


### 2026-10-03 — Consistent method naming without Async suffix

- Application-owned asynchronous methods omit the Async suffix, except Shared library wrappers described below. Existing synchronous counterparts use Sync where necessary to prevent overload ambiguity outside those wrappers; return types and asynchronous behavior are unchanged.
- Framework/library calls and required interface members retain their defined names, including IAsyncDisposable.DisposeAsync and IExceptionHandler.TryHandleAsync. The solution editor configuration no longer requires the Async suffix. HTTP route names are unchanged.


### 2026-10-03 — Shared file and directory wrapper naming exception

- User confirmed that IFileService and IDirectoryService wrap library functions and therefore retain Async suffixes on asynchronous methods, matching the wrapped library naming convention. Their synchronous methods keep the corresponding unsuffixed names.
- Apply this exception consistently to the contracts, implementations, mocks and callers. It overrides the general application-method naming rule for these two Shared wrappers. The user has already reverted their names; this change records the convention only and makes no code changes.

### 2026-10-03 — Consolidated API/BFF declaration notes

The former docs/reviews/api-service-contract-additions.md note, based on TRD 0.104, is consolidated here. The following records existing declaration choices, not completed implementations, dependency-injection registrations, an approved wire protocol or resolution of open requirements. Current TRD decisions take precedence over the historical note.

| Interface | TRD operations |
| --- | --- |
| ILocalSetupService (historical Setup signatures) | OP-001/003/004/076 |
| IMasterSetupService (retired) | OP-077/078/079 |
| ISynchronizationService | OP-043–049 |
| IDiagnosticsService | OP-050–052 |
| IReportsService | OP-037–040 |

- DTO-039–041 record historical Setup declarations. The current [Databases contracts](#client-synchronization-contracts-for-databases) replace that path.
- Synchronization: Synchronize is the local application-facing BFF action. It takes only a cancellation token; the caller handles manual/startup/exit admission and implementation obtains owner/registration, known revision and priority from current context and durably captures pending changes. This contract does not define DTO-019 as a cloud upload payload or authorize exposing arbitrary objects/persistent models. TQ-04 still requires a typed change and ordering protocol before cloud synchronization implementation.
- SynchronizeInfo declares status and an optional transfer for the unresolved no-change case. Completion must follow the outcome state; null Transfer alone is not evidence of success.
- DownloadSnapshotInfo declares transfer metadata and a caller-owned Content stream. The transport adapter streams bytes outside JSON; activation and acknowledgement remain separate steps. ReplaceExpiredCopyInfo declares the replacement LocalDatasetKey alongside its transfer so the caller can retain the new registration.
- Diagnostics: GetLatestSyncReport currently returns a nullable result, with null representing no in-session report. WriteDiagnostic uses OperationKey for its string correlation key, rather than OperationId. These are current declaration choices; remaining diagnostic contracts and error details retain their open-question status.
- Reporting: declarations use typed selection, definition and row records. SaveReportDefinition.Id is nullable for create/update. The report JSON persistence format and cleanup-on-every-editor-Save is confirmed; JSON serialization remains proposed.
- Superseded timezone proposal: the historical note and current CalculateReport declaration contain TimeZoneKey. The later confirmed device-timezone decision already makes this parameter unnecessary. Remove it when Reporting contracts are aligned; do not restore the obsolete timezone proposal as a requirement.

Security, durable synchronization protocol, report serialization and other unresolved questions are not settled by this consolidation. The redundant review file is removed; no application code changes are included.

### 2026-10-03 — Temporary documentation artifacts and Git tracking

- /docs/reviews/ and /docs/validation/ are ignored by Git. They hold temporary review notes, validation output, test logs and one-off tooling, not authoritative project documentation.
- Preserve lasting technical decisions in docs/requirements/TRD.md and applicable business requirements in docs/requirements/BRD.md before removing useful temporary notes. Do not rely on ignored files as the only record of a requirement or decision.
- Temporary content may be removed when no longer needed. Source code and maintained test projects remain in the backend solution and are not covered by these ignore rules.


### 2026-10-04 — SQLite and Web API configuration

This section records the user-confirmed first-version configuration and the current implementation. It supersedes the 2026-10-03 initialization notes, including the old connection key, automatic initialization flags, SQL asset copying and request-scoped logger lookup. It does not approve unresolved requirements elsewhere in this Draft.

#### SQLite schema and manual initialization

- All explicit EF model configuration resides in SqLiteAppDbContext. AppDbContext retains entity sets and constructors; AppUnitOfWork does not configure the model.
- All 17 physical table names are singular, matching their entity names. EF mappings, raw SQL, foreign keys and indexes must agree. Quote SQL identifiers such as "Transaction", which is a SQL keyword.
- All Guid properties use 16-byte BLOB storage based on Guid.ToByteArray(), including primary keys and required/nullable foreign keys, preserving binary transaction ordering. String dataset keys retain their text representation. Monetary values and rates use signed integers scaled by 10,000; AmountPrecision and RatePrecision govern calculation and display, independently of that fixed storage scale.
- The user manually initializes and migrates databases for the first version. WebApi startup does not call SqliteDatabaseInitialization, EnsureCreated or EF migrations. Existing plural-table databases require an explicit manual migration or recreation; changing mappings does not rename existing tables.
- Maintained SQL scripts are in backend/DataAccess.EntityFramework.SqLite/Assets: 001-schema.sql, 002-initial-data.sql and role-specific 003-master-test-data.sql or 004-local-test-data.sql. Apply 001, then 002, then exactly one role seed to an empty database with foreign keys enabled. Each seed owns its transaction; do not nest another transaction around it. These scripts are not repeatable migrations.
- Initial data includes five canonical roots, UAH with initial rate 1, Rebalancing, SystemConfig and LocalConfig; AmountPrecision=2 and RatePrecision=4. Optional sample data adds USD/rate, child groups, classifications, accounts, a template and balanced confirmed transactions with cumulative amounts. Fixed dataset identities belong to the local demo.
- SQL assets are maintained for manual execution; automatic copying to host build/publish output is no longer part of initialization. SqliteAssetsTests is an isolated schema/seed validation test, not application initialization. Its output-asset dependency currently needs alignment with manual asset handling; the latest broad test run excluded it.

#### Connection configuration

- WebApi reads ConnectionStrings:DehbSqLite through GetConnectionString("DehbSqLite") and passes the value to UseSqlite. The former top-level SqLiteConnectionString and ConnectionStrings:AppDb keys are superseded.
- Supply a complete SQLite connection string, never just a file path. The current checked-in development value is:

~~~json
{
  "ConnectionStrings": {
    "DehbSqLite": "Data Source=bin/Debug/net10.0/Assets/dehb.db"
  }
}
~~~

- A relative Data Source is relative to the process working directory. The current DI code does not rebase it against the WebApi content root. For other launch locations, release builds or published deployments, configure the appropriate path or an absolute path.
- Standard configuration overrides apply, including environment variable ConnectionStrings__DehbSqLite and command-line key ConnectionStrings:DehbSqLite. Development settings can override appsettings.json.
- SQLite DI currently does not explicitly set Foreign Keys in the connection string; enforcement therefore follows provider/native defaults. Use Foreign Keys=True when explicit connection-level enforcement is required, and enable PRAGMA foreign_keys=ON in the manual SQL session before its transaction.
- The operator supplies the initialized database at the configured path. Do not interpret successful process startup as proof that the schema exists or matches the model.

#### Dependency injection and exception handling

- DbContext uses scoped registration. DI creates it when first resolved and disposes it at the end of the request scope; it is not eagerly created for every HTTP request. Repositories, UOW, cumulative command, Business operations and services remain scoped. Services/adapters that depend on these objects must not capture them in singletons.
- Service methods own transaction creation and commit through UOW. Request scope ownership does not make every request one database transaction. The established rollback behavior disposes the context; further database work then requires a new scope/context.
- Shared singleton registrations: IDateTimeService, IDirectoryService, IFileService, IZipService, ITlsService, IXmlService, IJsonService, ILogService and IMessageService.
- These implementations do not capture request-scoped dependencies. ZipService depends on singleton logging; TlsService uses AsyncLocal logical-flow storage; the in-process publisher uses IServiceScopeFactory and creates a scope per dispatch without retaining handlers. Singleton replacements must retain compatible dependencies and concurrency behavior.
- ISharedContext remains scoped so scoped replacements remain possible. A singleton dependent such as ZipService still requires a singleton-compatible logger replacement.
- The local Web API registers one WebApiExceptionHandler and injects the shared singleton logger. Handled exceptions produce sanitized events in the configured diagnostic directory.
- Program registers problem details and exception handling. Known business exceptions are mapped to their configured HTTP status; unexpected errors return a generic 500 response.

#### Console host and API clients

- Run from backend/Dehb.WebApi with dotnet run --launch-profile http after manually preparing the database. The http launch profile listens on http://localhost:5290. The https profile uses https://localhost:7250 and http://localhost:5290. Both profiles select Development.
- Program enables HTTPS redirection and exception handling, then maps endpoints. OpenAPI is mapped only in Development. Launch-profile ports are development settings, not fixed production endpoints.
- HTTP JSON uses camelCase names, case-insensitive input property matching, no default-value omission and Populate object creation handling. Shared IJsonService is a separate serializer configuration; its converters do not automatically configure HTTP JSON.
- The Dehb Postman collection is maintained at backend/Dehb.WebApi/Assets/Dehb.postman_collection.json, with service folders and function-named requests. Every URL uses {{host-name}}. Set that collection variable to the chosen API root including http:// or https:// and without a trailing slash.
- Earlier initialization commands in manual-test notes that use InitializeDatabase or SeedTestData are superseded by this manual workflow.
- Latest lifetime validation checked the production DI graph with scope validation enabled and singleton reuse across two scopes. The broad run passed 2,311 tests, excluding the SQL-assets test described above. This is historical validation evidence, not a guarantee for subsequent code changes.

### 2026-10-18 — Selectable transaction state

- Supersedes earlier output-only state and reserved-Planned decisions. The editor's first row provides three normal-looking icon toggle buttons with exactly one pressed: Draft, Planned and Confirmed. Existing transactions load their saved state; new transactions default to Confirmed. State changes count as unsaved edits.
- Business remains authoritative: fewer than two entries or a nonzero rounded base total force Draft regardless of selection. Otherwise preserve the selected state. Existing account/rate/date validation remains mandatory. Only Confirmed contributes to balances.

## Quick account filters — 2026-10-18

Implements BRD section “Quick account filters — user request 2026-10-18”; authorized by the same user instruction.

- Keep five nullable account identities with cached display names and a last-stored slot index, initially -1. This is transient UI state, separate from configuration and persistent bookkeeping data.
- On successful explicit account selection: reuse a matching identity without advancing the cursor; otherwise choose the lowest empty index, or (lastStored + 1) modulo 5 when full. Update the cursor only when assigning a new identity.
- Clearing the active filter or activating a shortcut does not erase other slots or move the cursor. Clearing a deleted slot preserves the cursor.
- Render digit-1 through digit-5 icons with their enabled/disabled variants after a separator on the account-filter row. Use account names as tooltips and accessible labels; disable empty slots.
- Before activating a stored identity, read live accounts. If absent, clear only that slot and show a deletion message; if it was the active filter, clear the filter and reload all transactions. A failed account read reports the error and preserves slot data. For an existing account, refresh its cached name, apply its identity and reload transactions.
- The cached Ledger view owns slots throughout navigation in the running application. No database, API or uisettings schema changes are required.
- Verify all three BRD insertion sequences, lowest-empty priority, name refresh/deduplication, cleared-slot contents and cyclic replacement.

### Transaction grid column settings

- transactionGrid.dateWidth (120), rangeWidth (120) and accountWidth (320) configure the Ledger date picker, period combobox and account-filter textbox. These properties are siblings of columns.

- transactionGrid.columns stores dateTime=120, description=440, state=80, amount=160, cumulativeAmount=160 and currency=80 in logical pixels. Header and rows share fixed column widths with centered headers and the shared row height. State displays Draft, Planned or Confirmed in a separate column.
- With an account filter, display all six columns. Without an account filter, hide Cumulative Amount and add its configured width to Description (600 by default), preserving the total content width (1040 by default). This interprets the user wording “amount filtering” as the existing account filter.

### 2026-10-20 — Master domain and independent provider contracts

- User confirmed Master.Contracts, Master.Impl and the Master.Azure infrastructure host, with Adapters.Master.Azure implementing the remote provider boundary. Synchronization.Impl may reference Master.Contracts for its in-process adapter; the executable/test host selects Master.Impl.
- IMasterAdapter belongs to Synchronization.Contracts and owns provider-independent DTOs. IMasterService belongs to Master.Contracts and owns separate DTOs. Each adapter maps between these contracts; Synchronization.Contracts must not reference Master.Contracts.
- Added the four projects and the Master server contract for existing-Local authentication, synchronization, outcome lookup, cancellation, snapshot download, acknowledgement, recovery and expired-copy replacement. Initial Master provisioning is outside this increment.
- Current declaration choice: explicit Master authorization carries token, MasterDatasetKey and LocalDatasetKey; authorization and ownership checks must also apply in-process. Synchronize carries attempt identity, known snapshot version, schema version, priority and opaque ChangesJson.
- ChangesJson is a placeholder pending the separately agreed JSON-format discussion, not approval of a wire schema. Multi-batch identity, ordering and replay representation remain unresolved under TQ-04. Provider mappings, service implementations and Azure endpoints are not implemented by this scaffold.

### 2026-10-21 — Exchange.Models synchronization document DTOs

- User approved SyncContainer with FormatVersion, SchemaVersion, MasterDatasetKey, LocalDatasetKey and ordered Batches; SyncBatch with SyncKey, UTC CreatedAt, captured Priority and Added/Updated/Deleted collections; SyncObject with stable protocol Type, Guid Id, nullable int64 EditRevision, ModificationType and Properties.
- Batches retain array order rather than timestamp order. Capture priority with each immutable batch so retries do not inherit later settings changes. EditRevision preserves null creation, zero unknown-accepted and positive Master revision semantics. No client-assigned UpdateRevision is included; Deleted membership expresses deletion without an outgoing DeleteRevision.
- Properties is Dictionary<string, JsonElement>, preserving native JSON values rather than strings containing serialized JSON. Content changes carry complete business content; Order-only changes carry ordering data. Transaction/template entries remain nested parent aggregate content. Protocol type names require an explicit supported-type mapping, never arbitrary CLR type loading.
- Added independent DTO records and enums to Exchange.Models. Explicit camelCase JSON names and populate attributes support initialized get-only collections through IJsonService. Format/schema values, supported type/property catalog, input validation and merge implementation are separate work; declaring these DTOs does not implement synchronization or change the existing opaque ChangesJson API.
- Verification: IJsonService round-trip preserves batch order, all collections, UTC, nullable/zero/int64 revisions, combined flags and native nested JSON values. Confirmed correction: IJsonService defaults leave ReferenceHandler null and retain Populate. Exchange documents use default options without caller overrides. Cyclic object graphs fail serialization rather than silently omitting cyclic references.

### 2026-10-21 — Local capture operation implementation

- Implemented ICaptureChangesOperation.Run as read-only batch construction. It reads the single Local configuration for priority, allocates a new SyncKey, obtains UTC capture time from ISharedContext and reads all sixteen tracked repositories sequentially through IAppUnitOfWork.
- Current explicit protocol type names: currency, currencyRate, accountGroup, categoryGroup, correspondentGroup, projectGroup, templateGroup, reportGroup, category, correspondent, project, account, template, transaction, report and systemConfig. Catalog content contains name/description/isFavorite and parentId or groupId. Specialized mappings add their scalar business fields and foreign keys, never navigation graphs.
- Transactions and templates include entries ordered by Position, carrying entry identity, account identity, position and amount, plus rate for transactions. CumulativeAmount and computed IsInitial are excluded. Saved Report.Json remains its existing string-valued business field. Local configuration is not an exchanged object.
- Creation includes full content and initial catalog order. Content updates include full content; order is included only for creation, deletion or the Order flag. Order-only changes contain only order. Deletion includes full content for replay evidence; never-captured deleted creations and already-captured rows are omitted.
- The operation changes no entity revision or flags, deletes no rows and performs no file write or commit. Caller orchestration must prevent intervening edits and coordinate durable batch persistence with acceptance. Empty capture returns an empty batch; sending/cleanup decisions remain with orchestration. IAcceptCaptureOperation is implemented separately below.

### 2026-10-21 — Bulk Local capture acceptance

- Implemented IAcceptCaptureOperation.Run(CancellationToken) without a batch parameter, following the accepted no-intervening-edits invariant. It calls HardDelete for all sixteen tracked repositories before calling any AcceptChanges method.
- Physical cleanup uses the caller-secured replay data and includes never-submitted deletions omitted from the exchange batch. This supersedes the earlier requirement to retain every submitted soft-deleted Local row until snapshot installation, provided the captured batch is durable and crash recovery is coordinated. Master deletion-marker retention is unchanged.
- Deletion order puts SystemConfig, transactions/templates/reports, accounts and currency rates before their referenced catalog entities; group deletion follows element deletion and Currency is last. Owned entries are deleted by the existing database cascades. LocalConfig and entry repositories are not directly accepted.
- The operation owns no transaction or persistence boundary. The synchronization service must secure the batch, prevent edits between capture and acceptance, use a fresh tracking scope, resolve live references and wrap the whole acceptance call in its transaction. Failures propagate for caller rollback. In particular, surviving references such as SystemConfig.BalancingAccountId must be resolved before hard-deleting their targets; this operation does not silently rewrite configuration or other live business data.

### 2026-10-21 — Remove client synchronization trigger input

- ISynchronizationService.Synchronize accepts only CancellationToken. Removed its input DTO and SynchronizationTrigger enum. The caller owns trigger-specific scheduling, connectivity and UI behavior; recovery retains its separate operation. Master service and adapter upload DTOs remain unchanged.

### 2026-10-21 — Single client synchronization workflow API

- User selected one ISynchronizationService.Synchronize operation coordinating authorization preflight, capture/persistence/acceptance, remote submission, download, validated installation and acknowledgement. Removed public GetOutcome, Cancel, Download, Acknowledge, Recover and ReplaceExpired methods and their unused client DTOs. SynchronizeInfo now exposes only workflow status; transfer descriptors remain internal. AuthorizationRequired is an explicit client status.
- Added CheckAuthorization(MasterAuthorization?, CancellationToken) to IMasterAdapter and its corresponding Master service contract, retaining independent authorization DTO types. False means credentials are required; connectivity failures propagate as errors. Preflight never replaces per-request authorization and in-process execution must apply the same checks.
- Added scoped internal IDownloadOperation/DownloadOperation and IAcknowledgeOperation/AcknowledgeOperation scaffolds. Download.Run is intended to return the actual installed version after candidate validation, Local-setting preservation, cumulative rebuild and activation. Acknowledge.Run receives that installed version. Both implementations currently throw NotImplementedException; the complete client service remains unimplemented.
- The UI cancel action uses CancellationToken instead of a separate client Cancel method. Cancellation cannot roll back Master publication. Existing remote adapter/service operations remain available for outcome resolution and recovery; removal from the client API does not remove these responsibilities.
- Recovery may skip capture/persistence/acceptance only for state already durably captured and accepted. It must retain original SyncKeys, resolve uncertain remote acceptance, avoid replaying accepted batches, and finish pending download/installation/acknowledgement. New uncaptured edits still require capture. Saving JSON and accepting Local tracking require one atomic persistence boundary; a separate file write is not part of a SQLite transaction. The proposed SQLite outbox and workflow recovery orchestration are not implemented here.
- GetOutcome resolves whether Master accepted a particular attempt; Recover resolves prior work and selects a recovery snapshot; ReplaceExpired registers a replacement copy after the explicit user Download choice. Ordinary retries must not silently invoke expiry replacement or discard unsynchronized work. The single-method UI interaction for explicit expiry consent remains to be specified.

### 2026-10-21 — Retry through Synchronize and explicit expiry replacement

- This decision supersedes the earlier separate GetOutcome/Cancel/Recover API declarations, including OP-044/045/048, and the single-method expiry question above. ISynchronizationService exposes Synchronize(CancellationToken) and ReplaceExpired(CancellationToken). Each returns its own application-facing outcome containing Status; the UI does not sequence download, installation or acknowledgement.
- Removed GetOutcome, Cancel and Recover from IMasterAdapter and IMasterService and removed their unused SyncIdentity DTOs. Synchronize must resolve durable attempts internally and merge only previously unseen batch identities in document order. Existing attempt identity remains separate from the immutable batch identities inside ChangesJson; retrying the same attempt must retain its payload and identities.
- Ordinary Synchronize checks authorization, captures uncaptured changes, appends only a nonempty batch, atomically persists replay data with Local acceptance, submits pending batches, downloads and validates the returned snapshot, installs it with a durable installed-version/pending-acknowledgement checkpoint, acknowledges that installed version, then clears the saved synchronization document. Empty capture does not append a batch, but never-captured deleted rows may still require local acceptance cleanup.
- Keep saved batches until acknowledgement succeeds. A restart after installation resumes acknowledgement using the recorded installed version without recapturing or reinstalling that completed work. A lost acknowledgement response is handled by repeating the idempotent acknowledgement. A crash after acknowledgement but before cleanup is handled the same way.
- The UI cancel action uses CancellationToken; no remote cancellation endpoint is required. Master may finish an accepted request after the caller cancels. Cancellation must not split replay-data persistence from Local acceptance, or database activation from its durable recovery checkpoint. A JSON file write and a SQLite transaction are not inherently atomic; the concrete persistence/recovery mechanism remains implementation work.
- ReplaceExpired is a separate explicit user Download action after Master confirms Local-registration expiry. It coordinates authorization, replacement registration, download, validated installation and acknowledgement, preserving Local settings and never uploading expired unsynchronized work. This does not change BR-041/042 disposal timing. Authorization-token expiry alone still requires reauthentication, not Local replacement.
- Retrying replacement for the same expired registration must resume the same replacement registration rather than allocate another Local copy. Its installation and pending acknowledgement also require durable recovery state.
- These changes define the contract and workflow requirements. Full client orchestration, Master deduplication/registration behavior, atomic persistence, snapshot installation and provider implementations remain unimplemented.

### 2026-10-21 — Provider-owned token access and Windows token store

- User selected ITokenStoreAdapter as the synchronization token-storage boundary. Its independent TokenStoreScope contains the configured Master address, MasterDatasetKey and LocalDatasetKey; Read/Save/Delete operate only on that exact scope. The store does not authenticate users or determine token expiry.
- IMasterAdapter no longer accepts raw-token MasterAuthorization. Calls carry nonsecret MasterIdentity instead; the provider retrieves its own scoped token for every protected call. Existing registration identifiers in commands must match that identity. Authenticate validates returned dataset/registration identity and saves the token before returning nonsecret Identity/ExpiresAt metadata. Failed persistence cannot be reported as completed authentication.
- Removed only the client adapter's MasterAuthorization DTO. IMasterService retains its independent authorization contract; HTTP hosting and real in-process adapters must still supply and validate authorization. A test fake may bypass authentication, but merely running in-process does not authorize access.
- Added the WinUI TokenStoreAdapter and host DI registration. It stores only current-user DPAPI-protected bytes under LocalApplicationData/DoubleEntryHomeBookkeeping/Tokens. Scope hashes name separate files, and scope bytes also bind DPAPI decryption. This resolves the previous token-directory/filename choice. Encrypted temporary-file replacement protects existing tokens from interrupted writes; missing, unreadable or corrupt tokens require authentication again.
- Provider requests must use HTTPS except localhost development, send tokens only in the authorization header to their configured Master address, and exclude passwords/tokens/headers from diagnostics. Token storage rejects addresses with credentials, query or fragment. A different address, dataset or registration cannot reuse another scope's token. Network errors must not delete stored authorization.
- Windows storage is implemented and registered. Azure/in-process Master adapters and synchronization orchestration remain scaffolds; their eventual implementations must consume this contract, perform the documented mappings and retain all server-side ownership checks.

### 2026-10-21 — Separate Windows token-store adapter project

- User required the Windows token-storage implementation in a separate adapter project rather than inside Dehb.WinUi. Renamed to Adapter.WinUi on 2026-10-23; its TokenStore folder contains TokenStoreAdapter. The Windows-targeted project owns the DPAPI dependency and registers its adapters through WinUiDiConfiguration.AddAdapterWinUiModule.
- Dehb.WinUi references the adapter project and selects it during host composition. ITokenStoreAdapter and its scope remain in Synchronization.Contracts. The existing token-store tests now reference the adapter directly, without the application host.
- Token protection, storage location, scope isolation and read/save/delete behavior remain unchanged.

### 2026-10-21 — Shared synchronization persistence and transactional batch application

- SystemConfig.CurrentRevision replaces the proposed separate MasterState singleton. SystemConfig has no BalancingAccountId, EditRevision, DeleteRevision or ModificationType and does not implement ITrackedEntity. It is excluded from Local capture/acceptance; its repository is ordinary IRepository. Initialization settings remain immutable on Local. Removed the obsolete Setup SaveConfiguration contract because no editable System settings remain.
- The existing fixed rebalancing-account GUID is now named EntitiesIds.BalancingAccountId. Business AccountService rejects direct deletion and combination with this account as the source; updates and moves remain valid. WinUI balancing and related filtering use this constant. CurrencyService already rejects base-currency deletion; CurrencyRateService already excludes every initial rate from deletion.
- Added untracked shared-schema entities LocalRegistration (Id: Guid; LocalDatasetKey: string; SyncDateTime: nullable UTC DateTime; SyncRevision: long) and LocalSyncBatch (Id: Guid; LocalRegistrationId: Guid; LocalRegistration navigation; SyncKey: string; Revision: long; PayloadHash: string). SyncDateTime is null before initial acknowledgement; SyncRevision defaults to zero.
- LocalDatasetKey is unique within the database. LocalSyncBatch has a unique (LocalRegistrationId, SyncKey) index and a restrictive foreign key to LocalRegistration, preventing silent removal of deduplication evidence. Registration retirement and receipt retention require explicit Master lifecycle handling.
- Both metadata tables belong to the shared business schema used by Master and Local, superseding the earlier PM-014 placement of registration acknowledgement metadata in Admin.db. Local does not capture or merge these rows. Owner credentials and authentication token hashes remain separate administration data and must never be exported in a business snapshot.
- User approved one SQLite transaction per applied batch, including business changes, LocalSyncBatch receipt and SystemConfig.CurrentRevision. Copy-and-restore of the live Master is not the rollback mechanism. Consistent file snapshots remain necessary for download; snapshot publication and concurrent Master serialization remain separate implementation work. SyncAttempt/AttemptKey are not required for batch deduplication.
- Fresh test database creation uses 001-schema.sql followed by 002-initial-data.sql (user_version 2), then 003-master-test-data.sql or 004-local-test-data.sql for the selected database role. User requested no migration scripts; existing databases are not upgraded by these creation scripts.
- Added repositories, mappings and DI registrations for both metadata entities. Persistence tests cover identity/FK constraints, UTC acknowledgement round trips, complete rollback/commit of business data plus revision plus receipt, and fresh schema creation. The Master merge service itself remains unimplemented.

### 2026-10-22 — Typed Local and Master data access

- User rejected the separate-container prototype. Local and Master instead share one DI container and use ILocalAppUnitOfWork / IMasterAppUnitOfWork, with LocalAppUnitOfWork / MasterAppUnitOfWork derived from abstract AppUnitOfWork.
- Concrete LocalAppUnitOfWork and MasterAppUnitOfWork live in DataAccess.EntityFramework.SqLite and receive LocalAppDbContext and MasterAppDbContext directly, without FromKeyedServices attributes. The shared abstract AppUnitOfWork remains in DataAccess.EntityFramework. SQLite modules own concrete unit-of-work registrations.
- LocalAppDbContext and MasterAppDbContext derive from abstract SqLiteAppDbContext and reuse the same persistence model. LocalSqLiteDiConfiguration selects DehbSqLite; MasterSqLiteDiConfiguration selects DehbMasterSqLite. Both modules can coexist in either registration order or run independently.
- Repository and cumulative-command registrations are keyed by the corresponding unit-of-work interface type. Each unit of work lazily resolves its own keyed repositories, which share its context and transaction. These registrations use one container without nested service providers.
- Existing unkeyed IAppUnitOfWork, AppDbContext, repository and cumulative-command consumers remain Local aliases. Master consumers must select IMasterAppUnitOfWork and the matching keyed command. Master registration never replaces a Local alias.
- Current Client hosts select the Local module. Master service composition and synchronization execution remain separate implementation work; this change does not create or replace database files.

### 2026-10-22 — Simplified Master synchronization contracts

- IMasterService no longer exposes Authenticate or CheckAuthorization and receives no raw token or MasterAuthorization DTO. Infrastructure validates credentials/tokens and authorizes requested Master/Local identities before invoking business methods; Master still validates registration state and synchronization rules.
- Synchronize accepts SynchronizeRequest containing the shared Exchange.Models SyncContainer. No duplicate request-level attempt key, schema version, priority or opaque ChangesJson remains. SynchronizeInfo returns only Revision, observed after all submitted batches have been applied or recognized as already applied. Per-batch transaction and retry deduplication rules remain unchanged.
- Download accepts DownloadRequest (MasterDatasetKey, LocalDatasetKey, MinimumRevision). It selects the latest consistent snapshot at snapshot creation, without requiring a prior synchronization or transfer descriptor. MinimumRevision is only a lower-bound validation; the returned DownloadInfo contains the actual Revision and caller-owned Content stream.
- A clean Local can download a newer snapshot independently. For ordinary nondestructive download, check both uncaptured database changes and durable pending JSON batches; empty tracking flags alone do not establish that no unsynchronized work exists. OP-073 was subsequently deferred on 2026-11-13; no explicit discard alternative is included in the current increment.
- Acknowledge accepts AcknowledgeRequest (MasterDatasetKey, LocalDatasetKey, InstalledRevision) and returns AcknowledgeInfo with IsSuccess. It acknowledges successful installation, updates LocalRegistration.SyncRevision and SyncDateTime, and must be idempotent without allowing older receipts to decrease SyncRevision.
- Removed the obsolete Master authentication, progress/status and duplicate priority DTOs. ReplaceExpired workflow remains deferred; its input is named ReplaceExpiredCopyRequest (request), its raw-token parameter was removed, and its payload fields and result remain unchanged. Its legacy transfer DTO remains until that workflow is discussed.
- These changes affect Master.Contracts. Client adapter DTOs remain independent, and provider implementations and runtime enforcement of these rules remain implementation work.

### 2026-10-22 — Bundled currency catalog and stable identity

- CurrencyProfile now includes Id. Business.Impl/Assets/currencies.json contains 152 profiles generated once from this development runtime's RegionInfo data; future updates maintain this file without regenerating existing IDs. The UAH and USD identities match the existing SQLite seed scripts.
- The asset copies to output and publish Assets/currencies.json. CurrencyOperation reads it through ISharedContext.FileService and JsonService, validates unique nonempty IDs and uppercase codes, and caches profiles per operation instance. Runtime currency enumeration and network access are not used.
- CurrencyService.Add uses the catalog ID. An active currency is rejected as before. A soft-deleted currency is restored with its name, favorites and EditRevision preserved; restoration marks Content, appends it to the live order and marks Order if its position changes. Its initial rate is created if absent, otherwise updated/restored with its existing identity and revision. Dated history is preserved. Currency and initial-rate writes use one SaveChanges boundary.
- Physical deletion permits subsequent creation with the same catalog ID and new-row tracking metadata. EntitiesIds.BaseCurrencyId was removed; consumers use SystemConfig.BaseCurrencyId. No existing database migration is introduced; catalog identities retain compatibility with the committed SQL seed currencies.
- For Master merge implementation, independently created currencies match by permanent Id and use content priority. CurrencyRate records match by (CurrencyId, Date), retaining the Master row ID when a match exists and resolving values with the agreed content rules. These merge rules are approved separately from this client currency implementation.

### 2026-10-22 — Master batch application operation

- Added internal IApplySyncBatchOperation and ApplySyncBatchOperation in Master.Impl, registered through AddMasterModule. Run receives SyncBatch, the submitting LocalRegistrationId, the allocated positive revision and an optional cancellation token. It uses IMasterAppUnitOfWork and the Master cumulative command.
- The caller must serialize Master writes and start a transaction before Run. The operation saves entity changes but does not commit, allocate a revision, write CurrentRevision or create the receipt. The caller skips accepted SyncKeys, persists the new revision and LocalSyncBatch receipt, then commits; any failure or cancellation requires rollback and a fresh unit-of-work scope. MasterService orchestration remains separate work.
- Explicit property allowlists cover the 15 captured entity types. Unknown types, incomplete or extra fields, invalid revisions/flags, duplicate objects, malformed entries and unresolved references reject the batch. Transaction and template entries are whole aggregates; existing entry identities cannot move between parents. Entry changes never merge individually across competing parent versions.
- Matching entity revision accepts incoming content. Stale content uses batch priority, except that incoming content wins if the current entity revision's receipt belongs to the same Local. Changed accepted content and restorations receive the supplied batch revision; accepted deletions set both EditRevision and DeleteRevision. Unchanged content retains its revision. Master modification flags remain None.
- Currencies match permanent Id, including independent creation of the same identity. CurrencyRate matches CurrencyId and Date and retains the existing Master Id; its key cannot be changed through an existing rate Id. Multiple changes to one currency/date pair in a batch are rejected. Other unrelated creation identity collisions fail rather than silently overwriting data.
- Order flags win independently of content priority. New members use their creation Order. Final live subgroup, element and currency sequences normalize separately by Order then canonical GUID string. Content revisions do not advance solely because ordering changed.
- Accepted live dependents restore required accounts, currencies, classifications, groups and ancestor chains. Roots, the permanent balancing account, base currency and required initial rates remain protected. Account currency stays immutable. Existing rate history alone does not force a deleted, unused currency to be restored. Cycles preserve preferred edges where possible; a corrected edge returns to its original valid parent or the root. Unique-name collisions preserve the preferred name and append repeated _1 without taking an already distinct name. Corrections use shared logging.
- Accepted numeric content is normalized using configured precision and checked storage bounds. Entry accounts, positive/base rates, UTC timestamps and transaction state are validated; incomplete/unbalanced transactions become Draft. Affected cumulative amounts are rebuilt inside the caller transaction. Numeric or database failures cannot be published as a partial batch.
- The operation currently reads the Master entity sets into detached memory to validate the resulting graph. Entry lookup is indexed by parent in memory. Both synchronous and asynchronous unit-of-work saves clear EF tracking only after a successful save, allowing consecutive batches in one scope. Repository updates and entry removal retain strict duplicate-instance detection before saving. Failed or cancelled saves retain tracking; clearing tracking does not commit an enclosing transaction. SQLite restores UTC DateTimeKind on transaction reads, matching the existing UTC storage convention.
- Added UnitTests.Master with SQLite-backed coverage for merge priority, same-Local provenance, stable currency/rate identities, all supported types, dependency restoration, protected rows, hierarchy, names, ordering, aggregates, malformed input, cancellation and rollback after cumulative overflow. Existing SQLite tests cover the affected DAL paths.

### 2026-10-22 — Master synchronization coordinator

- Implemented and registered IMasterService.Synchronize. It accepts exchange format/schema version 1, verifies the configured Master identity and registered Local, and processes batches in their stored order. Infrastructure still owns caller authentication and dataset authorization.
- MasterService.Synchronize acquires IStorageLock through IStorageLockFactory for the requested Master database object before database access and holds the handle across all batches and transaction cleanup. Contention raises MasterBusyException without waiting or retrying. Caller cancellation and the handle's CancellationToken both stop processing; disposal releases ownership on success, failure or cancellation.
- Each batch still begins a database transaction before registration, receipt and revision reads. The current SQLite provider serializes writers through its non-deferred transaction. The Local lock coordinates scopes within one application provider; the Azure lock uses a shared Blob lease across workers. Independent-provider SQLite tests continue to verify database-level serialization separately from the service-level busy policy. MasterService opens storage under that access, binds its unused scoped unit of work to the prepared local database path, and publishes each newly committed batch before processing the next one.
- IMasterStorageOperation and IMasterStorageSession are internal interfaces in Master.Impl/Operations/MasterStorage. Open receives the Master dataset key and the existing opaque IStorageLock, and returns an IMasterStorageSession exposing StoragePath and asynchronous disposal. Publish and Close belong to IMasterStorageOperation, as updated on 2026-10-25. MasterService owns this session's lifetime. DataAccess.Contracts has no dependency on Master.Contracts and exposes only local database operations through IMasterAppUnitOfWork; Azure SDK types and lease identifiers now remain inside Shared.Azure, as updated on 2026-10-25.
- LocalMasterStorageOperation in Master.Impl uses the host's dataset-to-file mapping, requires an existing file, and leaves publication and cleanup as no-ops for persistent files. MasterDiConfiguration.AddLocalMasterStorage registers this implementation. RemoteMasterStorageOperation in Master.Impl creates a unique temporary directory per session. Its processor-based access and separate host registration are defined in the 2026-10-25 update below.
- Blob downloads and uploads carry the existing lease identity and observe caller cancellation and ownership loss. Publish consumes a separate completed standalone snapshot; SQLite backup creation remains a DAL responsibility. Failed publication invalidates the session because the remote outcome may be uncertain. Disposal removes owned temporary files after persistence resources are closed, preserves external caller-owned snapshots and never releases the borrowed access handle. Partial download failures also clean up their temporary directory.
- IMasterAppUnitOfWork.OpenSession binds the unused context to the session's existing local file with connection pooling disabled. CreateSnapshot uses SQLite BackupDatabase after transaction commit, including committed WAL data in a standalone file. CloseSession disposes the scoped context before storage cleanup. Master SQLite registration requires IConfiguration containing the DehbMasterSqLite connection string, including in tests; the parameterless overload is removed. Storage preparation can still supply the working-copy path through OpenSession.
- MasterService deletes each temporary snapshot after publication or failure, closes the database, disposes storage and then releases access. Snapshot or upload failure after commit does not attempt transaction rollback and prevents later batches from running. For remote storage, only published batches are durable; retry uses a fresh scope/session, downloads the authoritative database and checks its receipts to resolve a failed or uncertain upload. Empty containers and already-applied batches require neither backup nor publication. Local commits persist directly; its Publish remains a no-op.
- Lookup uses LocalRegistrationId + SyncKey. Matching receipts are skipped; changed payloads under the same identity are rejected. SHA-256 fingerprints sort JSON object members recursively and ignore insignificant whitespace and string escaping. Array order and numeric representations are preserved. The submitted container is copied through IJsonService before asynchronous processing.
- A new batch receives CurrentRevision + 1. ApplySyncBatchOperation changes, LocalSyncBatch receipt and updated SystemConfig.CurrentRevision commit in one transaction. Failure or cancellation rolls back the current batch with an uncancelled cleanup token, stops processing and preserves earlier commits. Retry uses a fresh scope after rollback and deduplicates earlier receipts. Revision exhaustion is rejected.
- Successful completion returns the Master revision observed in the final transaction. Empty or fully repeated submissions do not allocate a revision. Synchronize does not update LocalRegistration.SyncDateTime or SyncRevision; these remain acknowledgement responsibilities.
- Superseded by the subsequent no-expiry decision: Synchronize accepts registered Local copies regardless of SyncDateTime, including null. The expiry check and LocalCopyExpiredException were removed.
- Download and Acknowledge remain unimplemented in MasterService; this change implements submission only. ReplaceExpired was removed by the subsequent no-expiry decision. No SQL migration or schema change is required.

### 2026-10-22 — Remove Local inactivity expiration

- Synchronize does not compare SyncDateTime with the clock. Null, recent and arbitrarily old acknowledgement timestamps are admissible; normal authorization, schema, registration and merge checks still apply.
- Removed ReplaceExpired from IMasterService, IMasterAdapter and ISynchronizationService, its exclusive DTOs, the LocalCopyExpiredException and Expired operation-state members. Other enum numeric values are preserved. Authorization-token expiration remains separate and unchanged.
- SyncDateTime and SyncRevision remain acknowledgement history and deletion-retention metadata. Inactivity cannot remove registrations, discard batches or make deletion markers eligible for cleanup. Under the 2026-12-12 clarification, all Locals that have completed their first acknowledgement must acknowledge deletion before Master can hard-delete its marker. Inactive copies in that set can delay this indefinitely.
- Regression tests merge and safely retry batches after 89, 90, 91 and 3650 days of inactivity; no first acknowledgement is also accepted. Historical requirements for expiry, disposal and replacement are superseded, including BR-041/042, BC-011/FR-011, UC-011-01/02 and OP-049.

### 2026-10-23 — Shared filesystem access

- Production consumer classes in business, adapters, DAL and WinUI receive ISharedContext through explicit constructors and retain it in a field. Their ordinary methods and helpers take only the specific services needed, supplied from that context. Do not call static File/Directory methods in consumers. Tests may use direct filesystem access; Shared.Impl remains the platform implementation boundary. The constructor and method distinction is defined in the confirmed conventions above.
- Token adapters and Master storage operations use scoped registrations to match ISharedContext. Master locks remain singleton. File-stream options, cancellation, token replacement and owned temporary-directory cleanup retain their existing behavior.
- WinUI owns a shared-services scope from startup through window closure. Consumer classes receive the context through constructors; settings and window-placement helper functions receive only the file/directory services they need. Business-service calls retain their existing per-call scopes.

### 2026-10-24 — Project-independent object storage

- Shared.Contracts.Storage defines IStorageProcessor with asynchronous List(searchPattern, cancellationToken), Read(objectName, destination, storageLock, cancellationToken), Write(objectName, source, overwrite, storageLock, cancellationToken), Delete(objectName, storageLock, cancellationToken) and Exists(objectName, storageLock, cancellationToken). IStorageProcessorFactory.CreateProcessor() creates a processor with fixed connection settings. This supersedes IStorageService and the per-call StorageObject/BlobStorageObject descriptors.
- List matches the entire relative object name using ordinal, case-sensitive comparison and `/` separators on both providers. `*` matches zero or more characters and `?` matches one character. Both can match `/`, so `*.db` includes nested databases. Other characters are literal. Azure can narrow the listing using the literal prefix before the first wildcard and must apply the full pattern to the results. An accessible location with no matches returns an empty list. Access errors propagate.
- Factories retain dependencies only and do not cache processors or operation state. CreateProcessor reads current host configuration and creates a fresh processor; existing processors retain their original settings. Factory creation performs no file, network or container-provisioning operations.
- The executable host loads appsettings.json and registers IConfiguration. Factories consume that abstraction, preserving normal host/environment overrides. LocalStorageProcessorFactory reads fileStorage:Root. Relative roots resolve against AppContext.BaseDirectory. Missing or blank roots fail processor creation; the configured directory and parent directories must exist when operations run.
- BlobStorageProcessorFactory reads blobStorage:StorageUri and optional blobStorage:Retry settings (Mode, MaxRetries, Delay, MaxDelay and NetworkTimeout). StorageUri must be an HTTPS container URL without credentials, query or fragment. Missing/invalid settings fail processor creation. Retry delays use TimeSpan strings; omitted retry settings retain SDK defaults.
- The Azure factory creates a BlobContainerClient for each processor. The processor reuses that client and creates BlobClient for each object operation. The host can supply TokenCredential; Shared.Azure registers a reusable DefaultAzureCredential only when none is supplied. Credentials and raw tokens are not stored in appsettings.json. Production factories use the SDK default transport and expose no transport dependency. Processor tests use TestBlobStorageProcessorFactory to supply clients with an in-memory transport; this setup is confined to the test project.
- AddSharedModule selects the Local factory through AddLocalStorageModule. AddSharedAzureModule registered afterward selects the Azure factory. Only IStorageProcessorFactory is registered: processors require runtime configuration and are obtained through CreateProcessor. ISharedContext does not hold a processor. Shared.Azure retains all Azure SDK dependencies.
- All four processor operations accept optional IStorageLock before CancellationToken. The caller acquires and disposes the lock; processors neither acquire nor release it. Operations combine caller cancellation with the lock ownership-loss token and observe cancellation before and after I/O. Cancellation does not undo completed storage changes.
- Azure applies the supplied lock LeaseId to Read, Write, Delete and Exists request conditions. The lock must identify the same object and blob URI. Lease failures propagate, including from Exists and Delete. Write with overwrite=false also retains If-None-Match: *. Omitting a lock supports ordinary operations: reads do not require a lease, but writes/deletes against an actively leased blob require the matching lease identity.
- Local processors observe a supplied lock token; locking remains cooperative within the Local factory registry. Callers select the matching lock and keep it alive through the operation. Processors do not add cross-process file locking.
- Read and Write accept caller-owned streams, use their current positions and leave them open. Read requires a writable destination. Missing reads throw. Write requires a readable source and publishes a complete object atomically. With overwrite = false, reject an existing destination at commit time, including one created concurrently. With overwrite = true, create or replace the destination atomically. Failure or cancellation before publication leaves the destination unchanged. Verify both modes for file and blob storage, including concurrent creation and interrupted transfers.
- Delete succeeds when the object is already absent. Exists returns false only for a missing object. An unavailable Local root, missing Azure container, access denial or service failure must not be reported as object absence. Local uses IFileService.GetAttributes rather than File.Exists, which suppresses failures. Azure treats only BlobNotFound as absence.
- LocalStorageProcessor delegates filesystem access to IFileService, rejects rooted object names and lexical traversal outside its fixed root, and checks root availability for every operation. Both processors validate object names and cancellation before storage access.
- WinUI and Web API appsettings include fileStorage with Root "." and a blobStorage template with retry settings. The Blob StorageUri is intentionally empty until deployment supplies the real container URL. Master storage sessions consume the factory as defined in the 2026-10-25 update below.

### 2026-10-25 — Shared object locks

The [Owner lock contract](#one-exclusive-lock-per-owner) supersedes the immediate acquisition and per-Master locking described in this historical entry.

- IStorageLockFactory and IStorageLock are defined in Shared.Contracts/Storage. TryAcquire(objectName, cancellationToken) protects a named object and returns null immediately on contention. Infrastructure and cancellation failures propagate. The caller holds the lock through protected operations and cleanup, observes its ownership-loss CancellationToken, and disposes it afterward.
- Shared.Impl/Storage contains LocalStorageLockFactory and LocalStorageLock. AddLocalStorageModule registers one singleton registry per application service provider using ordinal object-name comparison. Repeated module registration preserves that registry. It coordinates scopes in that provider only; it does not lock files across processes or canonicalize file-path aliases.
- Shared.Azure/Storage contains BlobStorageLockFactory and BlobStorageLock. The factory receives IConfiguration and TokenCredential rather than a lease-client delegate. It uses the same internal BlobStorageClientFactory as BlobStorageProcessorFactory, reading blobStorage:StorageUri and Retry. Each acquisition targets the exact objectName in that container and proposes a fresh lease GUID. Configuration sections are renamed from masterFileStorage/masterBlobStorage to fileStorage/blobStorage in hosts and tests.
- Azure acquisition uses a 60-second lease, renewal every 20 seconds, a 50-second conservative ownership budget and bounded renewal/release requests. Ownership loss cancels the lock token. Contention does not release another owner's lease. Uncertain acquisition attempts release their own proposed identity when possible. Disposal is idempotent and stops renewal before release.
- Azure factories are scoped to consume ISharedContext; lease ownership remains coordinated by Azure across scopes and processes. The lock and its factory use ISharedContext.LogService, with ILogService passed to narrow cleanup helpers. TimeProvider supplies timers and elapsed-time measurement. Tests override lease creation in a subclass and use a controlled clock; production has no test-only client factory or transport parameter.
- MasterService translates MasterDatasetKey to the main database object name through MasterStorageNames.Database before acquiring the shared object lock. The original flat name Master_{key}.db is superseded by Master_{MasterKey}/master.db under the layout confirmed on 2026-11-02. RemoteMasterStorageOperation uses the same MasterStorageNames.Database mapping when calling the selected processor. BlobStorageProcessor validates object name, blob URI and lease identity; the session and processor both observe the ownership token. LocalMasterStorageOperation retains its existing dataset-to-file mapping.
- AddLocalMasterAccess is removed; Shared registration owns Local locks. AddRemoteMasterStorage registers only the internal Master storage operation. Master.Impl consumes the foundational Shared.Contracts lock contract. Executable hosts select Shared.Azure separately; Master storage operations have no Azure implementation dependency.
- Lock tests live in UnitTests.Shared. Master coordinator tests verify database-object naming; RemoteMasterStorageOperationTests in UnitTests.Master cover lock forwarding, download, upload, cancellation and cleanup. Azure lease request details remain covered by UnitTests.Shared.

### 2026-10-25 — Master storage through shared abstractions

- RemoteMasterStorageOperation receives IStorageProcessorFactory and creates one processor per opened session. It resolves MasterStorageNames.Database(masterDatasetKey), then passes the processor, object name and caller-owned IStorageLock to the session. No BlobClient delegate or concrete lock type is required.
- RemoteMasterStorageOperation uses IStorageProcessor.Read for download and Write with overwrite=true for publication, forwarding the session object name and lock. The operation owns validation and publication behavior; the session holds state, the coordination gate and temporary-file cleanup. Cleanup logging uses ISharedContext.LogService.
- Both storage operations and session implementations live in Master.Impl/Operations/MasterStorage. Master.Impl references Shared.Contracts without Shared.Azure or Azure SDK dependencies. Provider validation stays inside the selected storage processor.
- Master.Azure explicitly registers AddSharedModule, AddSharedAzureModule and AddRemoteMasterStorage. Host configuration supplies blobStorage settings; registration does not create clients or access storage. This does not implement the pending Azure endpoints.
- Storage operation tests in UnitTests.Master substitute IStorageProcessorFactory, IStorageProcessor and IStorageLock. They cover object/lock forwarding, processor lifetime, file cleanup, cancellation and publication failures. Registration coverage verifies that AddRemoteMasterStorage preserves the provider factories selected by the host; lease details remain covered by UnitTests.Shared.

### 2026-10-25 — Stateless Master storage operations and session state

- IMasterStorageOperation exposes Open(masterDatasetKey, access, cancellationToken), Publish(session, snapshotPath, cancellationToken) and Close(session). Storage operations retain dependencies only and receive per-open state through the session.
- IMasterStorageSession exposes StoragePath and IAsyncDisposable. Implementations retain their path and borrowed access lock. A working-copy session additionally retains its processor, object name, temporary-directory ownership, disposed/faulted flags and publication/disposal gate. No publication or download behavior remains in session classes.
- RemoteMasterStorageOperation owns download, snapshot validation, publication and marking failed sessions unusable. LocalMasterStorageOperation performs publication lifetime/cancellation checks without copying files because Local commits are already persistent.
- Close delegates to session.DisposeAsync. Explicit closing and await using share the same idempotent cleanup. Remote cleanup waits for active publication; Local cleanup never removes the authoritative database. Neither path releases the caller-owned storage lock.
- MasterService calls IMasterStorageOperation.Publish for each completed snapshot and retains await using for session cleanup. The DAL closes before session disposal, and the storage lock is released afterward. Faults and disposal in one session do not affect another session opened by the same operation.

### 2026-10-26 — Master storage operations consolidated

- IMasterStorageOperation, IMasterStorageSession, MasterStorageNames, LocalMasterStorageOperation/Session and RemoteMasterStorageOperation/Session are internal types in Master.Impl/Operations/MasterStorage. The former adapter boundary is now an implementation detail of the Master domain.
- MasterDiConfiguration exposes AddLocalMasterStorage and AddRemoteMasterStorage. Master.Azure composes AddSharedModule, AddSharedAzureModule and AddRemoteMasterStorage. Storage provider selection remains the host's responsibility.
- Local and Remote storage tests reside in UnitTests.Master. Their registration test verifies the selected processor and lock factories are preserved, without depending on an Azure implementation.
- Removed the empty Adapter.Azure and UnitTests.Adapter.Azure projects, their solution entries and the obsolete host project reference.


### 2026-11-11 - Soft deletion until downloaded Candidate replacement

- User confirmed soft deletion for every application Delete, including never-synchronized records, to retain future restore capability.
- Hard deletion of soft-deleted business rows occurs only in the downloaded Local Candidate before installation. This supersedes capture/acceptance physical cleanup and the earlier immediate-deletion interpretation of BUG-001. Master retention remains unchanged.
- Currency deletion and re-addition apply to the whole aggregate: soft-delete all rates; restore all retained rates when restoring the Currency.
- Implementation gaps: capture acceptance still hard-deletes active Local rows; Candidate cleanup is missing; Currency deletion/restoration must cover all rates. See docs/bugs.md. No production implementation changes are made by this decision.

### 2026-11-12 - Uniform deletion capture and reversible local tracking

- Supersedes the 2026-11-11 omission of never-captured deleted creations and the cleanup-only snapshot path. Every uncaptured deleted entity is submitted in Deleted with full content, including wire EditRevision null for new rows. New deleted rows become Master deletion markers and participate in the normal revision/snapshot lifecycle.
- Add Local ModificationType.Deletion = 4 independently of Content = 1 and Order = 2. Delete preserves prior edit bits. Restore before deletion capture clears Deletion only; restore after durable deletion capture adds Content for a subsequent batch. Immutable batches are never rewritten.
- Acceptance assigns sentinel EditRevision 0 to every captured null-revision row, including deleted creations, and clears flags atomically with batch persistence. Retry resends the durable batch rather than rediscovering cleanup work.
- Currency restore preserves retained rate identities/values. Catalog normalization and re-append can independently produce Order changes; cancelling deletion does not undo those separate ordering effects.
- The existing integer tracking column stores the additional Local flag; exchange ModificationType remains Content/Order. No new tracking property or physical schema column is required.
### 2026-11-12 - Final capture/acceptance and reference deletion rules

- Supersedes the earlier same-day Deletion flag and the 2026-11-11 snapshot-only Local cleanup rule. Each editing interval ends at durable capture. Immutable JSON and Local acceptance commit in one transaction; acceptance hard-deletes captured deleted rows, clears surviving flags and changes surviving null EditRevision to 0. Failed acceptance rolls everything back; failed network calls retain JSON and the accepted Local state.
- ModificationType contains only None, Content and Order. DeleteRevision 0 selects a Local deletion even with no flags. Restore before capture clears DeleteRevision without altering prior flags. After capture there is no Local row to restore.
- Currency Delete/restore covers all retained rates. Master restoration of Currency, including dependency-driven restoration, restores all retained rates with preserved IDs and values. The next installed snapshot supplies unmodified rows; absent/purged history cannot be reconstructed.
- Currency-to-Account, Account-to-TransactionEntry, Account-to-TemplateEntry and base-Currency-to-SystemConfig physical references use RESTRICT in SQL and EF mapping. Existing business checks continue to reject deletion while any dependent row physically exists, including soft-deleted dependents.
- Aggregate hard-delete cascades remain Currency-to-CurrencyRate, Transaction-to-TransactionEntry and Template-to-TemplateEntry. JSON captures owned data before deletion. Existing group hierarchy cascades remain subject to the no-live-members business validation; no recursive business deletion of live groups/elements is introduced.
- Candidate cleanup remains required for Master deletion markers, including changes from other Locals. Existing database files are not rewritten by editing fresh-schema scripts; deploying these FK changes to existing databases requires an explicit migration/rebuild.


## Reporting contract draft — 2026-11-19

Historical Reporting draft and implementation chronology: this block, through the December 5 implementation notes, is provenance only. Its proposals, field layouts and All semantics are superseded by the current Reporting UI handoff below; do not treat them as competing active requirements.

Historical proposal snapshot. Conflicting signatures, schemas and open statuses in this section are superseded by [Current Reporting UI handoff](#reporting-ui-handoff--current-contract-2026-12-05) and the explicitly dated implementation decisions below. Do not generate UI from this historical proposal.

Status: Draft; development handoff Not ready. BRD source: consolidated 0.219, BR-023–028, BC-007/008, FR-007/008; user authorization to proceed on November 19. Business decisions are confirmed in the conversation. All newly specified schema names, types, nullability, field exposure and operation assignments in this section are proposals, not inferred approvals. Existing shared identity/catalog/persistence conventions remain unchanged.

### Scope and persistent definition

PM-010 retains Id, Name, GroupId, IsFavorite, Order, Json and shared tracking. No report-result persistence is introduced. Confirmed Json serialization uses ordinary public properties without JSON attributes and numeric enum values for Type/Grouping/Period, nullable calendar dates and the existing selection dimension S. Do not configure a string-enum converter for Reporting definitions. Confirmed numeric assignments: ReportType Undefined=0, Turnover=1, Balance=2; ReportGrouping Undefined=0, Category=1, Correspondent=2, Project=3; ReportPeriod Undefined=0, Day=1, Week=2, Month=3, Year=4. Keep persisted assignments stable. No format-version field or migration of development-era CurrencyFirst definitions is silently added; compatibility handling is TQ-17. Do not change Business AccountBalanceInfo semantics or transaction BaseAmount validation to implement Balance reporting.

DTO-012 defaults map to BRD: Type=Turnover, Grouping=Category, Period=Month, HideEmptyPeriods=false, filters unchecked and explicit current-month From/To on creation. Saved null boundaries remain null. HideEmptyPeriods persists even on Balance but has no effect there. PM-010 stores these instructions only. Every editor Save normalizes all S dimensions against the actual tree; OP-070 changes only the two date values and must preserve every other saved value/ID, including missing and redundant IDs.

User confirmation after the initial TRD draft: retain Report.Json with filters, Type, Grouping, Period, HideEmptyPeriods and nullable From/To; the subsequent user correction selects numeric enum values without JSON attributes, superseding the earlier string-enum decision. The user also accepted a structured result containing metadata, common currencies, classification/combined tables, applicable rates and warnings, shared by UI and CSV without recalculation. Exact DTO fields and names below remain proposals. Proposed enum names: ReportType (Turnover, Balance), ReportGrouping (Category, Correspondent, Project), ReportPeriod (Day, Week, Month, Year). Proposed DTO names: ReportDefinition, ReportSelection, ReportInfo, SaveReportDefinition, ReportCalculationInfo, ReportMetadataInfo, ReportCurrencyInfo, ReportTableInfo, ReportRowInfo, ReportRateRowInfo and ReportRateInfo. The user subsequently approved PrepareRun as a method on IReportsService after its effective-date lookup and warning responsibility were explained; its exact request/response shape remains proposed.

### DTO-037 — proposed run preparation request and response

Follow-up decisions: the user approved the enum names ReportType, ReportGrouping and ReportPeriod with their listed values. The proposed DTO/class name list is accepted provisionally for review of generated declarations; no class generation is authorized by this discussion alone. The user confirmed serialization without JSON attributes, numeric enums and PrepareRun as a method on the existing IReportsService (plural), not a separate service. Exact preparation fields and consistency boundaries remain proposed.

Separate request/response objects under this ID; consumed by OP-074 PrepareRun on IReportsService. The user accepted input ReportId/nullable From/nullable To and output EffectiveFrom/EffectiveTo/EstimatedPeriods/RequiresConfirmation/NoMatchingData/Warnings. Settings and filters are read from the saved report identified by ReportId. The user confirmed EstimatedPeriods is non-null and equals zero when NoMatchingData is true; RequiresConfirmation is then false. Remaining canonical type details are proposed where not separately confirmed.

| Direction | Property | Canonical type | Nullability | Mapping/validation |
| --- | --- | --- | --- | --- |
| Request | ReportId | uuid | Required | Existing current-dataset report |
| Request | From | date | Nullable | Entered lower boundary, not automatic resolved value |
| Request | To | date | Nullable | Entered upper boundary; explicit reversal rejected |
| Response | EffectiveFrom | date | Nullable | First eligible matching local date if request From null; absent if no matching history |
| Response | EffectiveTo | date | Required | Entered To or captured device-local today |
| Response | NoMatchingData | bool | Required | No eligible history/empty classification selection or resolved From after To |
| Response | EstimatedPeriods | decimal | Required | Zero when NoMatchingData is true; otherwise day difference divided by 1/7/30/365 without truncating fractional quotient. Non-null/zero behavior confirmed; decimal type proposed. |
| Response | RequiresConfirmation | bool | Required | Nonempty preparation and EstimatedPeriods > 60 |
| Response | Warnings | array<string> | Required | Empty allowed; identifies empty classification filters |

Proposed OP-074 is authorized for ROLE-001 in the current accessible dataset under the same Local recovery gates as OP-037. It is read-only and creates no records or revision changes. Repeated requests can differ if data/today changes. Confirmed and subsequently simplified on 2026-11-22: PrepareRun completes before warning interaction; Calculate reads the current database independently. No dedicated read transaction, database copy or snapshot isolation is required for Reporting. Do not hold a transaction across user confirmation or require data to remain unchanged between calls. Preparation is preliminary, not a reserved calculation snapshot. No transport route/status or new error-code taxonomy is chosen here.

### DTO-038 — CalculateReport request

Confirmed operation intent: Calculate is an independent read-only IReportsService method with ReportId, From and To inputs. It loads filters/Type/Grouping/Period/HideEmptyPeriods from the saved definition, but its calculation range comes from its arguments, not saved From/To. It does not require prior PrepareRun or SaveRunPeriod execution and does not persist dates or mutate the definition. The ordinary UI workflow may still save selected dates before calling it. Fields: ReportId uuid Required, From date Nullable, To date Nullable. The user confirmed nullable dates on 2026-11-22: null From resolves to the first matching eligible transaction date and null To to device-local today, independently within Calculate. Use ordinary database reads, independent of PrepareRun and date persistence. UI prevents state-changing user actions while calculation is running; no dedicated calculation read transaction or snapshot isolation is required. This request supersedes passing DTO-012 directly to OP-037 or passing ReportId alone. The existing logical request name CalculateReport is retained; no generated code is changed here.

### DTO-014 — structured result fields

Response for OP-037. All objects/arrays below are typed logical shapes; property names, types, nullability and exposure are proposed. No persistent model is returned.

| Shape | Property | Canonical type | Nullability | Mapping/constraint |
| --- | --- | --- | --- | --- |
| Result | Metadata | object | Required | Type, Grouping, Period enums Required; From date Nullable; To date Required; HideEmptyPeriods bool Nullable (null for Balance). No saved Name exposure in report header. |
| Result | Currencies | array<object> | Required | Ordered CurrencyId uuid Required, Code string Required, IsBase bool Required; unique IDs, same order for all tables; base always included. |
| Result | Tables | array<object> | Required | Ordered classification tables followed by combined table; empty when no included classifications. |
| Result | Rates | array<object> | Required | Empty for Turnover/base-only/no-data; otherwise opening and period dates. |
| Result | Warnings | array<string> | Required | Separate from table data; not CSV rows. |
| Table | Kind | enum | Required | Classification or Combined |
| Table | ClassificationId | uuid | Nullable | Null for Unassigned or Combined; Kind/label distinguish them. |
| Table | Label | string | Required | Current element name without path; Unassigned or All Categories/Correspondents/Projects as applicable. |
| Table | Rows | array<object> | Required | Opening, period rows, and Turnover-only TotalTurnover/Closing in display order. |
| Row | Kind | enum | Required | Confirmed ReportRowType values: Undefined=0, OpeningBalance=1, Period=2, TotalTurnover=3, ClosingBalance=4. Property name Kind remains proposed. UI uses the type for labels/formatting. |
| Row | Start | date | Nullable | Turnover period start; null for Balance and supporting/total rows. |
| Row | End | date | Nullable | Turnover period end or Balance valuation date; null for supporting/total rows. Daily Turnover uses one displayed Date although Start=End. |
| Row | Amounts | array<decimal> | Required | Exactly one signed original-currency value per Result.Currencies position, with zero for absent currency contribution. |
| Row | BaseAmount | decimal | Nullable | User confirmed nullable BaseAmount: null for Turnover OpeningBalance/ClosingBalance, displayed as a blank cell; actual calculated zero remains zero and is formatted using AmountPrecision. Other rows contain the defined movement/valuation. |
| Rate row | Date | date | Required | Target valuation date, not date of the fallback source rate record. |
| Rate row | Values | array<object> | Required | CurrencyId uuid Required and Rate decimal Required for each non-base report currency, in report order. |

Formatting uses AmountPrecision for amounts/valuations, RatePrecision for rates, existing regional UI dates/numbers and invariant CSV formats. ReportRowType is confirmed result presentation metadata, not persisted report-definition data. Do not expose raw transactions or implement drill-through. The proposed replacement of positional row Amounts with ReportAmountInfo (CurrencyId, Amount) remains under clarification; it concerns calculated result cells, not TransactionEntry or persistence models.

### Calculation sequence and invariants

1. Evaluate all three selection dimensions against current groups and Account classifications. OR within a dimension; AND between dimensions. Respect saved overrides without mutating them. Determine currency columns from matching Accounts plus base, in catalog order, even when a currency has no in-range entries.
2. Only Confirmed/non-deleted transactions contribute. Resolve common effective dates; no lower-bound query is needed for Turnover entries when first history supplies From, but balances must include earlier history for explicit From. Use device-local calendar boundaries converted individually to UTC with applicable daylight-saving rules; no TimeZoneKey input.
3. Build clipped calendar periods, weeks Monday–Sunday. Turnover queries use start-inclusive/next-day-exclusive boundaries. Balance at a date selects the last matching entry before next local midnight, by Transaction.DateTime, existing unsigned Guid.ToByteArray comparison and entry Position. Opening uses the boundary at effective From. Absent predecessor is zero; never sum several cumulative values from one Account.
4. Turnover: aggregate Amount by classification/period/currency and BaseAmount from those same entries. No Rates query. Round-at-entry history is retained. TotalTurnover sums period values; Opening/Closing use predecessor balances in original currencies only. Their difference must match total movements. Hide only periods with zero matching-entry count, not merely zero sums.
5. Balance: aggregate predecessor balances by classification/currency/date. Resolve latest available Currency rate on/before that valuation date, with initial fallback/base=1. Round each aggregated currency conversion to APr using midpoint-to-even before summing All (Base). Combined All (Base) sums classification values; no independent conversion of combined totals. Date-valued amounts are not obtained by carrying historical base turnover forward.
6. Preserve nonzero original-currency opening balances without in-range movement. Omit classifications with all-zero opening currency balances and no in-range entries. Balance always retains requested dates; Turnover hides empty periods only when configured. Combined rows use corresponding dates, including contributions from classifications lacking a movement row. For hiding, a combined period exists when any included classification has entries.
7. Opening and each period date populate Balance Rates. No base-rate column; no Rates when base-only or no-data. Classification IDs remain distinct when names collide. Output includes no classification group subtotals or totals obtained by summing Balance dates.
8. UI and CSV consume the same calculated result instance. Export does not reread rates or recalculate on retry. Empty results have metadata/column headers but no tables, rates or synthetic data rows.

### Operations, failures and state boundaries

- OP-038 reads instructions without cleanup; malformed JSON raises an error preserving the saved value. OP-039 is an ordinary full editor write with all-filter cleanup; OP-040 deletes only the definition. Current dataset/ROLE-001 and shared access/write rules apply. Existing catalog group/favorite/order behavior remains separate.
- Proposed flow: OP-074 read-only preparation → user confirmation if required → OP-070 save entered nullable dates → OP-037 calculate. Decline/Cancel before OP-070 has no effect. OP-070 must not persist automatic resolutions or change Type/Grouping/Period/HideEmptyPeriods/selections. OP-070 atomic write shape and exact domain errors remain proposed under shared Local write rules.
- Numeric overflow uses the existing numeric-validation failure policy, not rounded saturation. Precise error codes/types and maximum representable date handling remain TQ-17. Explicit reversed dates fail without write; automatically reversed range gives No matching data. Unknown report, invalid/incompatible instruction format and consistency changes require exact technical contracts.
- After successful OP-070, OP-037 failure preserves saved dates and returns an error to the list. Export failure retains the generated result and allows retry. No automatic retries or persistent report snapshots are introduced.

### Reporting traceability and remaining technical decisions

Confirmed enum validation: unknown numeric enum values (for example ReportType=99) cause a validation error; do not silently select a default or rewrite saved JSON. Undefined=0 is reserved in ReportType, ReportGrouping and ReportPeriod and is rejected on Save/Run, as confirmed by the user. The established new-report defaults remain Turnover/Category/Month, not Undefined.

| BRD source | Contract coverage | Status |
| --- | --- | --- |
| ROLE-001; BR-002/039 | OP-037–040/070/074 current Local dataset and shared access gates | Existing access rules retained; new preparation shape proposed |
| BR-010/019/021; BR-023/024 | Account filtering, historical inclusion and calendar boundaries; DTO-012 S | Business behavior settled; result/query interfaces proposed |
| BR-025; FR-008; BC-008; UC-008-01–04 | PM-010, DTO-012/013/036; OP-038–040/070 | Cleanup settled; JSON format and revised field mapping proposed |
| BR-026; UC-007-01/02 | DTO-012/036/037; OP-074/070/037 | Dates/threshold settled; preparation consistency proposed |
| BR-017/027; FR-007; BC-007; SC-002/003 | DTO-014 and calculation invariants | Business rounding/valuation settled; structured output proposed |
| BR-028; NFR-002 | Result/CSV orchestration, failures and no data mutation by calculation | Behavior settled; exact error/transaction interfaces incomplete |

TQ-17 decisions for the next discussion: (1) proposed definition JSON and enums/nullable dates; (2) structured tables/currency arrays and explicit blank base cells in DTO-014; (3) preparation API and consistency boundary between warning, date persistence and calculation. These are technical decisions, not a reopening of accepted business rules. Retain shared domain numeric/date validations and clarify unrepresentable extreme dates without inventing a new business date limit. Review checklists predating BRD 0.219/TRD 0.251 must be rerun before handoff; no passing review is claimed.

### 2026-11-22 — Reporting reads protected by UI interaction blocking

- The user replaced the proposed consistent-snapshot/read-transaction requirement with ordinary database reads. UI must prevent state-changing user actions throughout report calculation. Do not add snapshot isolation or a database copy for this feature now.
- Future action item REP-FUT-001: measure the performance impact of snapshot isolation on Reporting calculations compared with ordinary reads. If the measured overhead is small, add snapshot isolation as an additional safeguard; if significant, retain ordinary reads protected by UI blocking. Workload and the acceptable overhead threshold are to be agreed when this future item is undertaken. This measurement and isolation change are deferred, not current implementation work.
- Current scope remains ordinary reads with UI blocking throughout calculation. UI interaction blocking is not a database-level lock; no database copy, dedicated read transaction or snapshot isolation is required now.

### 2026-11-30 — Reporting catalog/handling contract revision

Source: requesting user's service split, Account-analogous DTO naming, nullable metadata and explicit selection of the cleanup flag. This revision supersedes conflicting signatures and operation assignments in the November 19 Reporting contract draft. Status remains Draft; implementation handoff is not asserted.

- PM-010 keeps catalog identity outside Json. DTO-012 contains metadata and three selection dimensions, without an embedded report ID. Saved metadata From and To are nullable dates. The same metadata shape remains in DTO-014: calculation must resolve To, while From may remain null for no matching history. HideEmptyPeriods remains a nullable boolean, ignored for Balance; null behaves as false for period hiding. This intentionally keeps one metadata shape rather than introducing separate saved/effective DTOs.
- Report catalog contracts follow Account conventions: ReportElementInfo contains the shared lightweight ElementInfo fields without Json; ReportTreeInfo contains stable group and report-element lists. ReportInfo declares full catalog editor fields plus Json. ReportParam contains GroupId, IsFavorite, Name, optional Description and required Json. Id, Order and tracking are not mutation input fields. These declarations are reviewable DTO drafts following the explicitly requested Account analogy.
- Catalog GetById (OP-038 full read), Add/Update (OP-039 editor persistence) and Delete (OP-040) belong to the Business report service. Report group maintenance exposes GetReportsTree. Tree queries must exclude Json at the database projection, not materialize and discard it. Group movement and merging do not rewrite instructions. CombineElements throws NotSupportedException, including equal identities, consistently with Templates.
- SVC-008 handling exposes ConvertToDefinition(json), ConvertFromDefinition(definition, cleanupSelections), Prepare(ReportRunInput), Calculate(ReportRunInput), and SaveCsv(calculation). Conversion has no reportId argument and performs no writes. ConvertToDefinition validates structure and enum/settings values without rejecting or removing stale selection references. ConvertFromDefinition validates and serializes; cleanupSelections=true normalizes every filter for editor saves, false preserves selection intent for Run date updates. Empty selections remain valid. No JSON attributes or string-enum conversion are introduced; stable get-only selection collections require population during deserialization.
- OP-074 Prepare and OP-037 Calculate remain independent reads with ReportRunInput containing ReportId and nullable From/To. Prepare has no persistence side effect. OP-070 remains the logical date-only save behavior but no longer requires a separate service method: after confirmation, the UI compares entered nullable dates with saved nullable dates; if changed, it changes only the definition dates, calls ConvertFromDefinition with cleanupSelections=false, then performs the ordinary Business Update preserving every other editor field. If unchanged, conversion and Update are skipped. Calculate follows the date-save attempt even if persistence fails, or the unchanged-date branch, using the entered nullable dates. Successful date persistence is not a prerequisite for calculation; this is superseded by the 2026-12-07 user decision. Do not persist resolved automatic dates.
- Editor flow: full Business GetById, ConvertToDefinition, editor changes, ConvertFromDefinition with cleanupSelections=true, Business Update. Creation uses the same conversion followed by Add, without requiring a pre-existing identity. Business writes remain individually atomic with tracking; conversion and Business Update do not share a transaction. Snapshot isolation remains deferred under REP-FUT-001.
- SaveCsv consumes only the existing result and returns export content without recalculation. The current draft uses a stream owned and disposed by the caller; actual file selection and saving remain caller responsibilities.
- Implementations, SQL projections, DI and UI wiring are not introduced by this contract revision. Existing generated XML descriptions referring to the former combined service or old date-save command are superseded by this section and the revised declarations.

### 2026-11-30 — Report catalog service implementation

- Implemented the Business report and report-group services and their DI registrations. Full reads and mutations retain opaque Json; definition interpretation remains in Reporting. Report names may duplicate, element merging is unsupported, and group maintenance reuses the shared catalog behavior.
- Both report-specific and generic tree reads use ReportRepo.GetLiveWithoutJson, whose database projection omits Json and returns detached Report entities with Json set to an empty string. Business supplies group labels and ordering. Per the user correction, no separate catalog query or projection DTO is used.
- Validation: 18 focused service tests and 3 SQLite tests passed, covering catalog mutations, tracking, JSON preservation, group merging and column exclusion. No Reporting calculation or conversion implementation is added here.

### Reporting selection cleanup — hierarchy read contracts

- User approved GetHierarchy on the shared group repository, returning named pairs (Id, ParentId), and GetGroupAssignments on the shared element repository, returning (Id, GroupId). Both read only live records and project only the two identity columns. The group result includes the self-parented root. No additional DTO or query interface is introduced.
- These reads support ConvertFromDefinition cleanup. The subsequent approved cleanup rules and implementation are recorded below.

### Reporting ConvertFromDefinition — cleanup implementation

Source: the requesting user approved all three cleanup decisions and explicitly required a separate internal cleanup operation. This completes only ConvertFromDefinition; conversion from Json, preparation, calculation and CSV generation remain separate implementation steps.

- ConvertFromDefinition validates a non-null definition, metadata and all three filters; known nonzero Type/Grouping/Period values; and From <= To when both dates are explicit. Empty filters and nullable dates remain valid. An identity present in both Included and Excluded for the same entity kind is rejected before cleanup, even when that identity is missing from the catalog. Group and element identity sets are independent.
- With cleanupSelections=false, serialize the supplied definition without catalog reads, deduplication or cleanup. Missing IDs and duplicate overrides remain unchanged. No persistent writes occur in either mode.
- With cleanupSelections=true, the internal IReportCleanupOperation reads live (Id, ParentId) and (Id, GroupId) pairs for each classification dimension. All is inherited selection above the root; explicit group and element overrides take precedence. IncludeUnassigned is independent and preserved.
- Traverse groups from roots to descendants. Retain explicit includes/excludes only when they change inherited selection. Evaluate element overrides against their current group state. Remove missing IDs and duplicate overrides. Preserve meaningful overrides on existing empty groups. An empty group's redundant override may be removed without changing its effective selection.
- Return a separate definition, metadata and selection collections; never modify the supplied editor object. Invalid hierarchy cycles, duplicate group identities or missing parents prevent cleanup rather than returning a partially normalized result. Hierarchy reads remain ordinary reads through the existing unit of work.
- Serialization uses plain public properties, numeric enum assignments, nullable date values and no Json attributes. Reporting creates options through the public Shared.Contracts.Json.JsonSerializerOptionsFactory with enum string conversion disabled. Standard numeric enum serialization replaces the report-specific converter. Shared Serialize/Deserialize create factory defaults only when options are null and never augment supplied options. Factory defaults retain indented camel-case JSON, case-insensitive reads, null properties, collection population, string enums and decimal rounding to four places with ToEven; callers can override these choices.
- Added scoped Reporting composition and focused service tests using the real shared serializer and substituted repositories. Other IReportHandlingService methods remain explicitly unimplemented for subsequent one-operation-at-a-time work.

### Reporting ConvertToDefinition implementation

- ConvertToDefinition rejects blank input and JSON null, deserializes through the shared JSON service with numeric enums and Populate for get-only selection collections, then applies the same definition validation as ConvertFromDefinition. Naming and case handling match the existing serialization options.
- Malformed JSON, incompatible property types and missing required objects produce InvalidReportDefinitionException. Serializer failures retain their JsonException as the inner exception. Cancellation remains cancellation rather than a validation error.
- Reading does not clean selections, access catalog repositories or write state. Missing identities, duplicate IDs and redundant overrides are preserved. Optional settings keep their defaults; invalid enums, explicit reversed dates and conflicting includes/excludes are rejected. No migration from string enums or historical schemas is introduced.
- Both definition conversion methods are implemented. Prepare, Calculate and SaveCsv remain outside this implementation step.

### Reporting SaveCsv implementation

- SaveCsv delegates to internal IReportCsvOperation. It returns a caller-owned readable stream positioned at zero and performs no database reads, writes or recalculation. The caller owns filename selection, file saving and stream disposal. Partial streams are disposed on failure or cancellation.
- ReportCalculationInfo.SettingsInfo contains ReportSettingsInfo, declared alongside ReportMetadataInfo. It groups AmountPrecision and RatePrecision (defaults 2 and 4). Calculate must capture the dataset precision into these settings when producing the result; CSV uses the captured values instead of reading current configuration.
- Export uses UTF-8 with BOM, comma separators, CRLF rows, invariant fixed-point numbers at captured precision and yyyy-MM-dd dates. Text containing commas, quotes or line breaks is quoted, and embedded quotes are doubled. Business labels are preserved without translation.
- Metadata order is Type, Grouping, Period, From, To, then Hide empty periods (Yes/No, Turnover only). Unresolved From is empty. A blank row separates metadata and tables. Each table includes its label, column headers and existing rows; table and currency sequence comes from the calculation result. Currency cells are matched by identity.
- Turnover Week/Month/Year uses Start and End; daily Turnover and all Balance tables use Date. Opening Balance, Total Turnover and Closing Balance occupy the first date column; a second date column is blank on supporting rows. Turnover opening/closing All (Base) cells are blank. All other values come from the supplied result without totals being recomputed.
- Balance appends Rates with Date and non-base currency columns only when applicable. Turnover and base-only results omit rates. Empty results export metadata and column headers without titles, data, rates or a synthetic No matching data row. Warnings are not exported.
- SaveCsv is implemented alongside both definition conversion methods. Prepare and Calculate remain separate implementation steps.

### Reporting conversion operation refactoring

- Per the user request, IConvertToDefinitionOperation and IConvertFromDefinitionOperation now own the two conversion workflows. ReportHandlingService delegates without containing conversion or cleanup logic.
- Cleanup methods moved into ConvertFromDefinitionOperation; IReportCleanupOperation and ReportCleanupOperation were removed. The previous separate cleanup-operation requirement is superseded by this ownership change.
- Shared structural validation is exposed through public IReportDefinitionValidator in Reporting.Contracts.Validation and implemented by internal ReportDefinitionValidator. Both conversion operations receive the scoped validator through constructor injection so it can be substituted in tests. This supersedes the static helper design. Numeric JSON, optional cleanup, cancellation, exceptions and input preservation behavior are unchanged.
- Updated scoped DI registrations. All 47 Reporting service tests pass after the refactoring.

### Reporting Prepare implementation

- Prepare delegates to scoped internal IReportPrepareOperation. It loads the saved definition through ConvertToDefinition and applies current classification hierarchies, inherited group selection, element overrides and independent IncludeUnassigned flags without cleanup or persistence.
- AccountRepository.GetIdsByClassifications projects live matching account IDs, using OR within each dimension and AND between dimensions. A null filter collection omits that dimension predicate; an empty collection selects nothing; a null item includes Unassigned. Prepare supplies a null collection only when effective selection covers every live element and Unassigned, after applying overrides, regardless of the All flag. TransactionEntryRepository.GetFirstConfirmedDate returns the earliest confirmed, non-deleted matching transaction timestamp as a scalar query; entries are not materialized.
- Run input dates override saved dates. Null To resolves to device-local today; null From resolves to the local date of the earliest eligible transaction. Explicit reversed dates are rejected. Empty effective selection, absent eligible history or history entirely after To produces NoMatchingData, zero EstimatedPeriods and no confirmation. An empty classification selection also supplies a warning. History before an explicit From remains eligible for opening balances.
- EstimatedPeriods is the unrounded decimal day difference divided by 1, 7, 30 or 365 for Day, Week, Month or Year. HideEmptyPeriods and table count do not affect this estimate. RequiresConfirmation is true only above ReportMaxPeriods = 60.
- Preparation performs ordinary reads without a dedicated transaction, date updates or calculation. Calculate remains a separate implementation step.

### Reporting Calculate implementation

- Calculate delegates to scoped internal IReportCalculateOperation. It independently loads the saved definition and run dates, captures System amount/rate precision, and performs ordinary read-only queries. It does not invoke Prepare, enforce the confirmation threshold, clean selections, save dates or start a dedicated transaction.
- Prepare and Calculate share IReportSelectionOperation for current hierarchy membership and nullable filter semantics. AccountRepository.GetForReport projects matching account identity, currency and current classification IDs. Projection records live in DataAccess.Contracts/Dtos/Reporting; UI result DTOs remain in Reporting.Contracts.
- TransactionEntryRepository.GetOpeningForReport projects one last CumulativeAmount per account before the exclusive UTC opening boundary, or zero. The accounting order is Transaction.DateTime, TransactionId, Position. GetEntriesForReport returns only confirmed, non-deleted entries within the UTC range in that order. Local midnight boundaries are converted separately to UTC; the final local day is inclusive. Calculation advances account balances from these cumulative values without loading earlier entry history or issuing per-account/per-period database calls.
- Calendar periods are Day, Monday-Sunday Week, Month or Year, clipped to effective From/To. Currency columns use the matching accounts plus the mandatory base currency, in catalog order. Current classification tables use tree order, with Unassigned first. Same-name identities remain distinct. A classification is retained for any in-range entry or a nonzero opening currency total; otherwise it is omitted.
- Turnover sums Amount by period/currency and rounds each Amount multiplied by its historical Rate to AmountPrecision with midpoint-to-even before summing All (Base). Opening and Closing use cumulative original-currency balances and leave All (Base) absent. Total Turnover excludes supporting balances. HideEmptyPeriods removes only periods without entries; net-zero movement remains visible. Turnover performs no currency-rate catalog query.
- Balance values opening and every period end, including periods without movement. CurrencyRateRepository.GetForReport reads live rates for the required non-base currencies in one query. Ordered rate traversal selects the latest rate on or before each date, with initial fallback; base rate is one. Each classification currency total is converted and rounded separately, then summed. Combined base values sum the already-rounded classification values rather than revaluing combined currency totals. Rates show opening and actual clipped period ends; base-only and empty results omit Rates.
- Classification tables are followed by one combined table with aligned rows and original-currency totals. Empty calculations retain effective metadata and currency columns with a No matching data warning, without synthetic tables. Invalid definitions, missing required currency/rate configuration, cancellation and decimal overflow fail without returning a partial result or writing state.
- Service tests cover both report types, all period and classification dimensions, partial periods, leap-year grouping, automatic dates, net-zero hiding, opening-only histories, Unassigned, currency cancellation, per-entry/per-classification rounding, missing rates and overflow. SQLite tests verify projection translation, exclusive boundaries, repeated-account ordering and exclusion of Draft/deleted transactions.

## Reporting UI handoff — current contract (2026-12-05)

### Authority and scope

This section defines the current Reporting contract, revised through TRD 0.276 on 2026-12-09 and Approved for Reporting scope. The 2026-12-05 heading is retained for existing links. Commit 0e71488 is the earlier implemented baseline, not evidence that these later changes are implemented. It supersedes conflicting Reporting field layouts, plural IReportsService names, PrepareRun/SaveRunPeriod methods and pending-proposal labels elsewhere in this document. BRD 0.240 (BR-023–028, BC-007/008, FR-007/008) is the aligned business source, incorporating all user-confirmed Reporting decisions through 2026-12-07. BRD 0.240 and TRD 0.276 are Approved for the Reporting scope by the requesting user on 2026-12-09; implementation status is separate. Earlier implementation sections are history where they say a now-implemented method is pending. The broad document status remains Draft; this is a scoped, explicitly requested UI handoff, not full-system approval.

ROLE-001 uses Reporting in the currently accessible Local dataset under existing host access/recovery gates. No new authentication, HTTP API or permission model is introduced. ROLE-002 is the non-system requirements decision owner. PM-010 stores catalog fields and Json only; calculated tables are never persisted. Account-balance services remain unchanged.

### Public entry points and responsibilities

| Operation | Public contract | Input / output | Writes and failure behavior |
| --- | --- | --- | --- |
| Catalog tree | Business IReportGroupService.GetReportsTree | Cancellation token / ReportTreeInfo | None; Json column excluded in SQL. Tree contains catalog fields only. |
| Full read (OP-038) | Business IReportService.GetById | Report identity / ReportInfo | None; missing/deleted report or group fails. |
| Add (OP-039) | Business IReportService.Add | ReportParam / new identity | One atomic catalog save; nonblank Name/Json and live Group required. |
| Update (OP-039/070) | Business IReportService.Update | Existing identity and ReportParam / no result | One atomic save; GroupId must match current persisted group. Stores Json opaquely. |
| Move/favorite/order/delete (OP-040 and shared catalog operations) | Business IReportService | Existing shared catalog contracts | Json preserved; delete removes only the saved definition. CombineElements throws NotSupportedException. |
| Group operations | Business IReportGroupService | Existing shared group contracts | Group merging remains supported; root protection and cycle checks apply. |
| Decode | Reporting IReportHandlingService.ConvertToDefinition | Json string / ReportDefinitionInfo | Validates without cleanup, catalog reads or writes. |
| Encode | Reporting IReportHandlingService.ConvertFromDefinition | Definition and cleanupSelections / Json string | True cleans current selections on a copy; false preserves them. No writes. |
| Prepare (OP-074) | Reporting IReportHandlingService.Prepare | ReportRunInput / ReportPreparationInfo | Independent reads; no save, cleanup or calculation. |
| Calculate (OP-037) | Reporting IReportHandlingService.Calculate | ReportRunInput / ReportCalculationInfo | Independent reads; does not require Prepare or a confirmation token. No writes. |
| Export | Reporting IReportHandlingService.SaveCsv | Existing ReportCalculationInfo / readable stream | No queries or recalculation. Caller selects destination, writes and disposes stream. |

Every asynchronous operation accepts a cancellation token. Business catalog writes are individually atomic. Conversion, warning interaction, Update and Calculate do not share a transaction. No dedicated Reporting snapshot/read transaction is used. Reads are repeatable in effect only while the data and device date remain unchanged; Add is not a retry-idempotent operation, Update retains ordinary catalog tracking semantics, and automatic retries are not introduced.

### Current DTO schemas

Canonical types below are language-neutral target schemas; the implementation now includes result Name and the revised selection semantics. Arrays are required, may be empty, and keep their collection identity. UI changes their contents rather than assigning new collections.

| Record | Properties: canonical type and nullability |
| --- | --- |
| ReportParam | GroupId: uuid Required; Name: string Required; Description: string Nullable; IsFavorite: bool Required; Json: string Required |
| ReportInfo | Id, GroupId: uuid Required; GroupName, Name, Json: string Required; Description: string Nullable; Order: int32 Required; IsFavorite: bool Required |
| ReportElementInfo | Inherits the shared ElementInfo catalog fields (Id, GroupId, GroupName, Name, Description, Order, IsFavorite); same nullability as ReportInfo; no Json or definition metadata |
| ReportTreeInfo | Groups: array<GroupInfo> Required; Elements: array<ReportElementInfo> Required |
| ReportDefinitionInfo (DTO-012) | MetadataInfo: ReportMetadataInfo Required; Category, Correspondent, Project: ReportSelectionInfo Required |
| ReportMetadataInfo | Type, Grouping, Period: enum Required; From, To: date Nullable; HideEmptyPeriods: bool Nullable (null behaves as false) |
| ReportSelectionInfo | IncludedGroupIds, ExcludedGroupIds, IncludedElementIds, ExcludedElementIds: array<uuid> Required; IncludeUnassigned, All: bool Required |
| ReportRunInput (DTO-038) | ReportId: uuid Required; From, To: date Nullable |
| ReportPreparationInfo (DTO-037) | EffectiveFrom: date Nullable; EffectiveTo: date Required; EstimatedPeriods: decimal Required; RequiresConfirmation, NoMatchingData: bool Required; Warnings: array<string> Required |
| ReportCalculationInfo (DTO-014) | Name: string Required; MetadataInfo: ReportMetadataInfo Required; SettingsInfo: ReportSettingsInfo Required; Currencies: array<ReportCurrencyInfo> Required; Tables: array<ReportTableInfo> Required; Rates: array<ReportRateRowInfo> Required; Warnings: array<string> Required |
| ReportSettingsInfo | AmountPrecision, RatePrecision: int32 Required; allowed 0–4; Calculate captures dataset values |
| ReportCurrencyInfo | CurrencyId: uuid Required; Code: string Required; IsBase: bool Required |
| ReportTableInfo | Type: enum Required; ClassificationId: uuid Nullable; Label: string Required; Rows: array<ReportRowInfo> Required |
| ReportRowInfo | Type: enum Required; Start, End: date Nullable; Amounts: array<ReportAmountInfo> Required; BaseAmount: decimal Nullable |
| ReportAmountInfo | CurrencyId: uuid Required; Amount: decimal Required |
| ReportRateRowInfo | Date: date Required; Rates: array<ReportRateInfo> Required |
| ReportRateInfo | CurrencyId: uuid Required; Rate: decimal Required |

Persisted enum assignments: ReportType Undefined=0, Turnover=1, Balance=2; ReportGrouping Undefined=0, Category=1, Correspondent=2, Project=3; ReportPeriod Undefined=0, Day=1, Week=2, Month=3, Year=4. Undefined and unknown values fail validation. Result table types: Undefined=0, Classification=1, Combined=2. Result row types: Undefined=0, OpeningBalance=1, Period=2, TotalTurnover=3, ClosingBalance=4. UI must use Type to distinguish Unassigned from Combined because both have null ClassificationId.

Json contains only MetadataInfo and the three selection records, with numeric enum values and exact public property names. Report Id/Name/Group/Favorite/Description remain outside Json. Use the conversion API instead of a UI serializer; no migration from legacy shapes or string enums is provided. Metadata defaults are UI responsibilities: Turnover, Category, Month, current calendar month From/To, HideEmptyPeriods=false, all filters unchecked. DTO enum CLR defaults are Undefined and cannot be saved unchanged.

### Reporting UI target-contract decisions — 2026-12-07

- Add portable appearance JSON sections reportEditor and reportRunner with dimensions, and reportResult with dimensions, fixed header/footer heights, column widths and two background colors. Existing startup loading/validation applies. reportResult uses width, height, headerHeight, footerHeight, rowHeight, fontSize, columns.date, columns.amount, metadataBackgroundColor and contentBackgroundColor, borderColor. borderColor is an RGB #RRGGBB string with initial value #606060. Table-border thickness is fixed at 1 logical pixel, included within configured row geometry; no border-thickness JSON property is introduced. rowHeight and fontSize are positive finite logical-pixel values specific to report results. Apply rowHeight to metadata and report/Rates data rows, and fontSize to report text and column headers. Region heights remain controlled by headerHeight/footerHeight. The report font family is hardcoded sans-serif, initially Arial (chosen from the user example, not a configurable JSON font-family field). Current initial values are rowHeight=24 and fontSize=14 logical pixels; the user accepted the change from 28 to 24 on 2026-12-09. Section titles and column headers use the same fontSize with bold weight; totals remain bold. Honor rowHeight exactly as the complete outer row height, including borders and internal padding, and use it in section-height calculations. N rows occupy exactly N multiplied by rowHeight; borders and padding must not add extra row height. Do not automatically enlarge rows, shrink the font or rewrite settings to fit text. A positive rowHeight is not invalid merely because the chosen font does not fit; users adjust their settings manually. Text may be clipped within an undersized row rather than changing the configured geometry. columns.date applies to Date/Start/End; columns.amount applies to all amount/rate columns. Despite its name, metadataBackgroundColor colors the fixed top/header and bottom/footer regions; contentBackgroundColor colors the scrolling middle, including the metadata table. Initial dimensions in logical pixels are reportEditor width=640/height=720, reportRunner width=480/height=240 and reportResult width=1120/height=800. reportResult starts with headerHeight=32, footerHeight=64, columns.date=140 and columns.amount=140. These values remain user-editable in JSON and may be adjusted after layout verification. The accepted background palette is light gray for metadataBackgroundColor and very light gray for contentBackgroundColor. Initial editable values are #E0E0E0 and #F5F5F5 respectively, selected as a stated layout assumption; the user specified relative shades, not exact hex codes. No new settings UI is introduced.

These accepted decisions override conflicting earlier handoff wording and historical drafts. The schemas and behaviors below are targets, not claims about the existing implementation.

- DTO-014 has required Name: string, copied by Calculate from the saved report read for that calculation, including empty results. UI and SaveCsv use that captured value without querying the catalog again. Name remains outside persisted definition JSON; SaveCsv still consumes only the result.
- Keep the treegrid with its Root checkbox and the two external checkboxes All and Unassigned. All toggles the entire tree and Unassigned; Root toggles only the tree. Removing a selection inside an otherwise fully selected tree makes Root and All indeterminate. Recompute UI states from effective selections; do not bind an indeterminate checkbox directly to a boolean without a defined mapping.
- ReportSelectionInfo.All means the complete tree plus Unassigned. Persist All=true only for a fully checked overall selection; unchecked and indeterminate All map to false, with selections represented by IncludedGroupIds/ExcludedGroupIds/IncludedElementIds/ExcludedElementIds and IncludeUnassigned. Keep the existing field name; do not introduce IncludeRoot or a nullable persisted checkbox state. Indeterminate is derived UI state, not a third persisted All value.
- Root is permitted in IncludedGroupIds to represent inherited whole-tree selection when All=false. For example, selecting everything then deselecting Cat1 is represented by All=false, IncludeUnassigned=true, IncludedGroupIds containing Root, ExcludedElementIds containing Cat1, and other override lists empty. New descendants inherit selection; do not flatten Root to a snapshot of current elements. Existing subtree override/cleanup rules still apply.
- No backward compatibility or migration is required for earlier report JSON All semantics. In particular, do not preserve the old tree-only interpretation of All=true. This decision authorizes the target contract change, not deletion or rewriting of stored reports. All=true with IncludeUnassigned=false, nonempty ExcludedGroupIds or nonempty ExcludedElementIds is invalid. Reject it as InvalidReportDefinitionException without automatic correction, including when cleanupSelections=true. Existing structural and identity-conflict validation still applies.
- The host explicitly creates a fresh service scope for each operation, resolves the service inside that scope and disposes the scope on success or exception. Service construction/resolution does not itself create a scope. Prepare, the date-save operations and Calculate use separate host calls/scopes; they remain sequential and share only detached input/result data, not a unit of work. Dispose the failed save scope before Calculate begins. The asynchronous Calculate call owns its scope until completion; no scope is kept alive while waiting for Run anyway.
- Runner preparation/confirmation state exists only in RAM for that popup lifetime. No database field is required for Run anyway. The accepted unchanged-input path reuses Prepare; date edits and closing discard that state.
### UI workflows

1. **Composition and tree.** Add Reporting.Impl as a host dependency and register AddReportingModule alongside Business and the existing Local DAL/shared context. Reporting is wired into the WinUI host; this composition is implemented. Load GetReportsTree; render names/favorites through existing catalog UI. Do not deserialize every report or call GetById per tree row. Use full GetById only when opening Edit or Run. Disable report-element combine while keeping report-group combine.
2. **Create/Edit.** Use a fixed-size editor with Name, optional single-line Description immediately after Name, Group and Favorite, followed by Type, Grouping, Period, From/To, Turnover-only Hide empty periods and three classification filters. New reports use the defaults above and an editable device-local yyyy-MM-dd HH:mm:ss name. Each date control has a clear-to-null button and a Today button using the existing Ledger icon; Today sets that field to the device-local current date. Explicit From > To disables Save; errors/warnings appear at the bottom, not beside fields. Editor Save never requests the 60-period confirmation. Existing reports use GetById then ConvertToDefinition; preserve identity outside Json. Each filter has a single-line read-only TextBox without tooltip and a button opening the shared-style treegrid with checkboxes. Keep Root in the tree and All/Unassigned above it. Use compact 16-logical-pixel checkbox indicators, shifted upward by 2 logical pixels, without changing the configured TreeGrid row height or clipping the indicators. Use inherited states and overrides under the target selection contract. Clicking row text only focuses it; checkbox click/Space toggles; triangle or Left/Right Arrow controls expansion; double-click expands/collapses groups and does nothing for elements. Enter performs OK; Cancel keeps previous editor selections. Search/Next/Previous does not change selections; no favorites filter or catalog mutation in these filter popups. Summaries are Selected none, Unassigned, Selected all, Selected followed by up to three individually selected names, or Multiselection for other cases (including group-based selection unless the whole tree is selected). Append + Unassigned to a nonempty tree summary when applicable. Rebuild summaries from current hierarchy/choices without writes. Every editor Save calls ConvertFromDefinition with cleanupSelections=true, including rename-only saves; Add or Update persists the complete ReportParam. Changing Type preserves all settings, including the hidden/ignored HideEmptyPeriods value for Balance. Editor has Save/Cancel only; new reports must be saved before Run.
3. **Changing report Group.** Update does not move an existing report. Use MoveToAnotherGroup as for Accounts, then Update with the resulting GroupId. Validate/serialize the editor state before the first write. The two Business operations commit separately: if movement succeeds but Update fails, the movement remains committed. Reload actual catalog state before retrying; do not present this as atomic move-and-edit or fabricate rollback.
4. **Run.** Read the full report and decode it; initialize the date popup from saved nullable From/To. Only dates are editable here, through From/To controls with clear-to-null and Today buttons (the existing Ledger icon); the runner has Cancel/Run and bottom messages, without period shortcuts or Previous/Next date navigation. Explicit From > To disables Run. Enter in the runner invokes the same action as the current Run or Run anyway button. It observes the same date validation, pending-operation guard and confirmation state; it must not start a duplicate operation or bypass a disabled Run button. While a date-picker popup is open, Enter belongs to that popup rather than submitting the runner. Invoke Prepare asynchronously with the report identity and entered nullable dates, without blocking the UI message loop; the runner must remain responsive during its database reads. While Prepare is pending, disable the date controls (including clear buttons) and Run. Cancel, window close (×) and Esc request the same cooperative cancellation; wait for Prepare to finish cancellation before closing the runner and disposing its operation scope. Do not save dates or calculate after cancellation. When RequiresConfirmation=true, keep the runner open, display the warning at the bottom and replace Run with Run anyway. Keep the preparation result, entered dates and acknowledgment state only in runner RAM; add no database field or persisted confirmation token. Run anyway proceeds without another Prepare for the unchanged inputs. Changing either date clears this state and restores Run; closing the runner discards it. No date save occurs before acceptance. While the runner is open, the UI blocks synchronization, dataset replacement and other input-changing operations; add no corresponding Business-layer locking or restriction. A device-local date change does not invalidate the prepared state or trigger another Prepare/confirmation. Calculate captures device-local today once at its start and uses it for automatic date resolution; do not substitute the preparation date or resolved boundaries. The estimate can therefore differ from the final range across midnight, and no new size confirmation is required for that reason. If entered nullable dates differ from saved nullable dates, change only those fields, call ConvertFromDefinition with cleanupSelections=false and then ordinary Update preserving Name, GroupId, Description, Favorite and every other definition value. If dates are unchanged, skip both conversion and Update. Remembering entered dates is best effort: a failure in the date-save path does not prevent attempting Calculate with those inputs. Do not retry the save automatically or claim it succeeded. Calculation still uses the saved report identity and definition; it can itself fail if the required database/report is unavailable. If calculation succeeds after date saving failed, show the warning Report dates could not be saved in the result footer. The result footer contains only ReportCalculationInfo.Warnings plus this UI date-save warning, not warnings copied from Prepare. Keep this warning in UI orchestration state, separate from ReportCalculationInfo.Warnings; do not mutate the calculation result or export the UI-only warning. Keep the entered dates for calculation regardless of persistence success. Pass the original entered nullable dates to Calculate, not Prepare's resolved dates. Prepare's result is preliminary and never substitutes for the calculation result, even for an empty outcome.
5. **Calculation interaction.** After Run is accepted (including Run anyway when required), close the runner and show one Calculating popup covering asynchronous date saving and the subsequent calculation. Skip the save if dates are unchanged. A save failure is retained as UI warning state without interrupting this popup or stopping Calculate; show it in the successful result footer. Invoke Calculate through an asynchronous host operation that does not block the UI message loop; the Calculating popup must continue repainting and processing window messages. It has no Cancel button; window close and Esc do not close it. Close it automatically when the save/calculation flow completes or fails. Await completion while disabling state-changing user actions, including synchronization/dataset replacement that could modify its input. Do not use parallel operations on the same scoped unit of work. Restore UI availability in a finally path. Cancellation is not invalid data. The operation has no progress callback. The UI guard is not a database lock and does not add Business-layer guards; snapshot isolation stays deferred under REP-FUT-001. Keep input-changing UI operations blocked throughout the runner and calculation flow, restoring availability on completion or exit.
6. **Results.** The result window is resizable but starts from JSON width/height on every opening; never persist manual resizing. It has exactly three regions: fixed-height top column headers, scrollable middle and fixed-height footer. The top has one shared header for classification/combined tables; their sections have no repeated headers. Rates has its own scrolling header. Footer errors/warnings are red on the left with full-text tooltip on overflow, and Close/Export are anchored bottom-right; message length does not increase footer height. All data columns scroll horizontally together with the shared header, without frozen date columns. Titles remain single-line and accessible through horizontal scrolling. Keep the complete calculation result available in RAM for UI and CSV. Represent the scrolling content as section items in one ItemsRepeater with a shared external ScrollViewer: one metadata section, one section per supplied classification/combined table, and an optional Rates section. Each realized section uses ordinary table controls, not custom drawing or a bitmap. Use section-level virtualization/recycling; create all rows inside each realized table section without internal row virtualization, paging or nested scrolling. Different sections may have different heights. Each classification/combined/Rates section title occupies exactly one reportResult.rowHeight. Separate adjacent sections by one reportResult.rowHeight; do not add a trailing inter-section gap after the last section. Derive each table height from its actual Rows.Count multiplied by rowHeight, plus one title row and applicable inter-section spacing; Rates additionally contains its own column-header row of exactly reportResult.rowHeight; reportResult.headerHeight applies only to the fixed top region. Metadata has no section title or column header; its height is its metadata row count multiplied by rowHeight plus applicable inter-section spacing. Its label column width is reportResult.columns.date; its value column occupies the remaining table width. Metadata must not widen the report table area or increase its horizontal scroll extent. Keep metadata values single-line and show the full value in a tooltip when it does not fit. Metadata remains borderless. Report tables align left with an 8-logical-pixel inset shared by the scrolling content and fixed column header. Preserve configured column widths even when the viewport is wider; do not stretch columns or center tables. Data tables use thin horizontal and vertical borders between cells, with their color supplied by reportResult JSON rather than hardcoded. Use reportResult.borderColor, initially #606060, with fixed thickness of 1 logical pixel. Metadata remains borderless. Vertically center text within cells. When a formatted amount/rate does not fit its column, display ellipsis and expose the full formatted value in a tooltip; do not resize columns or fonts or alter stored/exported numbers. Align dates and text to the left, amounts and rates to the right; align each column header according to its data type. This applies to the shared top header and the Rates header. Calculate has already applied HideEmptyPeriods; UI must not filter rows again, assume equal row counts or derive height from EstimatedPeriods. The combined table height uses its own rows, not a classification table row count. The standard virtualizing layout measures realized sections and may estimate offscreen extents; no bespoke exact-offset virtualizing layout is required by this decision. UI formats and displays supplied values rather than recalculating them. Render the returned Currencies, Tables, Rows and Rates in their supplied order; do not recompute or reorder by names. Classification labels have no ancestor paths. Show metadata as a borderless/headerless two-column section at the start of the scrollable middle, one label/value pair per row: Name, Range, Type, Period, Grouping, Empty rows. Name comes from the calculation result; Range combines the effective From/To. Empty rows is visible or hidden for Turnover according to HideEmptyPeriods and is omitted for Balance. Do not include filter summaries. Empty Tables means No matching data in the table area, retaining scrollable metadata, the top header and separate footer warnings; unresolved From displays an em dash. Opening/Total/Closing labels come from row Type, not synthetic dates: Open.Bal., Total and Clos.Bal. For two-date-column Turnover place these labels in End and leave Start blank; for single-date-column layouts place them in Date. Turnover Day uses End as Date; other Turnover periods show Start–End. Balance periods show End only. Turnover opening/closing BaseAmount=null displays blank, distinct from zero. Use SettingsInfo precisions. Combined Balance base amounts are already rounded correctly; never revalue combined currency totals in UI.
7. **CSV.** Pass the displayed calculation object to SaveCsv, write the returned stream starting at position zero, and dispose it. Generate CSV and write the file asynchronously without blocking the UI message loop. Disable Export for the duration of the export flow to prevent duplicate concurrent exports; restore its availability on completion, failure or cancellation. While export is active, disable result Close, window close (×) and Esc; restore them when export ends. Write directly to the permanent destination file, without a temporary file or atomic replacement step. Default filename is Type_Grouping_Period_yyyyMMdd_HHmmss.csv using device-local export time. If the destination filename already exists, append _1, _2, etc. before .csv until a free name is created; never overwrite an existing file. Create the destination with exclusive new-file semantics so a concurrent collision also advances the suffix rather than truncating a file. If writing fails, retain any partial file created by that attempt and show the error with the full actual destination filepath (including any collision suffix); do not delete, roll back or automatically retry the file write. Keep the calculated result available for a user-initiated retry. CSV metadata uses the same Name, Range, Type, Period, Grouping, Empty rows order as UI, as two-column label/value rows; Empty rows is omitted for Balance. Each exported table has its own title and column headers, with an empty row between tables. UI-only errors/warnings and the No matching data message are not exported. Row labels and their Date/End placement match UI. Empty exports retain metadata and column headers without synthetic data/Rates tables. Encoding is UTF-8 BOM, commas and CRLF, escaped text, invariant decimal dot and yyyy-MM-dd dates. CSV Range is formatted as from yyyy-MM-dd to yyyy-MM-dd; unresolved From is the literal hyphen -, for example from - to 2026-12-31, superseding the earlier empty From representation. Export failures retain the existing result and allow retry without Calculate.

### Error and empty-state contract

- If Prepare fails, keep the runner open with the entered dates, show the error in its bottom area, restore Run for manual retry (subject to local date validation), and do not save dates or calculate on that failed preparation attempt.

- InvalidReportDefinitionException: blank/malformed/incompatible Json, absent required definition objects, undefined/unknown enum, conflicting include/exclude identity, invalid hierarchy or reversed explicit run dates. Do not repair or rewrite saved Json on read failure.
- ElementNotFoundException / GroupNotFoundException: missing/deleted report or required group, through Business catalog reads/mutations. InvalidElementException covers invalid catalog inputs and Update with changed GroupId; NotSupportedException covers CombineElements.
- InvalidOperationException during calculation: missing/invalid System configuration, currency/classification or required applicable/initial rate. OverflowException: unrepresentable decimal arithmetic. OperationCanceledException: cancellation. Handle failures using the existing host error presentation; no new HTTP status/error-code taxonomy is introduced.
- A valid empty selection/history/result is not an exception. Prepare.NoMatchingData implies zero estimate and no size confirmation; Calculate returns empty Tables/Rates and warnings. Preparation can find eligible history whose opening totals are zero and whose range has no entries; Calculate may then omit every table. Do not equate preparation success with nonempty results.
- If date Update succeeds and Calculate fails, saved dates remain; show the error and return to the report list. If both date saving and calculation fail, show the calculation error together with the date-save failure message, then return to Reports without opening results. A cancelled or failed export never changes saved reports or the existing calculation.
- **Closed finding REP-REV-001 (2026-12-05):** the user accepts a generic warning such as "One of the filters selects nothing." Naming each empty dimension is not required. Prepare's generic filter warning and Calculate's empty-result feedback remain unchanged; no backend remediation is required.

### Verification and remaining scope

Review at 0e71488: 87 Reporting service tests, 18 report catalog Business tests and 6 report SQLite tests passed (111 total). SQL tests cover lightweight tree projection, nullable filters, exclusive boundaries, repeated-account ordering and eligible transaction filtering. There is no end-to-end WinUI verification, large-dataset benchmark or snapshot-isolation benchmark. Existing unrelated Template test compilation warnings were observed; they do not belong to this Reporting review.

GetOpeningForReport performs one database command with a correlated scalar subquery, not one client round trip per account. The database can still perform repeated searches/sorts. Calculate materializes the selected range's entry projection and result rows, so the 60-period warning is not a memory/performance guarantee. No new performance SLA is invented.

The Reporting UI, runtime composition, guards, rendering, result Name, revised selection semantics and CSV presentation are implemented. The December 5 results above are historical; later recorded verification includes 93 Reporting service tests, 18 WinUi tests and 66 controls tests (see ../reporting/reporting-ui-implementation.md and its logs). These tests were not rerun by this documentation change. REP-REV-001 remains closed.

**Native acceptance — user confirmed, 2026-12-09.** The requesting user explicitly instructed that review item 3 be recorded as confirmed. This is the acceptance source for native export (including collision/partial-write behavior), preparation cancellation and the complete result flow, including large-section scrolling. The source is the user's confirmation in this chat, not a newly executed Codex smoke test; no new run logs, measured results or benchmarks are claimed. Earlier automation limitations remain historical evidence rather than the current acceptance status.

**Implementation follow-up closed — 2026-12-09.** The runner now routes Enter through the existing guarded shortcut mechanism to the same Run/Run anyway button action. Disabled/pending states and open popups retain their guards. WinUI x64 build passed with zero errors and the existing CA1001 warning (docs/reporting/reporting-enter-build.log). No new agent-native keyboard test was performed. The user explicitly requested closure after this fix; Reporting UI scope is closed. Requirements approval remains BRD 0.240 / TRD 0.276 for Reporting only.

The 2026-12-09 checklists at checklists/reporting/ apply to pre-correction BRD 0.240/TRD 0.275. Their original findings remain as historical review evidence, with the correction disposition appended; no whole-product passing review is claimed.
