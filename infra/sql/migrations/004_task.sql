USE [YpfTemplate];
GO
IF DATABASE_PRINCIPAL_ID(N'ypf_api') IS NULL CREATE USER [ypf_api] FOR LOGIN [ypf_api] WITH DEFAULT_SCHEMA = [dbo];
IF OBJECT_ID(N'dbo.Task', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Task (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Task PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        Title NVARCHAR(200) NOT NULL,
        IsCompleted BIT NOT NULL CONSTRAINT DF_Task_IsCompleted DEFAULT 0,
        SortOrder BIGINT NOT NULL,
        RowVersion ROWVERSION NOT NULL
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Task_SortOrder_Id' AND object_id = OBJECT_ID(N'dbo.Task'))
    CREATE INDEX IX_Task_SortOrder_Id ON dbo.Task (SortOrder, Id);
GO
CREATE OR ALTER PROCEDURE dbo.Task_List AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Title, IsCompleted, SortOrder, RowVersion
    FROM dbo.Task
    ORDER BY SortOrder, Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Task_Insert @Title NVARCHAR(200), @SortOrder BIGINT AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Task (Title, SortOrder)
    OUTPUT INSERTED.Id, INSERTED.Title, INSERTED.IsCompleted, INSERTED.SortOrder, INSERTED.RowVersion
    VALUES (@Title, @SortOrder);
END;
GO
CREATE OR ALTER PROCEDURE dbo.Task_UpdateTitle @Id UNIQUEIDENTIFIER, @Title NVARCHAR(200), @RowVersion BINARY(8) AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Task SET Title = @Title
    OUTPUT INSERTED.Id, INSERTED.Title, INSERTED.IsCompleted, INSERTED.SortOrder, INSERTED.RowVersion
    WHERE Id = @Id AND RowVersion = @RowVersion;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Task_ToggleCompletion @Id UNIQUEIDENTIFIER, @RowVersion BINARY(8) AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Task SET IsCompleted = IIF(IsCompleted = 1, 0, 1)
    OUTPUT INSERTED.Id, INSERTED.Title, INSERTED.IsCompleted, INSERTED.SortOrder, INSERTED.RowVersion
    WHERE Id = @Id AND RowVersion = @RowVersion;
END;
GO
GRANT EXECUTE ON dbo.Task_List TO ypf_api;
GRANT EXECUTE ON dbo.Task_Insert TO ypf_api;
GRANT EXECUTE ON dbo.Task_UpdateTitle TO ypf_api;
GRANT EXECUTE ON dbo.Task_ToggleCompletion TO ypf_api;
GO
