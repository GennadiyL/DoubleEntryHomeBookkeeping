# Setup / Databases conversation review

2026-12-29 · backend e34dcde · [BRD](../../BRD.md) 0.262 scoped approval plus draft 0.263 · [TRD](../../TRD.md) 0.310 draft.
Start here for the next discussion. See [business findings](brd-quality.md) and [technical findings](trd-quality.md).
The October consolidated reviews and the Reporting review have separate scopes.

## What is connected

| Business capability | Detailed case in TRD 92–99 | Operations | Outcome and alternative |
| --- | --- | --- | --- |
| BC-001, FR-001 with BC-002 naming rules | UC-001-04 | OP-080, OP-075 | Create standalone offline. Reject a duplicate display name. |
| BC-002, FR-002 | UC-002-04 | OP-001, OP-081 | Open and remember a usable Local. A failed switch preserves selection. |
| BC-002, FR-002 | UC-002-05 | OP-081/082/079/046/047 | Open a match or attach to Active. On retry check for an installed copy before generating a key. |
| BC-002, FR-002 | UC-002-06 | OP-083/046/047/043 | Publish, install and activate. Preserve edits on interrupted creation. |
| BC-002, FR-002 | UC-002-07 | OP-084/085 | Disconnect offline after consent. One best-effort notice. |
| BC-002, FR-002 | UC-002-08 | OP-082/086/043 | Delete by Owner. Preserve a link on timeout. |
| BC-009, FR-009 | UC-009-06 | OP-043/047 | Reject an expired caller before applying changes. Clean markers and unused snapshots. |
| BC-010, FR-010 | UC-010-04 | OP-043/046/047 | Continue after a lost acknowledgement. Replay each retained batch at most once on Master. |

All four in-scope capabilities have cases. All eight cases cite operations in TRD 110–122 and the operation
inventory at 2085–2136. These are counts of references, not proof of correct contracts or production wiring.

## Handoff boundary

| ID | Severity | Evidence and scope | Expected, observed and disposition |
| --- | --- | --- | --- |
| TRACE-F-001 | Important | UC-002-04 through UC-002-08, UC-009-06, TRD 171 and 220, host registrations below | The redesigned path needs authenticated owner resolution and both DALs. It exists in tests. Production hosts still select legacy or partial registration. Keep this distinction explicit when resuming the cloud work. |

- WinUI: Dehb.WinUi/Hosting/BusinessHost.cs still uses AddMasterModule, AddMasterSetup,
  AddSynchronizationModule and AddLocalMasterAdapter. AddDatabaseSynchronization is the new client choice.
- Server: Master.Azure/Program.cs uses AddMasterModule without AddMasterAdministration. The latter currently
  complements the former and needs the Administration DAL and IMasterOwnerContext. MasterService still accepts
  an optional registry. Consolidating the registrations and requiring the registry were discussed, not implemented.
- Evidence: UnitTests.EntityFramework.SqLite/Synchronization/DatabasesTests.cs composes the new paths with a
  substitute owner and a SQLite test registry. This does not establish Azure SQL, authentication or UI readiness.
- The standalone coding recommendations in docs/implementation/skills1.md are outside the requirements baseline.

Traceability verdict: Fail for production handoff. One Important finding. Across the three reviews there are
eight distinct findings, five Important and three Minor. Formal readiness is not established. The approved
scope excludes later amendments, the TRD is a draft and the current mappings need review. No change to source
requirements or code was made by this review.
