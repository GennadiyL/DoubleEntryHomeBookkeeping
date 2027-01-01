-- Run separately after 001-schema.sql in a test database.
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT ON;
IF @@TRANCOUNT <> 0 THROW 51000, 'Run outside a transaction.', 1;

DECLARE @owner uniqueidentifier = NEWID(), @old uniqueidentifier = NEWID(),
        @new uniqueidentifier = NEWID(), @local varchar(36) = CONVERT(varchar(36), NEWID()),
        @published datetime2(7) = SYSUTCDATETIME();

BEGIN TRANSACTION;
INSERT dbo.[Owner] (Id, OwnerKey) VALUES (@owner, CONVERT(varchar(36), NEWID()));
INSERT dbo.[Master] (Id, OwnerId, OriginatorKey, [State], LastOriginatorEdit, LastOriginatorContact)
VALUES (@old, @owner, @local, 2, DATEADD(day, -1, @published), @published),
       (@new, @owner, @local, 1, @published, NULL);

UPDATE dbo.[Master] SET [State] = 4 WHERE OwnerId = @owner AND Id = @old AND [State] = 2
    AND LastOriginatorContact <= DATEADD(day, -3, @published);
IF @@ROWCOUNT <> 0 THROW 51001, 'Cleanup removed a recent publication.', 1;

UPDATE dbo.[Master] SET [State] = 3
WHERE OwnerId = @owner AND Id = @old AND OriginatorKey = @local AND [State] = 2;
IF @@ROWCOUNT <> 1 THROW 51002, 'Activation failed.', 1;

DELETE dbo.[Master] WHERE OwnerId = @owner AND Id = @old AND [State] = 2;
IF @@ROWCOUNT <> 0 THROW 51003, 'Replacement removed an active Master.', 1;

UPDATE dbo.[Master] SET [State] = 2, LastOriginatorContact = @published
WHERE OwnerId = @owner AND Id = @new AND [State] = 1;
IF @@ROWCOUNT <> 1 THROW 51004, 'Publication failed.', 1;

-- A newer snapshot replaces the unconfirmed publication while the active one survives.
DECLARE @replacement uniqueidentifier = NEWID();
INSERT dbo.[Master] (Id, OwnerId, OriginatorKey, [State], LastOriginatorEdit)
VALUES (@replacement, @owner, @local, 1, DATEADD(second, 1, @published));

DELETE dbo.[Master] WHERE OwnerId = @owner AND Id = @new AND [State] = 2;
IF @@ROWCOUNT <> 1 THROW 51006, 'Removal of the predecessor failed.', 1;
UPDATE dbo.[Master] SET [State] = 2, LastOriginatorContact = @published
WHERE OwnerId = @owner AND Id = @replacement AND [State] = 1;
IF @@ROWCOUNT <> 1 THROW 51007, 'Replacement publication failed.', 1;

UPDATE dbo.[Master] SET [State] = 3
WHERE OwnerId = @owner AND Id = @replacement AND OriginatorKey = @local AND [State] = 2;
IF @@ROWCOUNT <> 1 THROW 51008, 'Second activation failed.', 1;

DECLARE @expired uniqueidentifier = NEWID();
INSERT dbo.[Master] (Id, OwnerId, OriginatorKey, [State], LastOriginatorEdit, LastOriginatorContact)
VALUES (@expired, @owner, @local, 2, @published, DATEADD(day, -3, @published));
UPDATE dbo.[Master] SET [State] = 4
WHERE Id = @expired AND OwnerId = @owner AND [State] = 2
    AND LastOriginatorContact <= DATEADD(day, -3, @published);
IF @@ROWCOUNT <> 1 THROW 51009, 'Publication did not expire.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.[Master] WHERE Id = @expired AND OwnerId = @owner AND [State] = 4
    AND OriginatorKey = @local)
    THROW 51010, 'Missing expiry evidence.', 1;

UPDATE dbo.[Master] SET [State] = 5
WHERE Id = @replacement AND OwnerId = @owner AND [State] = 4;
IF @@ROWCOUNT <> 0 THROW 51011, 'Purge changed an active publication.', 1;
UPDATE dbo.[Master] SET [State] = 5
WHERE Id = @expired AND OwnerId = @owner AND [State] = 4;
IF @@ROWCOUNT <> 1 THROW 51012, 'Purge did not complete.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.[Master] WHERE Id = @expired AND OwnerId = @owner AND [State] = 5
    AND OriginatorKey = @local)
    THROW 51013, 'Missing originator after purge.', 1;

DELETE dbo.[Master] WHERE OwnerId = @owner AND Id = @old;
IF @@ROWCOUNT <> 1 THROW 51005, 'Explicit deletion failed.', 1;
INSERT dbo.DeletedMaster (Id, OwnerId) VALUES (@old, @owner);
ROLLBACK TRANSACTION;
