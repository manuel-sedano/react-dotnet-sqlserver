using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Backend.IntegrationTests;

public sealed class RegistroSqlTests
{
    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task RegistroRoundTripUsesRealSqlAndLimitedPermissions()
    {
        var password = Environment.GetEnvironmentVariable("API_DB_PASSWORD")
            ?? throw new InvalidOperationException("Execute the SQL test using the Compose test profile.");
        var connection = new SqlConnectionStringBuilder
        {
            DataSource = "sqlserver,1433",
            InitialCatalog = "YpfTemplate",
            UserID = "ypf_api",
            Password = password,
            TrustServerCertificate = true
        }.ConnectionString;
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options;
        var label = "integration-" + Guid.NewGuid().ToString("N");
        int? id = null;
        try
        {
            await using (var db = new AppDbContext(options))
            {
                var service = new RegistroService(db);
                var created = await service.CreateAsync(label, null, "integration-test", default);
                id = created.IdRegistro;
                Assert.True(id > 0);
                var page = await service.ListAsync(1, 1, default);
                Assert.Single(page.Data);
                Assert.True(page.Total >= 1);
                Assert.Equal(1, page.Page);
                Assert.Equal(1, page.Limit);
                Assert.Equal(id.Value, Assert.Single(page.Data).IdRegistro);
                var empty = await service.ListAsync(int.MaxValue, 1, default);
                Assert.Empty(empty.Data);
                Assert.Equal(page.Total, empty.Total);
            }
            await using (var db = new AppDbContext(options))
            {
                var service = new RegistroService(db);
                Assert.Equal(label, (await service.GetAsync(id.GetValueOrDefault(), default))?.Nombre);
                Assert.True(await service.UpdateAsync(id.Value, label + "-updated", "test", default));
                Assert.Equal(label + "-updated", (await service.GetAsync(id.Value, default))?.Nombre);
            }
            await using var sql = new SqlConnection(connection);
            await sql.OpenAsync();
            await using var forbidden = new SqlCommand("SELECT TOP (1) IdRegistro FROM dbo.Registro", sql);
            var denied = await Assert.ThrowsAsync<SqlException>(async () => { await forbidden.ExecuteScalarAsync(); });
            Assert.Equal(229, denied.Number);
        }
        finally
        {
            if (id is not null)
            {
                await using var db = new AppDbContext(options);
                await new RegistroService(db).DeleteAsync(id.Value, default);
            }
        }
    }
}
