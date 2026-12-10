using System.Security.Claims;
using Backend.Application.Common.Interfaces.Security;
using Backend.Infrastructure.Constants;
using Microsoft.AspNetCore.Http;

namespace Backend.Infrastructure.Services;

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public string? Email =>
        User?.FindFirst(AuthorizationConstants.Claims.Email)?.Value
        ?? User?.FindFirst(ClaimTypes.Email)?.Value
        ?? User?.FindFirst(AuthorizationConstants.Claims.Upn)?.Value;

    public string? Name => User?.FindFirst(AuthorizationConstants.Claims.Name)?.Value ?? User?.FindFirst(ClaimTypes.Name)?.Value;

    public IEnumerable<string> Roles =>
        User?.Claims
            .Where(c => c.Type == ClaimTypes.Role || c.Type == AuthorizationConstants.Claims.Roles)
            .Select(c => c.Value)
        ?? Enumerable.Empty<string>();

    public bool IsAuthenticated =>
        User?.Identity?.IsAuthenticated == true;

    public string? GetClaimValue(string claimType) =>
        User?.FindFirst(claimType)?.Value;
}
