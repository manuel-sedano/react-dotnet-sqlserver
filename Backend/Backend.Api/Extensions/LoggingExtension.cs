using Serilog;
using Serilog.Events;

namespace Backend.Api.Extensions;

/// <summary>
/// Configures Serilog as the application's structured logging provider.
/// Minimum levels and namespace overrides are driven exclusively by
/// appsettings.json / appsettings.{Environment}.json via ReadFrom.Configuration(),
/// keeping this file free of hard-coded level settings.
/// </summary>
public static class LoggingExtension
{
    // ── Output templates ─────────────────────────────────────────────────────
    // Properties pushed by CorrelationIdMiddleware (CorrelationId, RequestPath,
    // RequestMethod) and RequestLoggingMiddleware (UserId) are available here
    // because Serilog reads them from the ambient LogContext.

    private const string ConsoleOutputTemplate =
        "[{Timestamp:HH:mm:ss} {Level:u3}] " +
        "[{CorrelationId}] [{UserId}] " +
        "{RequestMethod} {RequestPath} | " +
        "{Message:lj}{NewLine}{Exception}";

    private const string FileOutputTemplate =
        "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {Level:u3}] " +
        "[CorrelationId:{CorrelationId}] [UserId:{UserId}] " +
        "[MachineName:{MachineName}] [ThreadId:{ThreadId}] " +
        "[{RequestMethod} {RequestPath}] " +
        "{Message:lj}{NewLine}{Exception}";

    /// <summary>Rolling-daily log files kept for 30 days. Path is relative to the working directory.</summary>
    private const string LogFilePath = "logs/backend-.log";

    /// <summary>
    /// Configuration key in appsettings.json that, when present and non-empty,
    /// enables the Seq sink. Example: <c>"Seq": { "ServerUrl": "http://localhost:5341" }</c>.
    /// </summary>
    private const string SeqServerUrlKey = "Seq:ServerUrl";

    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Registers Serilog as the logging provider for <paramref name="builder"/>.
    /// Sinks: Console (all environments), File (rolling daily), Seq (optional).
    /// Enrichers: LogContext, MachineName, ThreadId.
    /// Level overrides: read from <c>appsettings.json</c>.
    /// </summary>
    public static WebApplicationBuilder AddStructuredLogging(this WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((context, configuration) =>
        {
            var cfg = context.Configuration;

            configuration
                // Minimum levels and per-namespace overrides come from appsettings.json.
                // Do NOT set MinimumLevel in code to avoid silent conflicts with configuration.
                .ReadFrom.Configuration(cfg)
                // Enrichers that are always active
                .Enrich.FromLogContext()        // picks up CorrelationId, UserId, etc. pushed by middleware
                .Enrich.WithMachineName()
                .Enrich.WithThreadId();

            // ── Console sink ─────────────────────────────────────────────────
            // Active in all environments so that container/cloud log collectors
            // (App Insights, Azure Monitor, etc.) can capture structured output.
            configuration.WriteTo.Console(outputTemplate: ConsoleOutputTemplate);

            // ── File sink (rolling daily) ────────────────────────────────────
            // Useful as a local fallback and for on-premise deployments.
            configuration.WriteTo.File(
                path: LogFilePath,
                rollingInterval: RollingInterval.Day,
                outputTemplate: FileOutputTemplate,
                retainedFileCountLimit: 30,
                shared: true);

            // ── Seq sink (optional) ──────────────────────────────────────────
            // Only activated when Seq:ServerUrl is configured. The system remains
            // fully functional without Seq (fallback: Console + File).
            var seqServerUrl = cfg[SeqServerUrlKey];
            if (!string.IsNullOrWhiteSpace(seqServerUrl))
            {
                configuration.WriteTo.Seq(
                    serverUrl: seqServerUrl,
                    restrictedToMinimumLevel: LogEventLevel.Debug);
            }
        });

        return builder;
    }
}
