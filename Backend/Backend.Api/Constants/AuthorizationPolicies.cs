using Backend.Infrastructure.Constants;

namespace Backend.Api.Constants;

/// <summary>
/// Authorization policy name constants for use in the API layer —
/// <c>[Authorize(Policy = AuthorizationPolicies.Read)]</c>.
/// </summary>
/// <remarks>
/// These are compile-time aliases of <see cref="AuthorizationConstants.Policies"/>,
/// the single source of truth defined in the Infrastructure layer.
/// Keeping this thin facade in the API layer avoids scattering
/// <c>AuthorizationConstants.Policies.*</c> references across controller attributes
/// and preserves the familiar short syntax for decoration.
/// </remarks>
public static class AuthorizationPolicies
{
    /// <inheritdoc cref="AuthorizationConstants.Policies.Read"/>
    public const string Read        = AuthorizationConstants.Policies.Read;

    /// <inheritdoc cref="AuthorizationConstants.Policies.Write"/>
    public const string Write       = AuthorizationConstants.Policies.Write;

    /// <inheritdoc cref="AuthorizationConstants.Policies.ReadOrWrite"/>
    public const string ReadOrWrite = AuthorizationConstants.Policies.ReadOrWrite;
}
