using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace web.bff.Server.Controllers;

/// <summary>Authenticated JSON proxy for versioned business API routes, never arbitrary hosts.</summary>
[ApiController]
[Authorize]
[Route("bff/api/{**path}")]
public sealed partial class ApiProxyController(IHttpClientFactory clients, IAntiforgery antiforgery, IConfiguration configuration) : ControllerBase
{
    // Reject encoded delimiters, dot segments and non-business paths. Extend deliberately for new route formats.
    [GeneratedRegex(@"\Av[1-9][0-9]*/[A-Za-z0-9_-]+(?:/[A-Za-z0-9_-]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex AllowedPath();

    [AcceptVerbs("GET", "HEAD", "POST", "PUT", "PATCH", "DELETE")]
    [RequestSizeLimit(1_048_576)]
    public async Task Forward([FromRoute] string? path, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var correlationId = HttpContext.TraceIdentifier;
        Response.Headers["CorrelationId"] = correlationId;
        if (path is null || path.Length > 2048 || !AllowedPath().IsMatch(path))
        {
            Response.StatusCode = 404;
            return;
        }

        if (Request.ContentLength > 1_048_576) { Response.StatusCode = 413; return; }

        var safeMethod = HttpMethods.IsGet(Request.Method) || HttpMethods.IsHead(Request.Method);
        if (!safeMethod && !await antiforgery.IsRequestValidAsync(HttpContext))
        {
            Response.StatusCode = 400;
            await Response.WriteAsJsonAsync(new { status = 400, title = "Token CSRF inválido." }, cancellationToken);
            return;
        }

        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) { Response.StatusCode = 401; return; }

        using var client = clients.CreateClient("api");
        using var request = new HttpRequestMessage(new HttpMethod(Request.Method), $"api/{path}{Request.QueryString}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("CorrelationId", correlationId);
        request.Headers.Add("ApplicationId", configuration["Api:ApplicationId"] ?? "ypf-template-bff");
        if (HttpContext.Features.Get<IHttpRequestBodyDetectionFeature>()?.CanHaveBody == true)
        {
            if (safeMethod || !Request.HasJsonContentType()) { Response.StatusCode = 415; return; }
            request.Content = new StreamContent(Request.Body);
            request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(Request.ContentType ?? "application/json");
        }

        try
        {
            using var result = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            Response.StatusCode = (int)result.StatusCode;
            // Never forward Set-Cookie, arbitrary headers or redirects to another host.
            if (result.StatusCode == System.Net.HttpStatusCode.Created && result.Headers.Location is { } location
                && client.BaseAddress is { } baseAddress
                && Uri.TryCreate(baseAddress, location, out var target)
                && target.GetLeftPart(UriPartial.Authority) == baseAddress.GetLeftPart(UriPartial.Authority)
                && target.AbsolutePath.StartsWith("/api/", StringComparison.Ordinal)
                && AllowedPath().IsMatch(target.AbsolutePath[5..]))
            {
                Response.Headers.Location = "/bff" + target.PathAndQuery;
            }
            if (HttpMethods.IsHead(Request.Method) || result.StatusCode == System.Net.HttpStatusCode.NoContent) return;
            var contentType = result.Content.Headers.ContentType;
            if (contentType is null) return;
            if (!IsJson(contentType.MediaType))
            {
                // This template's business API exposes JSON, not executable HTML or file downloads.
                Response.StatusCode = 502;
                return;
            }
            Response.ContentType = contentType.ToString();
            await result.Content.CopyToAsync(Response.Body, cancellationToken);
        }
        catch (HttpRequestException) when (!Response.HasStarted)
        {
            Response.StatusCode = 502;
            await Response.WriteAsJsonAsync(new { status = 502, title = "API no disponible." }, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && !Response.HasStarted)
        {
            Response.StatusCode = 504;
        }
    }

    private static bool IsJson(string? mediaType) => mediaType is not null &&
        (mediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase) ||
         (mediaType.StartsWith("application/", StringComparison.OrdinalIgnoreCase) &&
          mediaType.EndsWith("+json", StringComparison.OrdinalIgnoreCase)));
}
