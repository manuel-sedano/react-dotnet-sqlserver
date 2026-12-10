using Backend.Application.Common.Interfaces;
using Backend.Application.Common.Interfaces.Security;
using Backend.Application.Services;
using Backend.Infrastructure.Services;

namespace Backend.Api.Extensions;

public static class ContainerExtension
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        // Servicios de salud de la API
        services.AddScoped<IDatabaseHealthService, DatabaseHealthService>();
        services.AddScoped<IHealthCheckService, HealthCheckService>();



        return services;
    }
}
