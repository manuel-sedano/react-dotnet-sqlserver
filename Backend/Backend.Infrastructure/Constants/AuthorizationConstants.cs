namespace Backend.Infrastructure.Constants;

/// <summary>
/// Centralized authorization constants for the application.
/// Single source of truth for policy names, role names, JWT claim types,
/// media type strings, and authentication scheme names used across
/// the Infrastructure and API layers.
/// </summary>
/// <remarks>
/// <b>Design decision — why constants live here and not in Application/Domain:</b>
/// Policy names and role names are tightly coupled to how the IdP (Azure AD) issues
/// tokens and how ASP.NET Core policies are registered in Infrastructure.
/// Application and Domain layers must NOT reference these; they operate on the
/// <c>ICurrentUserService</c> abstraction instead.
///
/// <b>What belongs here vs. appsettings.json:</b>
/// <list type="bullet">
///   <item>Compile-time invariants (policy names, claim type keys, role names) → constants here.</item>
///   <item>Environment-specific values (ClientId, TenantId, connection strings) → appsettings.json / IOptions.</item>
///   <item>IdP role mapping (external → internal), if ever needed → appsettings.json via <c>RoleMappingOptions</c>.</item>
/// </list>
/// </remarks>
public static class AuthorizationConstants
{
    // ── Authorization Policy Names ───────────────────────────────────────────
    // These strings are used both when registering policies (AddAuthorization)
    // and when applying them on controllers ([Authorize(Policy = ...)]).
    // Any rename is a single-point change caught by the compiler.
    /// <summary>Authorization policy names registered in <c>AddAuthorization</c>.</summary>
    public static class Policies
    {
        /// <summary>
        /// Policy that allows callers holding the <see cref="Roles.Read"/> role.
        /// Register: <c>options.AddPolicy(Policies.Read, …)</c>.
        /// Consume: <c>[Authorize(Policy = Policies.Read)]</c>.
        /// </summary>
        public const string Read = "read";

        /// <summary>Policy that allows callers holding the <see cref="Roles.Write"/> role.</summary>
        public const string Write = "write";

        /// <summary>Policy that allows callers holding either the read <b>or</b> write role.</summary>
        public const string ReadOrWrite = "readOrWrite";
    }

    // ── IdP / External Role Names ────────────────────────────────────────────
    // Roles assigned by the Identity Provider (Azure AD app roles).
    // These are the exact strings that appear inside the JWT "roles" claim.
    // Changing the IdP role name requires updating only this nested class.
    /// <summary>
    /// Role names as they appear in JWT tokens issued by the Identity Provider (Azure AD).
    /// Must match the App Role definitions in the Azure AD application manifest.
    /// These are mapped to <see cref="InternalRoles"/> by <c>RoleClaimsTransformation</c>.
    /// </summary>
    public static class Roles
    {
        /// <summary>Azure AD app role that grants read access. Maps to <see cref="InternalRoles.Read"/>.</summary>
        public const string Read = "api.read";

        /// <summary>Rol de escritura emitido por el IdP (Keycloak: <c>api.write</c>). Mapea a <see cref="InternalRoles.Write"/>.</summary>
        public const string Write = "api.write";
    }

    // ── Internal / Normalized Role Names ────────────────────────────────────
    // Stable application-level role names used in policy definitions.
    // These are independent of the IdP and do not change
    // when the Identity Provider or its app-role naming convention changes.
    // RoleClaimsTransformation maps Roles.* → InternalRoles.* at runtime.
    /// <summary>
    /// Internal application role names used in <c>AddAuthorization</c> policies
    /// and in the simulated authentication middleware.
    /// Decoupled from IdP-specific role names in <see cref="Roles"/>.
    /// </summary>
    public static class InternalRoles
    {
        /// <summary>
        /// Normalized read role (<c>api.read</c>).
        /// Added to the principal by <c>RoleClaimsTransformation</c> when the IdP
        /// token contains <see cref="Roles.Read"/>.
        /// </summary>
        public const string Read = "api.read";

        /// <summary>
        /// Normalized write role (<c>api.write</c>).
        /// Added to the principal by <c>RoleClaimsTransformation</c> when the IdP
        /// token contains <see cref="Roles.Write"/>.
        /// </summary>
        public const string Write = "api.write";
    }

    // ── JWT Claim Type Keys ──────────────────────────────────────────────────
    // Azure AD v2.0 tokens use short claim names (e.g. "roles", "scp") instead
    // of the legacy WS-Federation URI strings in System.Security.Claims.ClaimTypes.
    // We define them explicitly to avoid relying on magic strings scattered in code.
    /// <summary>
    /// JWT claim type keys used when reading claims from a <see cref="System.Security.Claims.ClaimsPrincipal"/>.
    /// </summary>
    public static class Claims
    {
        /// <summary>Subject identifier claim (<c>sub</c>). Unique immutable user ID in the token.</summary>
        public const string Sub = "sub";

        /// <summary>
        /// User principal name claim (<c>upn</c>). Azure AD-specific email alias.
        /// Used as a fallback email source when the standard <c>email</c> claim is absent.
        /// </summary>
        public const string Upn = "upn";

        /// <summary>Email address claim (<c>email</c>). Standard OIDC email claim.</summary>
        public const string Email = "email";

        /// <summary>Display name claim (<c>name</c>). Full display name of the authenticated user.</summary>
        public const string Name = "name";

        /// <summary>
        /// Roles claim (<c>roles</c>). Azure AD v2.0 app-roles claim key.
        /// Used as <c>RoleClaimType</c> in <see cref="Microsoft.IdentityModel.Tokens.TokenValidationParameters"/>
        /// so that <c>User.IsInRole(…)</c> and <c>RequireRole(…)</c> work correctly.
        /// </summary>
        public const string Roles = "roles";

        /// <summary>Scopes claim (<c>scp</c>). Space-separated list of delegated permission scopes.</summary>
        public const string Scopes = "scp";

        /// <summary>
        /// WS-Federation legacy email claim URI.
        /// Azure AD may include this alongside <c>upn</c> in some token configurations.
        /// Used as a secondary fallback when resolving the caller's email address.
        /// </summary>
        public const string LegacyEmail =
            "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress";
    }

    // ── Media Types ──────────────────────────────────────────────────────────
    /// <summary>HTTP media type strings used in response Content-Type headers.</summary>
    public static class MediaTypes
    {
        /// <summary>
        /// RFC 7807 Problem Details JSON media type (<c>application/problem+json</c>).
        /// Used in 401 / 403 / error responses to comply with the ProblemDetails standard.
        /// </summary>
        public const string ProblemJson = "application/problem+json";
    }

    // ── Authentication Scheme Names ──────────────────────────────────────────
}
