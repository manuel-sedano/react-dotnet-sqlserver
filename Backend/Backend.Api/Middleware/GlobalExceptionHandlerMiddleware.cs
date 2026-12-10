using System.Net;
using System.Text.Json;
using Backend.Api.Constants;
using Backend.Application.Common.Errors;
using Backend.Domain.Exceptions;
using Backend.Infrastructure.Constants;
using Backend.Infrastructure.Security;
using FluentValidation;
using Serilog.Context;

namespace Backend.Api.Middleware;

/// <summary>
/// Centralized exception handler middleware.
/// Catches every unhandled exception in the pipeline, maps it to the appropriate HTTP status
/// code, builds the standardized <see cref="ApiErrorResponse"/> ProblemDetails response, and
/// writes structured logs with correlation ID, user identity, and request context for
/// end-to-end tracing.
///
/// <para><b>Security event logging:</b></para>
/// <list type="bullet">
///   <item>401 Unauthorized  — logged as <c>Warning</c> (expected, non-critical).</item>
///   <item>403 Forbidden     — logged as <c>Warning</c> (authorization failure).</item>
///   <item>500+ Server Error — logged as <c>Error</c> with full exception detail.</item>
///   <item>4xx Client Error  — logged as <c>Warning</c> (caller mistake, not server fault).</item>
/// </list>
///
/// <para><b>Response safety:</b> sensitive exception detail (<c>Exception.ToString()</c>)
/// is included in the response only in the Development environment; production responses
/// contain only generic messages safe for external consumers.</para>
/// </summary>
public sealed class GlobalExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;
    private readonly IWebHostEnvironment _env;

    public GlobalExceptionHandlerMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlerMiddleware> logger,
        IWebHostEnvironment env)
    {
        _next   = next;
        _logger = logger;
        _env    = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var correlationId = context.Items[ApiConstants.ContextItems.CorrelationId]?.ToString()
                            ?? context.TraceIdentifier;

        // Resolve authenticated user identity — OID (sub) preferred, UPN as fallback.
        var userId = context.User?.FindFirst(AuthorizationConstants.Claims.Sub)?.Value
                  ?? context.User?.FindFirst(AuthorizationConstants.Claims.Upn)?.Value
                  ?? "anonymous";

        var userName = context.User?.FindFirst(AuthorizationConstants.Claims.Name)?.Value
                    ?? context.User?.FindFirst(AuthorizationConstants.Claims.Email)?.Value
                    ?? "anonymous";

        var (statusCode, problemType, title, messages) = MapException(exception, _env.IsDevelopment());

        // Push exception-scoped properties into Serilog LogContext so that ALL log entries
        // emitted from within this scope (including nested calls) carry these values.
        using (LogContext.PushProperty("ExceptionType", exception.GetType().Name))
        using (LogContext.PushProperty("UserId", userId))
        using (LogContext.PushProperty("UserName", userName))
        {
            LogException(exception, context, (int)statusCode, correlationId, userId);
        }

        // Build safe HTTP response — no stack traces in production.
        var detail = _env.IsDevelopment() ? exception.ToString() : null;

        var response = new ApiErrorResponse
        {
            Type          = problemType,
            Title         = title,
            Status        = (int)statusCode,
            Messages      = messages,
            Detail        = detail,
            Instance      = context.Request.Path,
            CorrelationId = correlationId,
            Timestamp     = DateTime.UtcNow
        };

        context.Response.StatusCode  = (int)statusCode;
        context.Response.ContentType = AuthorizationConstants.MediaTypes.ProblemJson;

        // Se serializa manualmente: WriteAsJsonAsync sobrescribe el ContentType
        // con "application/json; charset=utf-8" y se perdería application/problem+json (RFC 7807).
        var json = JsonSerializer.SerializeToUtf8Bytes(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy           = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition         = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });
        await context.Response.Body.WriteAsync(json);
    }

    // ─────────────────────────────────────────────────────────────────────────
    /// <summary>
    /// Chooses the appropriate log level based on HTTP status code and emits the
    /// structured log entry. Security-relevant events (401, 403) are logged as
    /// Warning rather than Error to reduce alert noise while retaining auditability.
    /// </summary>
    private void LogException(
        Exception exception,
        HttpContext context,
        int statusCode,
        string correlationId,
        string userId)
    {
        const string messageTemplate =
            "Unhandled exception | StatusCode: {StatusCode} | " +
            "Method: {Method} | Path: {Path} | " +
            "CorrelationId: {CorrelationId} | UserId: {UserId} | " +
            "TraceId: {TraceId} | ExceptionType: {ExceptionType} | " +
            "Message: {ExceptionMessage}";

        var args = new object[]
        {
            statusCode,
            context.Request.Method,
            context.Request.Path.Value ?? string.Empty,
            correlationId,
            userId,
            context.TraceIdentifier,
            exception.GetType().Name,
            exception.Message
        };

        // ── Security event routing ────────────────────────────────────────────
        if (statusCode == (int)HttpStatusCode.Unauthorized)
        {
            // 401 — unauthenticated access attempt; Warning level, no full stack trace needed.
            _logger.LogWarning(
                "Security event — Unauthorized access attempt | " +
                "Method: {Method} | Path: {Path} | " +
                "CorrelationId: {CorrelationId} | UserId: {UserId} | " +
                "TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path.Value,
                correlationId,
                userId,
                context.TraceIdentifier);

            return;
        }

        if (statusCode == (int)HttpStatusCode.Forbidden)
        {
            // 403 — authenticated but not authorized; Warning level.
            _logger.LogWarning(
                "Security event — Forbidden access | " +
                "Method: {Method} | Path: {Path} | " +
                "CorrelationId: {CorrelationId} | UserId: {UserId} | " +
                "TraceId: {TraceId} | ExceptionMessage: {ExceptionMessage}",
                context.Request.Method,
                context.Request.Path.Value,
                correlationId,
                userId,
                context.TraceIdentifier,
                exception.Message);

            return;
        }

        // ── 4xx client errors ────────────────────────────────────────────────
        if (statusCode >= 400 && statusCode < 500)
        {
            // Client-side errors (validation, not found, conflict, etc.): Warning level.
            // Include exception for context but these are expected flows, not server faults.
            _logger.LogWarning(
                exception,
                messageTemplate,
                args);

            return;
        }

        // ── 5xx server errors ────────────────────────────────────────────────
        // Full Error level with complete exception for investigation.
        _logger.LogError(
            exception,
            messageTemplate,
            args);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Exception → (statusCode, problemType, title, messages)
    // ─────────────────────────────────────────────────────────────────────────
    private static (
        HttpStatusCode statusCode,
        string problemType,
        string title,
        IReadOnlyList<ApiErrorMessage> messages)
        MapException(Exception exception, bool isDevelopment) => exception switch
    {
        // FluentValidation → 400
        ValidationException validationEx =>
        (
            HttpStatusCode.BadRequest,
            ProblemDetailsTypes.Validation,
            "Error de validación",
            validationEx.Errors
                .Select(e => new ApiErrorMessage
                {
                    Code     = int.TryParse(e.ErrorCode, out var c) ? c : 0,
                    Message  = e.ErrorMessage,
                    Field    = ToCamelCase(e.PropertyName),
                    Severity = "error"
                })
                .ToList()
        ),

        // Entity not found → 404
        EntityNotFoundException notFoundEx =>
        (
            HttpStatusCode.NotFound,
            ProblemDetailsTypes.NotFound,
            "Recurso no encontrado",
            new[]
            {
                new ApiErrorMessage
                {
                    Code     = notFoundEx.ErrorCode,
                    Message  = notFoundEx.Message,
                    Severity = "error"
                }
            }
        ),

        // Business rule / constraint violation → 409 Conflict
        BusinessRuleException businessEx =>
        (
            HttpStatusCode.Conflict,
            ProblemDetailsTypes.Conflict,
            "Violación de regla de negocio",
            new[]
            {
                new ApiErrorMessage
                {
                    Code     = businessEx.ErrorCode,
                    Message  = businessEx.Message,
                    Field    = businessEx.FieldName,
                    Severity = "error"
                }
            }
        ),

        // Generic domain exception → 422 Unprocessable Entity
        DomainException domainEx =>
        (
            HttpStatusCode.UnprocessableEntity,
            ProblemDetailsTypes.UnprocessableEntity,
            "Error de dominio",
            new[]
            {
                new ApiErrorMessage
                {
                    Code     = domainEx.ErrorCode,
                    Message  = domainEx.Message,
                    Severity = "error"
                }
            }
        ),

        // Unauthorized access → 403 Forbidden
        UnauthorizedAccessException =>
        (
            HttpStatusCode.Forbidden,
            ProblemDetailsTypes.Forbidden,
            "Acceso denegado",
            new[]
            {
                new ApiErrorMessage
                {
                    Code     = 0,
                    Message  = ErrorMessages.General.Forbidden,
                    Severity = "error"
                }
            }
        ),

        // Argument errors → 400
        ArgumentException argEx =>
        (
            HttpStatusCode.BadRequest,
            ProblemDetailsTypes.Validation,
            "Argumento inválido",
            new[]
            {
                new ApiErrorMessage
                {
                    Code     = 0,
                    Message  = argEx.Message,
                    Severity = "error"
                }
            }
        ),

        // All other exceptions → 500 Internal Server Error
        _ =>
        (
            HttpStatusCode.InternalServerError,
            ProblemDetailsTypes.ServerError,
            "Error interno del servidor",
            new[]
            {
                new ApiErrorMessage
                {
                    Code     = 0,
                    Message  = ErrorMessages.General.InternalError,
                    Severity = "error"
                }
            }
        )
    };

    private static string ToCamelCase(string value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        return char.ToLowerInvariant(value[0]) + value[1..];
    }
}
