using Backend.Infrastructure.Constants;

namespace Backend.Infrastructure.Security;

/// <summary>
/// Strongly-typed options for mapping Identity Provider (IdP) role names to
/// internal application role names used in authorization policies.
/// </summary>
/// <remarks>
/// <b>When to use this vs. <see cref="AuthorizationConstants.Roles"/>:</b>
/// <list type="bullet">
///   <item>
///     <see cref="AuthorizationConstants.Roles"/> holds the <b>default</b> compile-time role strings.
///     They are used when no external configuration section is present.
///   </item>
///   <item>
///     <c>RoleMappingOptions</c> (this class) holds <b>environment-specific overrides</b> loaded from
///     <c>appsettings.json</c> → section <c>"RoleMapping"</c>.
///     Use this when the IdP role names differ between environments (e.g. DEV vs. PROD Azure AD tenants)
///     or when migrating to a new Identity Provider without recompiling.
///   </item>
/// </list>
///
/// <b>Example appsettings.json entry:</b>
/// <code>
/// "RoleMapping": {
///   "ReadRole":  "YPF_WELLS_BACKEND.read",
///   "WriteRole": "YPF_WELLS_BACKEND.write"
/// }
/// </code>
///
/// <b>Design note:</b> Keeping defaults in <see cref="AuthorizationConstants.Roles"/> and optional
/// overrides here follows the Open/Closed principle — the application works out of the box with no
/// configuration, and operators can override without touching code.
/// </remarks>
public sealed class RoleMappingOptions
{
    /// <summary>Configuration section name in appsettings.json.</summary>
    public const string SectionName = "RoleMapping";

    /// <summary>
    /// IdP role name that grants read access.
    /// Defaults to <see cref="AuthorizationConstants.Roles.Read"/> when not set in configuration.
    /// </summary>
    public string ReadRole { get; init; } = AuthorizationConstants.Roles.Read;

    /// <summary>
    /// IdP role name that grants write access.
    /// Defaults to <see cref="AuthorizationConstants.Roles.Write"/> when not set in configuration.
    /// </summary>
    public string WriteRole { get; init; } = AuthorizationConstants.Roles.Write;
}
