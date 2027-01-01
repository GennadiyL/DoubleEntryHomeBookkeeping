-- Fresh DEHB administration database. Run once in the target Azure SQL database.
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

BEGIN TRANSACTION;

CREATE TABLE dbo.[Owner] (
    Id uniqueidentifier NOT NULL CONSTRAINT PK_Owner PRIMARY KEY,
    OwnerKey varchar(36) NOT NULL CONSTRAINT UQ_Owner_OwnerKey UNIQUE
);

CREATE TABLE dbo.[Master] (
    Id uniqueidentifier NOT NULL CONSTRAINT PK_Master PRIMARY KEY,
    OwnerId uniqueidentifier NOT NULL,
    OriginatorKey varchar(36) NOT NULL,
    [State] tinyint NOT NULL,
    LastOriginatorEdit datetime2(7) NOT NULL,
    LastOriginatorContact datetime2(7) NULL,
    CONSTRAINT FK_Master_Owner FOREIGN KEY (OwnerId) REFERENCES dbo.[Owner](Id),
    CONSTRAINT CK_Master_Publication CHECK (
        ([State] = 1 AND LastOriginatorContact IS NULL) OR
        ([State] IN (2, 3, 4, 5) AND LastOriginatorContact IS NOT NULL)
    )
);

CREATE INDEX IX_Master_Owner_State_Contact
    ON dbo.[Master] (OwnerId, [State], LastOriginatorContact);

-- A staged replacement can coexist with its unconfirmed predecessor.
CREATE UNIQUE INDEX UX_Master_New
    ON dbo.[Master] (OwnerId, OriginatorKey) WHERE [State] = 1;
CREATE UNIQUE INDEX UX_Master_Created
    ON dbo.[Master] (OwnerId, OriginatorKey) WHERE [State] = 2;

CREATE TABLE dbo.DeletedMaster (
    Id uniqueidentifier NOT NULL CONSTRAINT PK_DeletedMaster PRIMARY KEY,
    OwnerId uniqueidentifier NOT NULL,
    CONSTRAINT FK_DeletedMaster_Owner FOREIGN KEY (OwnerId) REFERENCES dbo.[Owner](Id)
);

COMMIT TRANSACTION;
