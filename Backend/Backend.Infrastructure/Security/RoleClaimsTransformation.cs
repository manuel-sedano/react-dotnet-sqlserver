using System.Security.Claims;
using Backend.Infrastructure.Constants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Security;

/// <summary>
/// Transforms IdP-specific role claims (e.g. <c>api.read</c> emitted by Keycloak) into
/// stable internal role names that the authorization policies always reference.
/// </summary>
/// <remarks>
/// <b>Why this exists:</b> the role names assigned by the identity provider may change
/// between environments or providers. By translating at the authentication boundary:
/// <list type="bullet">
///   <item>Authorization policies never need updating when the IdP role name changes.</item>
///   <item>The mapping is overridable per-environment via <c>appsettings.json</c>
///         → <c>RoleMapping</c> section, without recompiling.</item>
/// </list>
///
/// <b>Registration:</b> registered as <c>IClaimsTransformation</c> in
/// <see cref="Backend.Infrastructure.Extensions.AuthenticationExtension.AddAuthenticationWithOpenId"/>.
/// ASP.NET Core invokes it automatically after every successful authentication.
///
/// <b>Idempotency:</b> the transformation only adds a new claim when the matching
/// internal role is not already present, so calling it multiple times is safe.
/// </remarks>
public sealed class RoleClaimsTransformation : IClaimsTransformation
{
    private readonly RoleMappingOptions _mapping;

    public RoleClaimsTransformation(IOptions<RoleMappingOptions> options)
    {
        _mapping = options.Value;
    }

    /// <inheritdoc />
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        // Build a lookup of IdP role → internal role using the configured mapping.
        // Using a dictionary allows O(1) lookups and makes future additions trivial.
        var map = BuildRoleMap();

        var identity = (ClaimsIdentity?)principal.Identity;
        if (identity is null)
        {
            return Task.FromResult(principal);
        }

        // Collect all current role claim values to check for idempotency below.
        var existingRoles = new HashSet<string>(
            principal.Claims
                .Where(c => c.Type == ClaimTypes.Role || c.Type == AuthorizationConstants.Claims.Roles)
                .Select(c => c.Value),
            StringComparer.OrdinalIgnoreCase);

        var claimsToAdd = new List<Claim>();

        foreach (var (idpRole, internalRole) in map)
        {
            if (existingRoles.Contains(idpRole) && !existingRoles.Contains(internalRole))
            {
                // Add internal role as ClaimTypes.Role so that User.IsInRole() and
                // RequireRole() policies work correctly.
                claimsToAdd.Add(new Claim(identity.RoleClaimType, internalRole, ClaimValueTypes.String));
            }
        }

        if (claimsToAdd.Count == 0)
        {
            return Task.FromResult(principal);
        }

        // Clone the principal to avoid mutating the original (required by the interface contract).
        var cloned = principal.Clone();
        ((ClaimsIdentity)cloned.Identity!).AddClaims(claimsToAdd);

        return Task.FromResult(cloned);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Builds the IdP role → internal role mapping from options.
    // Adding a new role pair only requires updating RoleMappingOptions /
    // appsettings.json — no code change needed here.
    // ─────────────────────────────────────────────────────────────────────────
    private Dictionary<string, string> BuildRoleMap() => new(StringComparer.OrdinalIgnoreCase)
    {
        [_mapping.ReadRole]  = AuthorizationConstants.InternalRoles.Read,
        [_mapping.WriteRole] = AuthorizationConstants.InternalRoles.Write
    };
}
