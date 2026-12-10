using Microsoft.Extensions.Configuration;

namespace Backend.Infrastructure.Security;

/// <summary>
/// Configuración OIDC/OAuth 2.0 genérica de la API. Compatible con cualquier
/// proveedor estándar (Keycloak por defecto en el template, Entra ID u otros).
/// Sección: <c>OpenId</c>.
/// </summary>
public sealed class OpenIdSetting
{
    /// <summary>Audience esperado en el access token (client id de la API).</summary>
    public string Audience { get; }

    /// <summary>
    /// URL del issuer OIDC (realm de Keycloak, p. ej. <c>http://localhost:8080/realms/ypf-template</c>).
    /// Se usa como <c>Authority</c> para descubrir <c>.well-known/openid-configuration</c>
    /// y como issuer válido.
    /// </summary>
    public string Authority { get; }

    /// <summary>
    /// Issuer adicional opcional (p. ej. URL pública del IdP si difiere de la URL interna del contenedor).
    /// </summary>
    public string? ValidIssuer { get; }

    /// <summary>Indica si se exige HTTPS en metadata OIDC (true fuera de Development).</summary>
    public bool RequireHttpsMetadata { get; }

    /// <summary>Claim de roles que lee JwtBearer.</summary>
    public string RoleClaimType { get; }

    private readonly Dictionary<string, string> _scopes;

    public OpenIdSetting(IConfiguration configuration)
    {
        var section = configuration.GetSection("OpenId");

        Audience = section["Audience"] ?? throw new InvalidOperationException(
            "OpenId:Audience is required but was not found in configuration.");

        Authority = section["Authority"]?.TrimEnd('/') ?? throw new InvalidOperationException(
            "OpenId:Authority is required but was not found in configuration.");

        ValidIssuer = string.IsNullOrWhiteSpace(section["ValidIssuer"]) ? null : section["ValidIssuer"]!.TrimEnd('/');

        RequireHttpsMetadata = !bool.TryParse(section["RequireHttpsMetadata"], out var requireHttps) || requireHttps;

        if (string.IsNullOrWhiteSpace(Audience) || !Uri.TryCreate(Authority, UriKind.Absolute, out var issuer) ||
            (issuer.Scheme != Uri.UriSchemeHttps && issuer.Scheme != Uri.UriSchemeHttp))
            throw new InvalidOperationException("OpenId:Authority y Audience deben estar configurados.");

        RoleClaimType = string.IsNullOrWhiteSpace(section["RoleClaimType"]) ? "roles" : section["RoleClaimType"]!;

        _scopes = new Dictionary<string, string>();
        section.GetSection("Scopes").Bind(_scopes);
    }

    public string[] GetScopesAsArray() => _scopes.Values.ToArray();
}
