using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace web.bff.Server.Auth;

internal static class AuthEndpoints
{
    public static void MapTemplateAuth(this WebApplication app)
    {
        app.MapGet("/.auth/login", () => Results.Challenge(
            new AuthenticationProperties { RedirectUri = "/" },
            [OpenIdConnectDefaults.AuthenticationScheme])).AllowAnonymous();

        app.MapGet("/.auth/me", (HttpContext context) =>
        {
            var user = context.User;
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new
            {
                id = user.FindFirst("sub")?.Value,
                name = user.FindFirst("name")?.Value ?? user.FindFirst("preferred_username")?.Value,
                email = user.FindFirst("email")?.Value,
                roles = user.FindAll("roles").Select(c => c.Value).ToArray(),
                permissions = TemplatePermissions.FromPrincipal(user)
            });
        }).RequireAuthorization();

        app.MapGet("/.auth/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { token = antiforgery.GetAndStoreTokens(context).RequestToken });
        }).RequireAuthorization();

        app.MapPost("/.auth/end-session", async (HttpContext context, IAntiforgery antiforgery) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context)) return Results.BadRequest();
            return Results.SignOut(new AuthenticationProperties { RedirectUri = "/" },
                [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]);
        }).RequireAuthorization();
    }
}
