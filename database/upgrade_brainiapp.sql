SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
IF DB_NAME() <> 'BrainiAppDB'
    THROW 51010, 'This upgrade script is restricted to the BrainiAppDB database.', 1;

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = '2026-12-01-brainiapp-v8')
BEGIN

EXEC('ALTER TABLE dbo.Users ALTER COLUMN UserPassword nvarchar(512) NOT NULL');
IF EXISTS (SELECT RTRIM(UserName) FROM dbo.Users WHERE RTRIM(UserName) <> '' GROUP BY RTRIM(UserName) HAVING COUNT(*) > 1)
    THROW 51000, 'Duplicate usernames found; resolve before applying auth schema.', 1;
IF EXISTS (SELECT RTRIM(UserEmail) FROM dbo.Users WHERE RTRIM(UserEmail) <> '' GROUP BY RTRIM(UserEmail) HAVING COUNT(*) > 1)
    THROW 51001, 'Duplicate emails found; resolve before applying auth schema.', 1;
IF EXISTS (SELECT 1 FROM dbo.Users WHERE RTRIM(UserName) = '' OR RTRIM(UserEmail) = '')
    THROW 51004, 'Blank username or email found; resolve before applying auth schema.', 1;
IF COL_LENGTH('dbo.Users', 'Role') IS NULL
BEGIN
        EXEC('ALTER TABLE dbo.Users ADD Role varchar(30) NOT NULL CONSTRAINT DF_Users_Role DEFAULT ''User'' WITH VALUES');
        EXEC('UPDATE dbo.Users SET Role = CASE WHEN RTRIM(UserName) = ''admin'' THEN ''Admin'' ELSE ''User'' END');
END;
IF EXISTS (SELECT UserId, ProjectId FROM dbo.ProjectsByUser GROUP BY UserId, ProjectId HAVING COUNT(*) > 1)
    THROW 51002, 'Duplicate project memberships found; resolve before applying auth schema.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.ProjectsByUser') AND name = 'UX_ProjectsByUser_User_Project')
    EXEC('CREATE UNIQUE INDEX UX_ProjectsByUser_User_Project ON dbo.ProjectsByUser(UserId, ProjectId)');
EXEC('ALTER TABLE dbo.Errors ALTER COLUMN ErrorMessage varchar(4000) NULL');
EXEC('ALTER TABLE dbo.Errors ALTER COLUMN ErrorOrigin varchar(4000) NULL');
EXEC('ALTER TABLE dbo.Errors ALTER COLUMN ErrorSolution varchar(4000) NOT NULL');
IF COL_LENGTH('dbo.Errors', 'RootCause') IS NULL ALTER TABLE dbo.Errors ADD RootCause varchar(4000) NULL;
IF COL_LENGTH('dbo.Errors', 'Status') IS NULL ALTER TABLE dbo.Errors ADD Status varchar(100) NOT NULL CONSTRAINT DF_Errors_Status DEFAULT 'Pending' WITH VALUES;
IF COL_LENGTH('dbo.Errors', 'Environment') IS NULL ALTER TABLE dbo.Errors ADD Environment varchar(200) NULL;
IF COL_LENGTH('dbo.Errors', 'Tags') IS NULL ALTER TABLE dbo.Errors ADD Tags nvarchar(max) NOT NULL CONSTRAINT DF_Errors_Tags DEFAULT '[]' WITH VALUES;
IF COL_LENGTH('dbo.Errors', 'RelatedEntries') IS NULL ALTER TABLE dbo.Errors ADD RelatedEntries nvarchar(max) NOT NULL CONSTRAINT DF_Errors_Related DEFAULT '[]' WITH VALUES;
IF COL_LENGTH('dbo.Errors', 'IsFavorite') IS NULL ALTER TABLE dbo.Errors ADD IsFavorite bit NOT NULL CONSTRAINT DF_Errors_Favorite DEFAULT 0 WITH VALUES;
IF COL_LENGTH('dbo.Errors', 'HistoryJson') IS NULL ALTER TABLE dbo.Errors ADD HistoryJson nvarchar(max) NULL;

