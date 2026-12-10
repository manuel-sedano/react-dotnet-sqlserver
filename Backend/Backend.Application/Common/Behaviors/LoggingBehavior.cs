using System.Diagnostics;
using Backend.Application.Common.Interfaces.Security;
using Backend.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Common.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const string AnonymousUser = "anonymous";

    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;
    private readonly ICurrentUserService? _currentUserService;

    public LoggingBehavior(
        ILogger<LoggingBehavior<TRequest, TResponse>> logger,
        ICurrentUserService? currentUserService = null)
    {
        _logger = logger;
        _currentUserService = currentUserService;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var stopwatch = Stopwatch.StartNew();

        _logger.LogDebug(
            "Executing {RequestName} | User: {User}",
            requestName,
            _currentUserService?.GetClaimValue("sub") ?? AnonymousUser);

        TResponse response;
        try
        {
            response = await next();
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "Request {RequestName} failed after {ElapsedMs}ms | User: {User}",
                requestName,
                stopwatch.ElapsedMilliseconds,
                _currentUserService?.GetClaimValue("sub") ?? AnonymousUser);
            throw;
        }

        stopwatch.Stop();

        var isFailure = response is IResult r && r.IsFailure;

        if (isFailure)
        {
            _logger.LogWarning(
                "Request {RequestName} completed with failure in {ElapsedMs}ms | User: {User}",
                requestName,
                stopwatch.ElapsedMilliseconds,
                _currentUserService?.GetClaimValue("sub") ?? AnonymousUser);
        }
        else
        {
            _logger.LogInformation(
                "Request {RequestName} completed successfully in {ElapsedMs}ms | User: {User}",
                requestName,
                stopwatch.ElapsedMilliseconds,
                _currentUserService?.GetClaimValue("sub") ?? AnonymousUser);
        }

        return response;
    }
}
