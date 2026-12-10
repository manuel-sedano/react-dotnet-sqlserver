using Asp.Versioning;
using Backend.Api.Extensions;
using Backend.Api.Middleware;
using Backend.Application.Extensions;
using Backend.Infrastructure.Constants;
using Backend.Infrastructure.Extensions;
using Backend.Infrastructure.Security;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ── Logging ──────────────────────────────────────────────────────────────────
// Must be the first call so that all subsequent startup logs go through Serilog.
builder.AddStructuredLogging();

// ── Services ─────────────────────────────────────────────────────────────────
if (!builder.Environment.IsDevelopment() &&
    (!builder.Configuration.GetValue<bool>("OpenId:RequireHttpsMetadata") ||
     !(builder.Configuration["OpenId:Authority"]?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ?? false)))
    throw new InvalidOperationException("OIDC requiere HTTPS fuera de desarrollo.");
builder.Services.AddAuthenticationWithOpenId(builder.Configuration);
builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddODataConfiguration();

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
})
.AddMvc()
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddSwaggerWithOAuth(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();


// Serilog request logging — positioned after CorrelationIdMiddleware so that
// CorrelationId is already in LogContext when the summary line is emitted.
// EnrichDiagnosticContext runs at response-completion time (after UseAuthentication),
// so User identity is fully resolved here.
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";

    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        var userId = httpContext.User?.FindFirst(AuthorizationConstants.Claims.Sub)?.Value
                  ?? httpContext.User?.FindFirst(AuthorizationConstants.Claims.Upn)?.Value
                  ?? "anonymous";

        diagnosticContext.Set("UserId", userId);
        diagnosticContext.Set("UserName", httpContext.User?.FindFirst(AuthorizationConstants.Claims.Name)?.Value ?? "anonymous");
        diagnosticContext.Set("ClientIp", httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");
        diagnosticContext.Set("UserAgent", httpContext.Request.Headers["User-Agent"].FirstOrDefault() ?? "unknown");
    };
});

app.UseMiddleware<RequestLoggingMiddleware>();

if (app.Environment.IsProduction())
{
    app.UseHsts();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Backend API v1");
        c.RoutePrefix = "swagger";
    });


    app.MapGet("/", () =>
        Results.Redirect("/swagger/index.html"));



}

app.UseMiddleware<SecurityHeadersMiddleware>();

if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

// Response wrapping middleware — standardizes all successful API responses
Backend.Api.Extensions.IApplicationBuilderExtensions.UseResponseWrapping(app);

app.MapControllers();
app.MapGet("/health", async (Backend.Application.Common.Interfaces.IDatabaseHealthService health) =>
{
    var (healthy, _) = await health.CheckDatabaseHealthAsync();
    return healthy ? Results.Ok(new { status = "ok" }) : Results.StatusCode(503);
}).AllowAnonymous();

await app.RunAsync();

public partial class Program { }
