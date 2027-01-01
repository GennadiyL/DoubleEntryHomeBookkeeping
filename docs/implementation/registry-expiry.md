# Enable expiry in an existing administration registry

The previous `CK_Master_Publication` constraint rejects state 4 (`Expired`). Fresh registries already support it. The Local and Master bookkeeping files stay on SQLite v5.

Use the matching script only for an existing registry with the original three-state schema. Stop all hosts that access it and back up the registry first. Run the entire script in one connection and stop on the first error. Roll back any open transaction on failure. The scripts preserve the existing registry rows. They cannot reconstruct publications already removed by earlier cleanup.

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
        ("State" IN (2, 3, 4) AND "LastOriginatorContact" IS NOT NULL)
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
    ([State] IN (2, 3, 4) AND LastOriginatorContact IS NOT NULL)
);
COMMIT TRANSACTION;
```

Use [verify.sql](../../backend/Administration.DataAccess.EntityFramework.AzureSql/Assets/verify.sql) in a test database to exercise publication, activation, expiry and explicit deletion.
