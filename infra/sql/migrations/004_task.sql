USE [YpfTemplate];
GO
IF OBJECT_ID(N'dbo.Task', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Task (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Task PRIMARY KEY,
        Title NVARCHAR(500) NOT NULL,
        IsCompleted BIT NOT NULL CONSTRAINT DF_Task_IsCompleted DEFAULT 0,
        IsActive BIT NOT NULL CONSTRAINT DF_Task_IsActive DEFAULT 1,
        StableOrder INT NOT NULL CONSTRAINT DF_Task_StableOrder DEFAULT 0,
        RowVersion ROWVERSION NOT NULL
    );
    CREATE INDEX IX_Task_StableOrder_Id ON dbo.Task (StableOrder, Id);
END;
GO
