using System.Security.Claims;

namespace web.bff.Server.Auth;

/// <summary>UI capabilities derived from authenticated roles, not client input.</summary>
internal static class TemplatePermissions
{
    public static string[] FromPrincipal(ClaimsPrincipal user)
    {
        var permissions = new List<string>();
        if (user.IsInRole("api.read") || user.IsInRole("api.write")) permissions.Add("registros.read");
        if (user.IsInRole("api.write")) permissions.Add("registros.write");
        return permissions.ToArray();
    }
}
