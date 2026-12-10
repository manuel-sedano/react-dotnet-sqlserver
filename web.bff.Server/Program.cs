using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Context;
using Template.Security;
using web.bff.Server.Auth;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
builder.Host.UseSerilog((context, log) => log.ReadFrom.Configuration(context.Configuration).Enrich.FromLogContext().WriteTo.Console());

var cacheConnection = builder.Configuration.GetConnectionString("DbCache");
if (string.IsNullOrWhiteSpace(cacheConnection)) throw new InvalidOperationException("Defina ConnectionStrings__DbCache.");
var oidc = builder.Configuration.GetSection("Oidc");
var authority = oidc["Authority"] ?? throw new InvalidOperationException("Defina Oidc__Authority.");
var local = builder.Environment.IsDevelopment();
// Preview-specific cookie names prevent cross-port collisions on localhost.
var previewId = builder.Configuration["Preview:InstanceId"];
if (!string.IsNullOrEmpty(previewId) && (!local || !System.Text.RegularExpressions.Regex.IsMatch(previewId, "\\A[a-f0-9]{16}\\z")))
    throw new InvalidOperationException("Invalid local preview instance id.");
var cookieSuffix = string.IsNullOrEmpty(previewId) ? "" : $"-{previewId}";
var issuerOrigin = new Uri(authority).GetLeftPart(UriPartial.Authority);
if (!local && !authority.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("El IdP debe utilizar HTTPS fuera de desarrollo.");

builder.Services.AddDistributedSqlServerCache(options =>
{
    options.ConnectionString = cacheConnection;
    options.SchemaName = "dbo";
    options.TableName = "CacheData";
});
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("ypf-template-bff" + cookieSuffix);
if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keyPath)
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keyPath));
builder.Services.AddSingleton<SqlTicketStore>();
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    // API/profile requests return 401 instead of redirecting to the identity provider.
    options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.Cookie.Name = "__Host-ypf-session" + cookieSuffix;
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = false;
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = 401; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = 403; return Task.CompletedTask; };
})
.AddOpenIdConnect(options =>
{
    options.Authority = authority;
    options.ClientId = oidc["ClientId"] ?? "ypf-template-bff";
    options.ClientSecret = oidc["ClientSecret"];
    if (string.IsNullOrWhiteSpace(options.ClientSecret)) throw new InvalidOperationException("Defina Oidc__ClientSecret.");
    options.ResponseType = "code";
    options.UsePkce = true;
    options.SaveTokens = true;
    options.MapInboundClaims = false;
    options.RequireHttpsMetadata = !local || authority.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    if (cookieSuffix.Length > 0)
    {
        options.CorrelationCookie.Name = ".AspNetCore.Correlation" + cookieSuffix + ".";
        options.NonceCookie.Name = ".AspNetCore.OpenIdConnect.Nonce" + cookieSuffix + ".";
    }
    options.CallbackPath = "/signin-oidc";
    options.SignedOutCallbackPath = "/signout-callback-oidc";
    options.Scope.Clear();
    options.Scope.Add("openid");
    options.Scope.Add("profile");
    options.Scope.Add("email");
    options.TokenValidationParameters = new TokenValidationParameters { NameClaimType = "name", RoleClaimType = "roles", ValidateIssuer = true };
    if (local && oidc["BackchannelBaseUrl"] is { Length: > 0 } internalUrl)
        options.BackchannelHttpHandler = new LocalBackchannelHandler(authority, internalUrl);
    // Local Keycloak access tokens and the server-side ticket have a 30-minute lifetime.
    options.UseTokenLifetime = true;
});
builder.Services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure<SqlTicketStore>((options, store) => options.SessionStore = store);
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "__Host-ypf-csrf" + cookieSuffix;
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});
builder.Services.AddControllers();
builder.Services.AddHttpClient("api", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"] ?? "http://api:8080/");
    client.Timeout = TimeSpan.FromSeconds(30);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, UseProxy = !local });
builder.Services.AddHealthChecks().AddCheck<CacheHealthCheck>("sql-cache");

var app = builder.Build();
app.UseExceptionHandler(error => error.Run(async context =>
{
    context.Response.StatusCode = 500;
    await context.Response.WriteAsJsonAsync(new { status = 500, message = "Error interno." });
}));
if (!local) app.UseHsts();
app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    context.TraceIdentifier = Guid.TryParse(context.Request.Headers["CorrelationId"].FirstOrDefault(), out var guid) ? guid.ToString() : Guid.NewGuid().ToString();
    context.Response.Headers["CorrelationId"] = context.TraceIdentifier;
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    // React Router SPA bootstrap and MUI require inline script/styles in this reference build.
    context.Response.Headers["Content-Security-Policy"] = $"default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self' data:; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; object-src 'none'; form-action 'self' {issuerOrigin}";
    using (LogContext.PushProperty("CorrelationId", context.TraceIdentifier)) await next();
});
app.UseSerilogRequestLogging();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapTemplateAuth();
app.MapControllers().RequireAuthorization();
app.MapFallback(async context =>
{
    if (context.Request.Path.StartsWithSegments("/bff") || context.Request.Path.StartsWithSegments("/.auth") || context.Request.Path.StartsWithSegments("/api"))
    { context.Response.StatusCode = 404; return; }
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.SendFileAsync(Path.Combine(app.Environment.WebRootPath, "index.html"));
});
app.Run();

internal sealed class CacheHealthCheck : IHealthCheck
{
    private readonly IDistributedCache cache;
    public CacheHealthCheck(IDistributedCache cache) => this.cache = cache;
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try { await cache.GetAsync("health-probe", cancellationToken); return HealthCheckResult.Healthy(); }
        catch { return HealthCheckResult.Unhealthy("SQL cache unavailable"); }
    }
}
