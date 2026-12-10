using Template.Security;
using System.Net;
using System.Text.Json;
using Backend.Infrastructure.Constants;
using Backend.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.Extensions;

/// <summary>
/// Extension methods for registering authentication and authorization services.
/// All magic strings have been replaced by constants from <see cref="AuthorizationConstants"/>.
/// Role names used in policies are resolved from <see cref="RoleMappingOptions"/> so they
/// can be overridden per-environment via appsettings.json without recompiling.
///
/// <para><b>Security event logging (structured, via ILogger backed by Serilog):</b></para>
/// <list type="bullet">
///   <item><term>OnAuthenticationFailed</term><description>Logs Warning with CorrelationId, Path, and failure reason.</description></item>
///   <item><term>OnChallenge (401)</term><description>Logs Warning for unauthenticated access attempts.</description></item>
///   <item><term>OnForbidden (403)</term><description>Logs Warning for authenticated-but-unauthorized access attempts, including UserId.</description></item>
///   <item><term>OnTokenValidated</term><description>Logs Debug for successful authentication (low noise).</description></item>
/// </list>
/// </summary>
public static class AuthenticationExtension
{
    private const string CorrelationIdKey = "CorrelationId";

    private static readonly JsonSerializerOptions _problemJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static IServiceCollection AddAuthenticationWithOpenId(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var openIdSetting = new OpenIdSetting(configuration);
        services.AddSingleton(openIdSetting);

        var oidcConfiguration = new OidcConfiguration(openIdSetting);

        // Register RoleMappingOptions so it can be injected by RoleClaimsTransformation.
        services.Configure<RoleMappingOptions>(
            configuration.GetSection(RoleMappingOptions.SectionName));

        // Register the claims transformation that maps IdP roles → internal roles.
        // ASP.NET Core calls IClaimsTransformation.TransformAsync after every successful auth.
        services.AddScoped<IClaimsTransformation, RoleClaimsTransformation>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority                 = openIdSetting.Authority;
                options.MapInboundClaims = false;
                if (!openIdSetting.RequireHttpsMetadata && configuration["OpenId:BackchannelBaseUrl"] is { Length: > 0 } internalUrl)
                    options.BackchannelHttpHandler = new LocalBackchannelHandler(openIdSetting.Authority, internalUrl);
                options.Audience                  = openIdSetting.Audience;
                options.RequireHttpsMetadata      = openIdSetting.RequireHttpsMetadata;
                options.TokenValidationParameters = oidcConfiguration.Build();

                options.Events = new JwtBearerEvents
                {
                    // ── Token validation failed (malformed / expired / bad signature) ──────
                    OnAuthenticationFailed = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILogger<JwtBearerEvents>>();

                        var correlationId = context.HttpContext.Items[CorrelationIdKey]?.ToString()
                                         ?? context.HttpContext.TraceIdentifier;

                        logger.LogWarning(
                            context.Exception,
                            "Security event — JWT authentication failed | " +
                            "Method: {Method} | Path: {Path} | " +
                            "CorrelationId: {CorrelationId} | " +
                            "FailureReason: {FailureReason}",
                            context.HttpContext.Request.Method,
                            context.HttpContext.Request.Path.Value,
                            correlationId,
                            context.Exception.Message);

                        return Task.CompletedTask;
                    },

                    // ── Token successfully validated ──────────────────────────────────────
                    OnTokenValidated = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILogger<JwtBearerEvents>>();

                        var email = context.Principal?
                            .FindFirst(AuthorizationConstants.Claims.Upn)?.Value
                            ?? context.Principal?
                            .FindFirst(AuthorizationConstants.Claims.LegacyEmail)?.Value
                            ?? "unknown";

                        var correlationId = context.HttpContext.Items[CorrelationIdKey]?.ToString()
                                         ?? context.HttpContext.TraceIdentifier;

                        logger.LogDebug(
                            "JWT token validated | " +
                            "UserEmail: {UserEmail} | Path: {Path} | " +
                            "CorrelationId: {CorrelationId}",
                            email,
                            context.HttpContext.Request.Path.Value,
                            correlationId);

                        return Task.CompletedTask;
                    },

