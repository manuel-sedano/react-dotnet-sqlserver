USE [YpfTemplate];
GO
IF DATABASE_PRINCIPAL_ID(N'ypf_api') IS NULL CREATE USER [ypf_api] FOR LOGIN [ypf_api] WITH DEFAULT_SCHEMA = [dbo];
IF OBJECT_ID(N'dbo.Registro', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Registro (
        IdRegistro INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Registro PRIMARY KEY,
        Nombre NVARCHAR(200) NOT NULL,
        Descripcion NVARCHAR(1000) NULL,
        FechaAlta DATETIME2 NOT NULL CONSTRAINT DF_Registro_FechaAlta DEFAULT SYSUTCDATETIME(),
        UsuarioAlta NVARCHAR(256) NOT NULL,
        RowVersion ROWVERSION NOT NULL
    );
END;
GO
CREATE OR ALTER PROCEDURE dbo.Registro_Select @IdRegistro INT = NULL AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdRegistro, Nombre, Descripcion, FechaAlta, UsuarioAlta, RowVersion FROM dbo.Registro
    WHERE @IdRegistro IS NULL OR IdRegistro = @IdRegistro ORDER BY IdRegistro DESC;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Registro_Insert @Nombre NVARCHAR(200), @Descripcion NVARCHAR(1000), @UsuarioAlta NVARCHAR(256) AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Registro (Nombre, Descripcion, UsuarioAlta)
    OUTPUT INSERTED.IdRegistro, INSERTED.Nombre, INSERTED.Descripcion, INSERTED.FechaAlta, INSERTED.UsuarioAlta, INSERTED.RowVersion
    VALUES (@Nombre, @Descripcion, @UsuarioAlta);
END;
GO
CREATE OR ALTER PROCEDURE dbo.Registro_Update @IdRegistro INT, @Nombre NVARCHAR(200), @Descripcion NVARCHAR(1000) AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Registro SET Nombre = @Nombre, Descripcion = @Descripcion
    OUTPUT INSERTED.IdRegistro, INSERTED.Nombre, INSERTED.Descripcion, INSERTED.FechaAlta, INSERTED.UsuarioAlta, INSERTED.RowVersion
    WHERE IdRegistro = @IdRegistro;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Registro_Delete @IdRegistro INT AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.Registro
    OUTPUT DELETED.IdRegistro, DELETED.Nombre, DELETED.Descripcion, DELETED.FechaAlta, DELETED.UsuarioAlta, DELETED.RowVersion
    WHERE IdRegistro = @IdRegistro;
END;
GO
IF IS_ROLEMEMBER(N'db_datareader', N'ypf_api') = 1 ALTER ROLE db_datareader DROP MEMBER ypf_api;
IF IS_ROLEMEMBER(N'db_datawriter', N'ypf_api') = 1 ALTER ROLE db_datawriter DROP MEMBER ypf_api;
GRANT EXECUTE ON dbo.Registro_Select TO ypf_api;
GRANT EXECUTE ON dbo.Registro_Insert TO ypf_api;
GRANT EXECUTE ON dbo.Registro_Update TO ypf_api;
GRANT EXECUTE ON dbo.Registro_Delete TO ypf_api;
GO

CREATE OR ALTER PROCEDURE dbo.Registro_List @Page INT, @Limit INT, @Total INT OUTPUT AS
BEGIN
    SET NOCOUNT ON;
    IF @Page < 1 OR @Limit < 1 OR @Limit > 100
        THROW 50001, 'Invalid pagination parameters.', 1;
    SELECT @Total = COUNT(*) FROM dbo.Registro;
    SELECT IdRegistro, Nombre, Descripcion, FechaAlta, UsuarioAlta, RowVersion
    FROM dbo.Registro ORDER BY IdRegistro DESC
    OFFSET (CONVERT(BIGINT, @Page) - 1) * @Limit ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
GRANT EXECUTE ON dbo.Registro_List TO ypf_api;
GO
