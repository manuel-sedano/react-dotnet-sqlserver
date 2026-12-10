using Backend.Application.Common.Interfaces;
using Backend.Infrastructure.Services;
using Backend.Infrastructure.Constants;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.Extensions;

public static class InfrastructureExtension
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddDbContext(configuration, environment);
        services.AddRepositories();
        services.AddServices();

        return services;
    }

    private static IServiceCollection AddDbContext(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var connectionString = BuildConnectionString(configuration);

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseSqlServer(connectionString);

            if (environment.IsDevelopment())
            {
                // Datos sensibles (valores de parámetros SQL) NO se registran, ni siquiera en Development.
                // Solo errores detallados para diagnóstico local.
                options.EnableDetailedErrors();

                options.ConfigureWarnings(w => w.Log(
                    (RelationalEventId.CommandExecuted, LogLevel.Information)));


            }
        });

        return services;
    }

    /// <summary>
    /// Construye la cadena de SQL Server. La contraseña NO vive en appsettings: se lee de
    /// <c>Database:Password</c> (variable de entorno <c>Database__Password</c>, inyectada desde
    /// <c>SA_PASSWORD</c> o desde una cuenta de aplicación). .NET no interpola <c>${VAR}</c> en JSON.
    /// </summary>
    private static string BuildConnectionString(IConfiguration configuration)
    {
        var raw = configuration.GetConnectionString(InfrastructureConfigurationKeys.ConnectionStrings.DefaultConnection);
        if (string.IsNullOrWhiteSpace(raw) || raw.Contains("#{", StringComparison.Ordinal) || raw.Contains("${", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection no está resuelta. Verifique la configuración o las variables de entorno.");
        }

        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(raw);

        var password = configuration["Database:Password"];
        if (string.IsNullOrEmpty(password))
        {
            throw new InvalidOperationException(
                "Falta la contraseña de base de datos. Defina la variable de entorno Database__Password.");
        }

        builder.Password = password;
        return builder.ConnectionString;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        // agregar servicios de repositorio aquí
        return services;
    }

    private static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<IRegistroService, RegistroService>();
        services.AddScoped<ITaskService, TaskService>();
        return services;
    }
}
