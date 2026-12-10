using Backend.Infrastructure.Constants;

namespace Backend.Api.Constants;

/// <summary>
/// JWT claim type name constants for use in the API layer (controllers, middleware).
/// </summary>
/// <remarks>
/// Compile-time aliases of <see cref="AuthorizationConstants.Claims"/>,
/// the single source of truth in the Infrastructure layer.
/// </remarks>
public static class ClaimNames
{
    /// <inheritdoc cref="AuthorizationConstants.Claims.Sub"/>
    public const string Sub    = AuthorizationConstants.Claims.Sub;

    /// <inheritdoc cref="AuthorizationConstants.Claims.Email"/>
    public const string Email  = AuthorizationConstants.Claims.Email;

    /// <inheritdoc cref="AuthorizationConstants.Claims.Name"/>
    public const string Name   = AuthorizationConstants.Claims.Name;

    /// <inheritdoc cref="AuthorizationConstants.Claims.Roles"/>
    public const string Roles  = AuthorizationConstants.Claims.Roles;

    /// <inheritdoc cref="AuthorizationConstants.Claims.Scopes"/>
    public const string Scopes = AuthorizationConstants.Claims.Scopes;
}
