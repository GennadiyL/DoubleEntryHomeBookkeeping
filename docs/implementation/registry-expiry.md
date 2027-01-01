# Enable expiry and cleanup retries in an existing administration registry

The registry needs `CK_Master_Publication` to allow both 4 (`Expired`) and 5 (`Purged`). Fresh registries already support both states. The Local and Master bookkeeping files stay on SQLite v5.

Use the matching script for an existing three-state or four-state registry before running the updated host. Stop all hosts that access it and back up the registry first. Run the entire script in one connection and stop on the first error. Roll back any open transaction on failure. The scripts preserve the existing registry rows. They cannot reconstruct publications already removed by earlier cleanup.

Keep all existing `Expired` rows in state 4. On the next `ListMasters` or `CreateMaster` for their Owner the service retries cleanup, treating missing files as already removed. It records `Purged` only after successful cleanup. Both states retain the original Owner and Local identity.

## SQLite registry.db

`EnsureCreatedAsync` does not update an existing constraint. Check that the existing `Master` table has the six columns and three indexes shown below and no custom triggers or indexes. SQLite requires rebuilding that table.

```sql
PRAGMA foreign_keys = ON;
BEGIN IMMEDIATE;
CREATE TABLE "MasterWithExpiry" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Master" PRIMARY KEY,
    "OwnerId" TEXT NOT NULL,
    "OriginatorKey" TEXT NOT NULL,
    "State" INTEGER NOT NULL,
    "LastOriginatorEdit" TEXT NOT NULL,
    "LastOriginatorContact" TEXT NULL,
    CONSTRAINT "CK_Master_Publication" CHECK (
        ("State" = 1 AND "LastOriginatorContact" IS NULL) OR
        ("State" IN (2, 3, 4, 5) AND "LastOriginatorContact" IS NOT NULL)
    ),
    CONSTRAINT "FK_Master_Owner" FOREIGN KEY ("OwnerId") REFERENCES "Owner" ("Id")
);
INSERT INTO "MasterWithExpiry" ("Id", "OwnerId", "OriginatorKey", "State", "LastOriginatorEdit", "LastOriginatorContact")
SELECT "Id", "OwnerId", "OriginatorKey", "State", "LastOriginatorEdit", "LastOriginatorContact" FROM "Master";
DROP TABLE "Master";
ALTER TABLE "MasterWithExpiry" RENAME TO "Master";
CREATE INDEX "IX_Master_Owner_State_Contact" ON "Master" ("OwnerId", "State", "LastOriginatorContact");
CREATE UNIQUE INDEX "UX_Master_New" ON "Master" ("OwnerId", "OriginatorKey") WHERE [State] = 1;
CREATE UNIQUE INDEX "UX_Master_Created" ON "Master" ("OwnerId", "OriginatorKey") WHERE [State] = 2;
COMMIT;
PRAGMA foreign_key_check;
PRAGMA integrity_check;
```

Expect no foreign key violations and an integrity result of `ok`.

## Azure SQL

```sql
SET XACT_ABORT ON;
BEGIN TRANSACTION;
ALTER TABLE dbo.[Master] DROP CONSTRAINT CK_Master_Publication;
ALTER TABLE dbo.[Master] WITH CHECK ADD CONSTRAINT CK_Master_Publication CHECK (
    ([State] = 1 AND LastOriginatorContact IS NULL) OR
    ([State] IN (2, 3, 4, 5) AND LastOriginatorContact IS NOT NULL)
);
COMMIT TRANSACTION;
```

Use [verify.sql](../../backend/Administration.DataAccess.EntityFramework.AzureSql/Assets/verify.sql) in a test database to exercise publication, activation, expiry, purge and explicit deletion.
