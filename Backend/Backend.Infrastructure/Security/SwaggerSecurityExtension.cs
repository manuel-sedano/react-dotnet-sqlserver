using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;

namespace Backend.Infrastructure.Security;

public static class SwaggerSecurityExtension
{
    public static IServiceCollection AddSwaggerWithOAuth(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title       = "Backend API",
                Version     = "v1",
                Description =
                    "API REST con Clean Architecture. Todos los endpoints " +
                    "requieren autenticación JWT Bearer (OIDC). " +
                    "Usar el botón Authorize para ingresar el token.",
                Contact = new OpenApiContact
                {
                    Name  = "Equipo Backend",
                    Email = "backend-team@company.com"
                }
            });

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Access token OIDC de la API (solo diagnóstico interno)."
            });
            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    Array.Empty<string>()
                }
            });

            c.EnableAnnotations();
            c.UseInlineDefinitionsForEnums();
            c.OrderActionsBy(api => api.RelativePath);

            var xmlFile = $"{Assembly.GetEntryAssembly()?.GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }
        });

        return services;
    }
}
