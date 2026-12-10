using System.Net;
using System.Text.Json;
using Backend.Api.Middleware;
using Backend.Application.Common.Errors;
using Backend.Domain.Exceptions;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace Backend.UnitTests.Middleware;

public sealed class GlobalExceptionHandlerMiddlewareTests
{
    private readonly Mock<ILogger<GlobalExceptionHandlerMiddleware>> _loggerMock = new();
    private readonly Mock<IWebHostEnvironment> _envMock = new();

    public GlobalExceptionHandlerMiddlewareTests()
    {
        // Default: production-like environment (no stack traces in Detail)
        _envMock.Setup(e => e.EnvironmentName).Returns("Production");
    }

    private GlobalExceptionHandlerMiddleware CreateMiddleware(RequestDelegate next) =>
        new(next, _loggerMock.Object, _envMock.Object);

    private static DefaultHttpContext CreateHttpContext()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.TraceIdentifier = "test-trace-id";
        return context;
    }

    private static async Task<ApiErrorResponse> ReadResponseBody(HttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(context.Response.Body);
        var json = await reader.ReadToEndAsync();
        return JsonSerializer.Deserialize<ApiErrorResponse>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        })!;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Happy path
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task InvokeAsync_WhenNoException_CallsNextAndDoesNotIntercept()
    {
        var nextCalled = false;
        RequestDelegate next = _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context);

        nextCalled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(200);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 404 – Entity not found
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task InvokeAsync_WhenUserNotFoundException_Returns404WithCorrectShape()
    {
        RequestDelegate next = _ => throw new UserNotFoundException("abc-123");

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
        context.Response.ContentType.Should().Contain("application/problem+json");

        var body = await ReadResponseBody(context);
        body.Status.Should().Be(404);
        body.Title.Should().Be("Recurso no encontrado");
        body.Messages.Should().NotBeEmpty();
        body.Messages[0].Severity.Should().Be("error");
        body.CorrelationId.Should().Be("test-trace-id");
        body.Timestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task InvokeAsync_WhenEntityNotFoundException_Returns404()
    {
        RequestDelegate next = _ => throw new EntityNotFoundException("Tarea", 42);

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);

        var body = await ReadResponseBody(context);
        body.Status.Should().Be(404);
        body.Messages.Should().ContainSingle();
        body.Messages[0].Message.Should().Contain("Tarea");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 409 – Business rule / conflict
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task InvokeAsync_WhenUserAlreadyExistsException_Returns409WithCorrectShape()
    {
        RequestDelegate next = _ => throw new UserAlreadyExistsException("test@example.com");

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be((int)HttpStatusCode.Conflict);

        var body = await ReadResponseBody(context);
        body.Status.Should().Be(409);
        body.Title.Should().Be("Violación de regla de negocio");
        body.Messages.Should().ContainSingle();
        body.Messages[0].Field.Should().Be("email");
        body.Messages[0].Severity.Should().Be("error");
    }

    [Fact]
    public async Task InvokeAsync_WhenBusinessRuleException_Returns409()
    {
        RequestDelegate next = _ => throw new BusinessRuleException(
            ErrorCatalog.GetMessage(50310),
            50310,
            "tareaId");

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be((int)HttpStatusCode.Conflict);

        var body = await ReadResponseBody(context);
        body.Status.Should().Be(409);
        body.Messages.Should().ContainSingle();
        body.Messages[0].Code.Should().Be(50310);
        body.Messages[0].Field.Should().Be("tareaId");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 422 – Generic domain exception
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task InvokeAsync_WhenInvalidUserDataException_Returns422()
    {
        RequestDelegate next = _ => throw new InvalidUserDataException("bad data");

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be((int)HttpStatusCode.UnprocessableEntity);

        var body = await ReadResponseBody(context);
        body.Status.Should().Be(422);
        body.Title.Should().Be("Error de dominio");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 400 – Validation / argument errors
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task InvokeAsync_WhenValidationException_Returns400WithPerFieldErrors()
    {
        var failures = new List<ValidationFailure>
        {
            new("Email",     "El campo Email es obligatorio.")     { ErrorCode = "NOT_EMPTY" },
            new("FirstName", "El campo Nombre es obligatorio.")    { ErrorCode = "NOT_EMPTY" }
        };
        RequestDelegate next = _ => throw new ValidationException(failures);

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);

        var body = await ReadResponseBody(context);
        body.Status.Should().Be(400);
        body.Title.Should().Be("Error de validación");
        body.Messages.Should().HaveCount(2);
        body.Messages.Should().Contain(m => m.Field == "email");
        body.Messages.Should().Contain(m => m.Field == "firstName");
    }

    [Fact]
    public async Task InvokeAsync_WhenArgumentException_Returns400()
    {
        RequestDelegate next = _ => throw new ArgumentException("Invalid value");

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);

        var body = await ReadResponseBody(context);
        body.Status.Should().Be(400);
        body.Messages.Should().ContainSingle();
        body.Messages[0].Message.Should().Contain("Invalid value");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 403 – Forbidden
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task InvokeAsync_WhenUnauthorizedAccessException_Returns403()
    {
        RequestDelegate next = _ => throw new UnauthorizedAccessException();

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be((int)HttpStatusCode.Forbidden);

        var body = await ReadResponseBody(context);
        body.Status.Should().Be(403);
        body.Title.Should().Be("Acceso denegado");
        body.Messages.Should().ContainSingle();
        body.Messages[0].Message.Should().Be(ErrorMessages.General.Forbidden);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 500 – Unhandled exceptions
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task InvokeAsync_WhenUnhandledException_Returns500()
    {
        RequestDelegate next = _ => throw new InvalidOperationException("Something went wrong");

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);

        var body = await ReadResponseBody(context);
        body.Status.Should().Be(500);
        body.Title.Should().Be("Error interno del servidor");
        body.Messages.Should().ContainSingle();
        body.Messages[0].Message.Should().Be(ErrorMessages.General.InternalError);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Security: no stack trace leakage in production
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task InvokeAsync_InProduction_ResponseBodyNeverContainsStackTrace()
    {
        // _envMock defaults to "Production" — Detail will be null
        RequestDelegate next = _ => throw new InvalidOperationException("internal detail");

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(context.Response.Body);
        var json = await reader.ReadToEndAsync();

        json.Should().NotContain("StackTrace");
        json.Should().NotContain("internal detail");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // CorrelationId propagation
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task InvokeAsync_CorrelationIdFromContextItems_IsUsedInResponse()
    {
        RequestDelegate next = _ => throw new UserNotFoundException(Guid.NewGuid());

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();
        context.Items["CorrelationId"] = "custom-correlation-id";

        await middleware.InvokeAsync(context);

        var body = await ReadResponseBody(context);
        body.CorrelationId.Should().Be("custom-correlation-id");
    }

    [Fact]
    public async Task InvokeAsync_WhenNoCorrelationIdItem_FallsBackToTraceIdentifier()
    {
        RequestDelegate next = _ => throw new UserNotFoundException(Guid.NewGuid());

        var middleware = CreateMiddleware(next);
        var context = CreateHttpContext();
        // No CorrelationId in Items — should fall back to TraceIdentifier

        await middleware.InvokeAsync(context);

        var body = await ReadResponseBody(context);
        body.CorrelationId.Should().Be("test-trace-id");
    }
}
