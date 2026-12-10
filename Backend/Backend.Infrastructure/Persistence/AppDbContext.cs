using Backend.Domain.Registros;
using Backend.Domain.Tasks;
using Backend.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Registro> Registros => Set<Registro>();
    public DbSet<Backend.Domain.Tasks.Task> Tasks => Set<Backend.Domain.Tasks.Task>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("dbo");
        // RBAC examples are not backed by tables in this template.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly,
            type => type != typeof(Configurations.ApplicationUserConfiguration)
                && type != typeof(Configurations.RoleConfiguration)
                && type != typeof(Configurations.UserRoleConfiguration));
        base.OnModelCreating(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>()
            .HaveConversion<UtcDateTimeConverter>();

        configurationBuilder.Properties<DateTime?>()
            .HaveConversion<NullableUtcDateTimeConverter>();
    }
}
