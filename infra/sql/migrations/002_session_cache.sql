USE [DistCache];
GO
IF DATABASE_PRINCIPAL_ID(N'ypf_bff') IS NULL CREATE USER [ypf_bff] FOR LOGIN [ypf_bff] WITH DEFAULT_SCHEMA = [dbo];
IF OBJECT_ID(N'dbo.CacheData', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CacheData (
        Id NVARCHAR(449) COLLATE SQL_Latin1_General_CP1_CS_AS NOT NULL PRIMARY KEY,
        Value VARBINARY(MAX) NOT NULL,
        ExpiresAtTime DATETIMEOFFSET NOT NULL,
        SlidingExpirationInSeconds BIGINT NULL,
        AbsoluteExpiration DATETIMEOFFSET NULL
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'Index_ExpiresAtTime' AND object_id = OBJECT_ID(N'dbo.CacheData'))
    CREATE INDEX Index_ExpiresAtTime ON dbo.CacheData (ExpiresAtTime);
GO
IF IS_ROLEMEMBER(N'db_datareader', N'ypf_bff') = 1 ALTER ROLE db_datareader DROP MEMBER ypf_bff;
IF IS_ROLEMEMBER(N'db_datawriter', N'ypf_bff') = 1 ALTER ROLE db_datawriter DROP MEMBER ypf_bff;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.CacheData TO ypf_bff;
GO
