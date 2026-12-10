using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using web.bff.Server.Controllers;
using Xunit;

namespace web.bff.Server.Tests.Controllers;

public sealed class ApiProxyControllerTaskRoutesTests
{
    [Fact]
    public void subtask_3_1_TC01_TaskGatewayRouteContract_UsesSpaApiRouteAndStrictMethods()
    {
        var controllerType = typeof(ApiProxyController);
        var route = controllerType.GetCustomAttributes(typeof(RouteAttribute), false).Cast<RouteAttribute>().Single();
        var action = controllerType.GetMethod(nameof(ApiProxyController.Forward))!;
        var verbs = action.GetCustomAttributes(typeof(AcceptVerbsAttribute), false).Cast<AcceptVerbsAttribute>().Single();

        Assert.Equal("api/{**path}", route.Template);
        Assert.Equal(new[] { "GET", "HEAD", "POST", "PUT", "PATCH", "DELETE" }, verbs.HttpMethods);

        var allowlist = controllerType.GetMethod("AllowedPath", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var regex = (System.Text.RegularExpressions.Regex)allowlist.Invoke(null, null)!;
        Assert.True(regex.IsMatch("v1/tasks"));
        Assert.False(regex.IsMatch("tasks"));
        Assert.False(regex.IsMatch("v1/tasks/../health"));
        Assert.False(regex.IsMatch("v1/tasks%2fother"));
    }

    [Fact]
    public async Task subtask_3_1_TC02_ReadTaskRequest_ForwardsQueryServerTokenAndHeaders()
    {
        CapturedRequest? captured = null;
        var sut = CreateController((request, _) =>
        {
            captured = request;
            return JsonResponse(HttpStatusCode.OK, "{\"data\":[{\"id\":2}]}");
        });
        var context = SetRequest(sut, "GET", "/api/v1/tasks", "?page=2&limit=25");

        await sut.Forward("v1/tasks", CancellationToken.None);

        Assert.NotNull(captured);
        Assert.Equal(HttpMethod.Get, captured!.Method);
        Assert.Equal("api/v1/tasks?page=2&limit=25", captured.RelativeUri);
        Assert.Equal("Bearer server-token", captured.Authorization);
        Assert.Equal("trace-123", captured.CorrelationId);
        Assert.Equal("tasks-spa", captured.ApplicationId);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal("application/json; charset=utf-8", context.Response.ContentType);
        Assert.Equal("{\"data\":[{\"id\":2}]}", await ResponseText(context));
    }

    [Theory]
    [InlineData("POST", "/api/v1/tasks", "{\"title\":\"new\"}", 201)]
    [InlineData("PUT", "/api/v1/tasks/7", "{\"title\":\"renamed\"}", 204)]
    [InlineData("PATCH", "/api/v1/tasks/7", "{\"completed\":true}", 204)]
    [InlineData("DELETE", "/api/v1/tasks/7", null, 204)]
    public async Task subtask_3_1_TC03_TaskMutation_ForwardsMethodAndJsonWithoutBrowserCredentials(string method, string url, string? body, int responseStatus)
    {
        CapturedRequest? captured = null;
        var sut = CreateController((request, _) =>
        {
            captured = request;
            return responseStatus == 201
                ? JsonResponse(HttpStatusCode.Created, "{\"id\":7}")
                : new HttpResponseMessage(HttpStatusCode.NoContent);
        }, csrfValid: true);
        var context = SetRequest(sut, method, url, body: body, contentType: body is null ? null : "application/json");
        context.Request.Headers.Authorization = "Bearer browser-token";
        context.Request.Headers.Cookie = "session=browser-cookie";

        await sut.Forward(url[5..], CancellationToken.None);

        Assert.NotNull(captured);
        Assert.Equal(method, captured!.Method.Method);
        Assert.Equal(body, captured.Body);
        Assert.Equal(body is null ? null : "application/json", captured.ContentType);
        Assert.Equal("Bearer server-token", captured.Authorization);
        Assert.Null(captured.Cookie);
        Assert.Equal(responseStatus, context.Response.StatusCode);
    }

    [Fact]
    public async Task subtask_3_1_TC04_CreatedTask_RewritesInternalLocationToSpaApiLocation()
    {
        var sut = CreateController((_, _) =>
        {
            var response = JsonResponse(HttpStatusCode.Created, "{\"id\":7}");
            response.Headers.Location = new Uri("/api/v1/tasks/7", UriKind.Relative);
            return response;
        }, csrfValid: true);
        var context = SetRequest(sut, "POST", "/api/v1/tasks", body: "{\"title\":\"new\"}", contentType: "application/json");

        await sut.Forward("v1/tasks", CancellationToken.None);

        Assert.Equal(StatusCodes.Status201Created, context.Response.StatusCode);
        Assert.Equal("/api/v1/tasks/7", context.Response.Headers.Location.ToString());
        Assert.Equal("{\"id\":7}", await ResponseText(context));
    }

    [Theory]
    [InlineData(400, "{\"title\":\"Validation failed\"}")]
    [InlineData(404, "{\"title\":\"Not found\"}")]
    [InlineData(403, "{\"title\":\"Forbidden\"}")]
    public async Task subtask_3_1_TC05_ProblemDetails_PreservesStatusContentTypeAndBody(int status, string body)
    {
        var sut = CreateController((_, _) => JsonResponse((HttpStatusCode)status, body, "application/problem+json"));
        var context = SetRequest(sut, "GET", "/api/v1/tasks");

        await sut.Forward("v1/tasks", CancellationToken.None);

        Assert.Equal(status, context.Response.StatusCode);
        Assert.Equal("application/problem+json; charset=utf-8", context.Response.ContentType);
        Assert.Equal(body, await ResponseText(context));
    }

    [Fact]
    public async Task subtask_3_1_TC06_InvalidMutationAndProxyBoundary_AreRejectedBeforeCore()
    {
        var calls = 0;
        var invalidCsrf = CreateController((_, _) => { calls++; return JsonResponse(HttpStatusCode.OK, "{}"); }, csrfValid: false);
        var csrfContext = SetRequest(invalidCsrf, "POST", "/api/v1/tasks", body: "{\"title\":\"x\"}", contentType: "application/json");
        await invalidCsrf.Forward("v1/tasks", CancellationToken.None);
        Assert.Equal(StatusCodes.Status400BadRequest, csrfContext.Response.StatusCode);
        Assert.Equal(0, calls);

        foreach (var path in new[] { "tasks", "v1/tasks/../health", "v1/tasks%2fother" })
        {
            var sut = CreateController((_, _) => { calls++; return JsonResponse(HttpStatusCode.OK, "{}"); });
            var context = SetRequest(sut, "GET", "/api/" + path);
            await sut.Forward(path, CancellationToken.None);
            Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        }

        var nonJson = CreateController((_, _) => { calls++; return JsonResponse(HttpStatusCode.OK, "{}"); }, csrfValid: true);
        var nonJsonContext = SetRequest(nonJson, "PATCH", "/api/v1/tasks/7", body: "title=x", contentType: "text/plain");
        await nonJson.Forward("v1/tasks/7", CancellationToken.None);
        Assert.Equal(StatusCodes.Status415UnsupportedMediaType, nonJsonContext.Response.StatusCode);
        Assert.Equal(0, calls);
    }

    private static ApiProxyController CreateController(Func<CapturedRequest, CancellationToken, HttpResponseMessage> response, bool csrfValid = true)
    {
        var antiforgery = new Mock<IAntiforgery>();
        antiforgery.Setup(x => x.IsRequestValidAsync(It.IsAny<HttpContext>())).ReturnsAsync(csrfValid);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Api:ApplicationId"] = "tasks-spa" }).Build();
        return new ApiProxyController(new TestHttpClientFactory(response), antiforgery.Object, configuration);
    }

    private static DefaultHttpContext SetRequest(ApiProxyController controller, string method, string path, string query = "", string? body = null, string? contentType = null)
    {
        var context = new DefaultHttpContext();
        context.TraceIdentifier = "trace-123";
        context.Request.Method = method;
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(query);
        context.Request.Body = new MemoryStream(body is null ? [] : Encoding.UTF8.GetBytes(body));
        context.Request.ContentLength = body is null ? 0 : Encoding.UTF8.GetByteCount(body);
        context.Request.ContentType = contentType;
        if (body is not null) context.Features.Set<IHttpRequestBodyDetectionFeature>(new BodyDetectionFeature());
        context.Response.Body = new MemoryStream();
        var auth = new Mock<IAuthenticationService>();
        var properties = new AuthenticationProperties();
        properties.StoreTokens([new AuthenticationToken { Name = "access_token", Value = "server-token" }]);
        auth.Setup(x => x.AuthenticateAsync(It.IsAny<HttpContext>(), It.IsAny<string?>())).ReturnsAsync(
            AuthenticateResult.Success(new AuthenticationTicket(new System.Security.Claims.ClaimsPrincipal(), properties, "test")));
        context.RequestServices = new ServiceCollection().AddSingleton(auth.Object).BuildServiceProvider();
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        return context;
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode status, string body, string contentType = "application/json") => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, contentType)
    };

    private static async Task<string> ResponseText(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body, leaveOpen: true);
        return await reader.ReadToEndAsync();
    }

    private sealed class BodyDetectionFeature : IHttpRequestBodyDetectionFeature { public bool CanHaveBody => true; }

    private sealed class TestHttpClientFactory(Func<CapturedRequest, CancellationToken, HttpResponseMessage> response) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new RecordingHandler(response)) { BaseAddress = new Uri("http://core.internal/") };
    }

    private sealed class RecordingHandler(Func<CapturedRequest, CancellationToken, HttpResponseMessage> response) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var captured = new CapturedRequest(request.Method, request.RequestUri!.PathAndQuery.TrimStart('/'), request.Headers.Authorization?.ToString(), request.Headers.TryGetValues("CorrelationId", out var correlation) ? correlation.Single() : null, request.Headers.TryGetValues("ApplicationId", out var application) ? application.Single() : null, request.Headers.TryGetValues("Cookie", out var cookie) ? cookie.Single() : null, request.Content?.Headers.ContentType?.MediaType, request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken));
            return response(captured, cancellationToken);
        }
    }

    private sealed record CapturedRequest(HttpMethod Method, string RelativeUri, string? Authorization, string? CorrelationId, string? ApplicationId, string? Cookie, string? ContentType, string? Body);
}
