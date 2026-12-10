namespace Backend.Infrastructure.Constants;

/// <summary>
/// Claim type identifiers used in JWT token validation and claims-based identity resolution.
/// These values are specific to the Azure AD / OIDC token format consumed by this application.
/// </summary>
/// <remarks>
/// Kept internal to the Infrastructure layer to avoid leaking IdP-specific claim names
/// into Application or Domain. The API layer has its own <c>ClaimNames</c> for
/// presentation-level concerns (e.g. logging, diagnostics endpoints).
///
/// For claim types that must also be referenced from the API layer (e.g. in middleware or
/// controllers), use <see cref="AuthorizationConstants.Claims"/> instead — it is the
/// public-facing surface of the same constants.
/// </remarks>
internal static class ClaimTypeConstants
{
    /// <summary>
    /// Azure AD v2.0 roles claim (<c>roles</c>).
    /// Used as <c>RoleClaimType</c> in <c>TokenValidationParameters</c> so that
    /// ASP.NET Core's role-based authorization evaluates the correct claim.
    /// </summary>
    internal const string Roles = AuthorizationConstants.Claims.Roles;

    /// <summary>Scopes claim (<c>scp</c>). Space-separated delegated permission scopes.</summary>
    internal const string Scopes = AuthorizationConstants.Claims.Scopes;

    /// <summary>Subject identifier (<c>sub</c>). Unique, immutable user identifier.</summary>
    internal const string Sub = AuthorizationConstants.Claims.Sub;

    /// <summary>
    /// User principal name (<c>upn</c>). Azure AD email alias.
    /// Primary email fallback when the standard <c>email</c> claim is absent.
    /// </summary>
    internal const string Upn = AuthorizationConstants.Claims.Upn;

    /// <summary>Standard OIDC email claim (<c>email</c>).</summary>
    internal const string Email = AuthorizationConstants.Claims.Email;

    /// <summary>
    /// WS-Federation legacy email claim URI.
    /// Secondary fallback email source present in some Azure AD token configurations.
    /// </summary>
    internal const string LegacyEmail = AuthorizationConstants.Claims.LegacyEmail;
}