                    // ── 401 Unauthorized — no token or token rejected ─────────────────────
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();

                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILogger<JwtBearerEvents>>();

                        var correlationId = context.HttpContext.Items[CorrelationIdKey]?.ToString()
                                         ?? context.HttpContext.TraceIdentifier;

                        logger.LogWarning(
                            "Security event — Unauthorized (401) | " +
                            "Method: {Method} | Path: {Path} | " +
                            "CorrelationId: {CorrelationId} | " +
                            "Error: {AuthError} | ErrorDescription: {AuthErrorDescription}",
                            context.HttpContext.Request.Method,
                            context.HttpContext.Request.Path.Value,
                            correlationId,
                            context.Error ?? "none",
                            context.ErrorDescription ?? "none");

                        context.Response.StatusCode  = (int)HttpStatusCode.Unauthorized;
                        context.Response.ContentType = AuthorizationConstants.MediaTypes.ProblemJson;

                        var problem = new
                        {
                            type          = ProblemDetailsTypes.Unauthorized,
                            title         = "Unauthorized",
                            status        = (int)HttpStatusCode.Unauthorized,
                            detail        = "No está autenticado. Por favor inicie sesión.",
                            correlationId
                        };

                        await context.Response.WriteAsJsonAsync(problem, _problemJsonOptions, AuthorizationConstants.MediaTypes.ProblemJson);
                    },

                    // ── 403 Forbidden — authenticated but lacks required role/scope ────────
                    OnForbidden = async context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILogger<JwtBearerEvents>>();

                        var correlationId = context.HttpContext.Items[CorrelationIdKey]?.ToString()
                                         ?? context.HttpContext.TraceIdentifier;

                        // At this point authentication succeeded, so the principal is populated.
                        var userId = context.HttpContext.User
                                        .FindFirst(AuthorizationConstants.Claims.Sub)?.Value
                                  ?? context.HttpContext.User
                                        .FindFirst(AuthorizationConstants.Claims.Upn)?.Value
                                  ?? "anonymous";

                        logger.LogWarning(
                            "Security event — Forbidden (403) | " +
                            "Method: {Method} | Path: {Path} | " +
                            "CorrelationId: {CorrelationId} | UserId: {UserId}",
                            context.HttpContext.Request.Method,
                            context.HttpContext.Request.Path.Value,
                            correlationId,
                            userId);

                        context.Response.StatusCode  = (int)HttpStatusCode.Forbidden;
                        context.Response.ContentType = AuthorizationConstants.MediaTypes.ProblemJson;

                        var problem = new
                        {
                            type          = ProblemDetailsTypes.Forbidden,
                            title         = "Forbidden",
                            status        = (int)HttpStatusCode.Forbidden,
                            detail        = "No tiene permisos para realizar esta operación.",
                            correlationId
                        };

                        await context.Response.WriteAsJsonAsync(problem, _problemJsonOptions, AuthorizationConstants.MediaTypes.ProblemJson);
                    }
                };
            });

        // Policies reference stable internal role names (InternalRoles.*), not IdP-specific ones.
        // RoleClaimsTransformation ensures IdP tokens are normalized to internal roles before
        // authorization is evaluated, so these policies work regardless of the IdP used.
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationConstants.Policies.Read, policy =>
                policy.RequireRole(AuthorizationConstants.InternalRoles.Read));

            options.AddPolicy(AuthorizationConstants.Policies.Write, policy =>
                policy.RequireRole(AuthorizationConstants.InternalRoles.Write));

            options.AddPolicy(AuthorizationConstants.Policies.ReadOrWrite, policy =>
                policy.RequireRole(
                    AuthorizationConstants.InternalRoles.Read,
                    AuthorizationConstants.InternalRoles.Write));
        });

        return services;
    }
}
