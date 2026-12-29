# Setup / Databases technical review

2026-12-29 · [TRD](../../TRD.md) 0.310 draft · [BRD](../../BRD.md) 0.262 scoped approval and 0.263 draft.
Compared with backend revision e34dcde. This is a scoped review of the discussion, not a release sign-off.

## Recorded

- TRD 17–36 defines Databases, local filenames, bundled Assets, appsettings.json beside the executable and
  atomic Assets/settings.json updates. The initial lastOpenedLocalDatasetKey is empty.
- TRD 42–49, 126–129 and 193–210 define publication, Owner and OriginatorKey, LastOriginatorEdit,
  LastOriginatorContact, conditional writes and deletion evidence. The server returns the authoritative key.
- TRD 57–84, 105–108 and 237 cover operation behavior, ordered replay, empty outgoing batches after installation,
  the acknowledgement boundary, three-day and 90-day cleanup, and a fresh Attach identity per uninstalled attempt.
- TRD 143–181 separates IMasterService from IMasterAdministrationService within Master. Both can use both DALs.
  Administration uses shared Azure SQL. Private databases use SQLite. No separate Administration business layer.
- TRD 189–237 covers UTC naming, direct mapping, shared UnitOfWork disposal, repository factories, scoped
  selection, inline CreateLocal, LastLocalEdit, registration receipt cascade, fresh scripts and no migration.
  TD-003 at line 2460 is closed. Keep the directoryPath overloads for isolated downloads.

## Findings

| ID | Severity | Evidence and scope | Expected, observed and disposition |
| --- | --- | --- | --- |
| TRD-F-001 | Important | SVC-001, TRD 53, 75, 191, 2068 and 2085–2092 | Line 53 assigns the redesigned actions to the legacy interface. Map them to Synchronization.Contracts.Services.Databases.ILocalSetupService. Label old Setup identities and calls at 439 and 463 as legacy only. OP-079 remains idempotent for the same key. A fresh ConnectLocal call without an installed match generates a new key. |
| TRD-F-002 | Important | OP-043, OP-080–086, TRD 1485 | The text restricts SynchronizationGate to Synchronize. The shared singleton also guards OpenLocal, CreateLocal, CreateMaster, ConnectLocal, DisconnectLocal and DeleteMaster. Document exclusion across scopes and release on cancellation or exception. It does not guard all business writes. |
| TRD-F-003 | Important | OP-083, TRD 43 and 46, LocalSetupService.CreateMaster and MasterAdministrationService.CreateMaster | The TRD says to read identity and edit time from the backup. The client reads LocalConfig before backup and passes the earlier edit time to installation. The server reads the uploaded copy. Distinguish these observations and verify a concurrent edit between the two reads. Retain the final stale-write guard. |
| TRD-F-004 | Minor | TRD 5, 541 and 699 | The header and revision history say 0.310. The full-document status still names 0.309. Reconcile the version and record the later Attach and command changes on revision. |
| TRD-F-005 | Minor | TRD 43, 216–224 and 1472, OP-043/080/081/083/084 | The current behavior is more complete than the command inventory. Cross-reference the interfaces below and distinguish the legacy installation path. |

## Implementation evidence for the next review

Paths are relative to backend. This inventory records the observed implementation. It does not prescribe additional APIs.

| Area | Evidence at e34dcde |
| --- | --- |
| Local selection | DataAccess.Contracts/ILocalSettings.cs has GetCurrentKey and SetCurrentKey. IDatabaseFiles has GetLocalKeys, GetLocalPath and GetCandidatePath. No IPendingAttachment or persistent pending key. |
| Publication and downloads | ICreateBackupCommand.CreateBackup supplies the Local upload stream. ICreateSnapshotCommand.CreateSnapshot creates the revision file before publication. A Candidate is prepared for local installation. |
| Installation | IInstallCandidateCommand has InstallNewLocal, InstallAfterPublication with required expectedEdit, and InstallAfterSynchronization. InstallInitial and IDownloadOperation.RunInitial are obsolete. Prepare and Validate use explicit units. |
| Reset and cleanup | ILocalDatasetOperation.Detach preserves Local identity. IResetSynchronizationCommand.Reset clears tracking and only removes LocalConfig for Master. IPurgeDeletedCommand.Purge takes an inclusive revision. A potential split of Reset was deferred. |
| Registry | Master.Impl/Operations/MasterRegistry contains IMasterRegistryOperation and its implementation. It handles ownership, locking, publication state, cleanup and reclamation. IMasterOwnerContext.GetOwnerKey supplies authenticated identity. MasterKeyHelper contains Parse, Unavailable and Removed. MasterOperationException and MasterFailure remain in Exchange.Models.Databases. |
| Gate | Synchronization.Impl/Services/SynchronizationGate.cs uses private SemaphoreSlim, Enter and an idempotent Releaser. UnitTests.Synchronization/SynchronizationGateTests.cs covers repeated disposal across scopes. |

Verdict: Fail. Five findings, three Important and two Minor. Separate internal implementation details
from observable technical requirements. No new version, public contract approval or deployment is implied.
