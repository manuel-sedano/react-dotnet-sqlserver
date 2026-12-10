-- Development only. sqlcmd variables BFF_DB_PASSWORD and API_DB_PASSWORD are provided by init.sh.
-- Keep the generated local .env; changing passwords on an existing volume requires explicit rotation.
SET NOCOUNT ON;
IF DB_ID(N'DistCache') IS NULL CREATE DATABASE [DistCache];
IF DB_ID(N'YpfTemplate') IS NULL CREATE DATABASE [YpfTemplate];
GO
IF SUSER_ID(N'ypf_bff') IS NULL CREATE LOGIN [ypf_bff] WITH PASSWORD = N'$(BFF_DB_PASSWORD)', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF, DEFAULT_DATABASE = [DistCache];
IF SUSER_ID(N'ypf_api') IS NULL CREATE LOGIN [ypf_api] WITH PASSWORD = N'$(API_DB_PASSWORD)', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF, DEFAULT_DATABASE = [YpfTemplate];
GO