EXEC('ALTER TABLE dbo.Configurations ALTER COLUMN Context varchar(4000) NOT NULL');
EXEC('ALTER TABLE dbo.Configurations ALTER COLUMN Objective varchar(4000) NOT NULL');
EXEC('ALTER TABLE dbo.Configurations ALTER COLUMN Detail varchar(8000) NOT NULL');
EXEC('ALTER TABLE dbo.Configurations ALTER COLUMN Observation varchar(4000) NULL');
IF COL_LENGTH('dbo.Configurations', 'Prerequisites') IS NULL ALTER TABLE dbo.Configurations ADD Prerequisites varchar(4000) NULL;
IF COL_LENGTH('dbo.Configurations', 'Instructions') IS NULL ALTER TABLE dbo.Configurations ADD Instructions varchar(4000) NULL;
IF COL_LENGTH('dbo.Configurations', 'Tags') IS NULL ALTER TABLE dbo.Configurations ADD Tags nvarchar(max) NOT NULL CONSTRAINT DF_Configurations_Tags DEFAULT '[]' WITH VALUES;
IF COL_LENGTH('dbo.Configurations', 'RelatedEntries') IS NULL ALTER TABLE dbo.Configurations ADD RelatedEntries nvarchar(max) NOT NULL CONSTRAINT DF_Configurations_Related DEFAULT '[]' WITH VALUES;
IF COL_LENGTH('dbo.Configurations', 'IsFavorite') IS NULL ALTER TABLE dbo.Configurations ADD IsFavorite bit NOT NULL CONSTRAINT DF_Configurations_Favorite DEFAULT 0 WITH VALUES;
IF COL_LENGTH('dbo.Configurations', 'HistoryJson') IS NULL ALTER TABLE dbo.Configurations ADD HistoryJson nvarchar(max) NULL;

EXEC('ALTER TABLE dbo.ADRDecisions ALTER COLUMN Analysis varchar(8000) NOT NULL');
EXEC('ALTER TABLE dbo.ADRDecisions ALTER COLUMN DecisionTaken varchar(4000) NOT NULL');
IF COL_LENGTH('dbo.ADRDecisions', 'Context') IS NULL ALTER TABLE dbo.ADRDecisions ADD Context varchar(4000) NULL;
IF COL_LENGTH('dbo.ADRDecisions', 'Alternatives') IS NULL ALTER TABLE dbo.ADRDecisions ADD Alternatives varchar(4000) NULL;
IF COL_LENGTH('dbo.ADRDecisions', 'Consequences') IS NULL ALTER TABLE dbo.ADRDecisions ADD Consequences varchar(4000) NULL;
IF COL_LENGTH('dbo.ADRDecisions', 'Status') IS NULL ALTER TABLE dbo.ADRDecisions ADD Status varchar(100) NOT NULL CONSTRAINT DF_ADR_Status DEFAULT 'Proposed' WITH VALUES;
IF COL_LENGTH('dbo.ADRDecisions', 'Tags') IS NULL ALTER TABLE dbo.ADRDecisions ADD Tags nvarchar(max) NOT NULL CONSTRAINT DF_ADR_Tags DEFAULT '[]' WITH VALUES;
IF COL_LENGTH('dbo.ADRDecisions', 'RelatedEntries') IS NULL ALTER TABLE dbo.ADRDecisions ADD RelatedEntries nvarchar(max) NOT NULL CONSTRAINT DF_ADR_Related DEFAULT '[]' WITH VALUES;
IF COL_LENGTH('dbo.ADRDecisions', 'IsFavorite') IS NULL ALTER TABLE dbo.ADRDecisions ADD IsFavorite bit NOT NULL CONSTRAINT DF_ADR_Favorite DEFAULT 0 WITH VALUES;
IF COL_LENGTH('dbo.ADRDecisions', 'HistoryJson') IS NULL ALTER TABLE dbo.ADRDecisions ADD HistoryJson nvarchar(max) NULL;

INSERT INTO dbo.SchemaVersions(Version, AppliedAt) VALUES ('2026-12-01-brainiapp-v8', SYSUTCDATETIME());
END;

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = '2026-12-01-brainiapp-unique-indexes-v2')
BEGIN
    IF EXISTS (SELECT UserName FROM dbo.Users GROUP BY UserName HAVING COUNT(*) > 1)
        THROW 51000, 'Duplicate usernames found; resolve before adding unique index.', 1;
    IF EXISTS (SELECT UserEmail FROM dbo.Users GROUP BY UserEmail HAVING COUNT(*) > 1)
        THROW 51001, 'Duplicate emails found; resolve before adding unique index.', 1;
    IF EXISTS (SELECT UserId, ProjectId FROM dbo.ProjectsByUser GROUP BY UserId, ProjectId HAVING COUNT(*) > 1)
        THROW 51002, 'Duplicate project memberships found; resolve before adding unique index.', 1;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'UX_Users_UserName')
        EXEC('CREATE UNIQUE INDEX UX_Users_UserName ON dbo.Users(UserName)');
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'UX_Users_UserEmail')
        EXEC('CREATE UNIQUE INDEX UX_Users_UserEmail ON dbo.Users(UserEmail)');
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.ProjectsByUser') AND name = 'UX_ProjectsByUser_User_Project')
        EXEC('CREATE UNIQUE INDEX UX_ProjectsByUser_User_Project ON dbo.ProjectsByUser(UserId, ProjectId)');
    INSERT INTO dbo.SchemaVersions(Version, AppliedAt) VALUES ('2026-12-01-brainiapp-unique-indexes-v2', SYSUTCDATETIME());
END;

COMMIT TRANSACTION;
