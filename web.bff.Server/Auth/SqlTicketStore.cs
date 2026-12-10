using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;

namespace web.bff.Server.Auth;

// Store the complete authentication ticket (including tokens) encrypted in DistCache.
// The browser receives only the protected session identifier cookie.
internal sealed class SqlTicketStore : ITicketStore
{
    private readonly IDistributedCache cache;
    private readonly IDataProtector _protector;

    public SqlTicketStore(IDistributedCache cache, IDataProtectionProvider protection)
    {
        this.cache = cache;
        _protector = protection.CreateProtector("Ypf.Bff.Ticket.v1");
    }

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var key = "ticket:" + Guid.NewGuid().ToString("N");
        await RenewAsync(key, ticket);
        return key;
    }

    public Task RenewAsync(string key, AuthenticationTicket ticket) => cache.SetAsync(
        key, _protector.Protect(TicketSerializer.Default.Serialize(ticket)),
        new DistributedCacheEntryOptions
        {
            AbsoluteExpiration = ticket.Properties.ExpiresUtc ?? DateTimeOffset.UtcNow.AddMinutes(30)
        });

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        var value = await cache.GetAsync(key);
        if (value is null) return null;
        try { return TicketSerializer.Default.Deserialize(_protector.Unprotect(value)); }
        catch (CryptographicException) { await cache.RemoveAsync(key); return null; }
    }

    public Task RemoveAsync(string key) => cache.RemoveAsync(key);
}
