namespace Backend.IntegrationTests;

/// <summary>Local fast tests need no SQL credentials; Compose explicitly requires the SQL test.</summary>
public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("REQUIRE_SQL_TESTS") != "1" &&
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("API_DB_PASSWORD")))
            Skip = "SQL Server not configured. Run the Compose test profile for real integration tests.";
    }
}
