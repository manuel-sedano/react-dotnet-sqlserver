using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Encodings.Web;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.UnitTests.Tasks;

/// <summary>
/// Host-level contract tests for the security boundary of the Task API.  The tests
/// deliberately discover Task endpoints from routing so all Task operations added by
/// the feature are held to the same boundary.
/// </summary>
public sealed class TaskApiSecurityTests_subtask_3_2
{
    private const string ConfiguredOrigin = "https://tasks.example.test";
    private const string UnconfiguredOrigin = "https://untrusted.example.test";

    [Fact(DisplayName = "TASK-SEC-01 Default/deployed task route is protected")]
    public async Task TASK_SEC_01_DefaultDeployedTaskRoutesChallengeAnonymousAndInvalidBearerRequests()
    {
        using var factory = new TaskApiFactory("Production", useTestAuthentication: false);
        using var client = factory.CreateSecureClient();
        var operations = TaskOperations(factory);

        foreach (var operation in operations)
        {
            using var anonymousResponse = await client.SendAsync(operation.CreateRequest());
            anonymousResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
                $"anonymous callers must be challenged before Task operation {operation.Method} reaches its handler");

            using var invalidTokenRequest = operation.CreateRequest();
            invalidTokenRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-valid-jwt");
            using var invalidTokenResponse = await client.SendAsync(invalidTokenRequest);
            invalidTokenResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
                $"an invalid bearer credential must not expose a result from Task operation {operation.Method}");
        }
    }

    [Fact(DisplayName = "TASK-SEC-02 Valid bearer identity and task-operation policies are enforced")]
    public async Task TASK_SEC_02_TaskOperationsEnforceReadWriteAndForbiddenPolicies()
    {
        using var factory = new TaskApiFactory("Testing", useTestAuthentication: true);
        using var client = factory.CreateSecureClient();
        var operations = TaskOperations(factory);
        var reads = operations.Where(operation => operation.Method == HttpMethod.Get).ToArray();
        var mutations = operations.Where(operation => operation.Method != HttpMethod.Get).ToArray();

        reads.Should().NotBeEmpty("the Task API must expose protected read operations");
        mutations.Should().NotBeEmpty("the Task API must expose protected mutation operations");

        foreach (var read in reads)
        {
            using var readResponse = await client.SendAsync(read.CreateRequest("api.read"));
            readResponse.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized);
            readResponse.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
        }

        foreach (var mutation in mutations)
        {
            using var readRoleResponse = await client.SendAsync(mutation.CreateRequest("api.read"));
            readRoleResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden,
                $"a read-only identity must not mutate tasks via {mutation.Method}");

            using var noRoleResponse = await client.SendAsync(mutation.CreateRequest());
            noRoleResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden,
                $"an authenticated identity without a configured task role must be forbidden for {mutation.Method}");

            using var writeRoleResponse = await client.SendAsync(mutation.CreateRequest("api.write"));
            writeRoleResponse.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized);
            writeRoleResponse.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
        }
    }

    [Fact(DisplayName = "TASK-SEC-03 Configured frontend origin receives CORS approval")]
    public async Task TASK_SEC_03_ConfiguredOriginReceivesTaskCorsPreflightAndRequestApproval()
    {
        using var factory = new TaskApiFactory("Testing", useTestAuthentication: true);
        using var client = factory.CreateSecureClient();
        var taskRoute = TaskOperations(factory).First().Route;

        using var preflight = new HttpRequestMessage(HttpMethod.Options, taskRoute);
        preflight.Headers.Add("Origin", ConfiguredOrigin);
        preflight.Headers.Add("Access-Control-Request-Method", "GET");
        preflight.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        using var preflightResponse = await client.SendAsync(preflight);

        preflightResponse.Headers.GetValues("Access-Control-Allow-Origin").Should().ContainSingle().Which.Should().Be(ConfiguredOrigin);
        preflightResponse.Headers.GetValues("Access-Control-Allow-Methods").Single().Should().Contain("GET");
        preflightResponse.Headers.GetValues("Access-Control-Allow-Headers").Single().Should().ContainEquivalentOf("authorization");

        using var request = new HttpRequestMessage(HttpMethod.Get, taskRoute);
        request.Headers.Add("Origin", ConfiguredOrigin);
        request.Headers.Add("X-Test-Identity", "present");
        request.Headers.Add("X-Test-Roles", "api.read");
        using var response = await client.SendAsync(request);
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().ContainSingle().Which.Should().Be(ConfiguredOrigin);
    }

    [Fact(DisplayName = "TASK-SEC-04 Unconfigured origin is not granted task-route CORS access")]
    public async Task TASK_SEC_04_UnconfiguredOriginDoesNotReceiveTaskCorsApproval()
    {
        using var factory = new TaskApiFactory("Testing", useTestAuthentication: true);
        using var client = factory.CreateSecureClient();
        var taskRoute = TaskOperations(factory).First().Route;

        using var preflight = new HttpRequestMessage(HttpMethod.Options, taskRoute);
        preflight.Headers.Add("Origin", UnconfiguredOrigin);
        preflight.Headers.Add("Access-Control-Request-Method", "GET");
        using var preflightResponse = await client.SendAsync(preflight);
        preflightResponse.Headers.TryGetValues("Access-Control-Allow-Origin", out var preflightOrigins).Should().BeFalse();

        using var request = new HttpRequestMessage(HttpMethod.Get, taskRoute);
        request.Headers.Add("Origin", UnconfiguredOrigin);
        request.Headers.Add("X-Test-Identity", "present");
        request.Headers.Add("X-Test-Roles", "api.read");
        using var response = await client.SendAsync(request);
        response.Headers.TryGetValues("Access-Control-Allow-Origin", out var requestOrigins).Should().BeFalse();
    }

    [Fact(DisplayName = "TASK-SEC-05 Local auth bypass is explicit and configuration-scoped")]
    public async Task TASK_SEC_05_LocalBypassRequiresExplicitDevelopmentConfigurationAndNeverEnablesInProduction()
    {
        using var enabledDevelopmentFactory = new TaskApiFactory("Development", useTestAuthentication: false, localBypassEnabled: true);
        using var enabledDevelopmentClient = enabledDevelopmentFactory.CreateSecureClient();
        var route = TaskOperations(enabledDevelopmentFactory).First().Route;
        using var bypassResponse = await enabledDevelopmentClient.GetAsync(route);
        bypassResponse.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized,
            "the explicitly enabled local development bypass is the sole intended anonymous Task access path");
        bypassResponse.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);

        using var absentSettingFactory = new TaskApiFactory("Development", useTestAuthentication: false);
        using var absentSettingClient = absentSettingFactory.CreateSecureClient();
        using var absentSettingResponse = await absentSettingClient.GetAsync(TaskOperations(absentSettingFactory).First().Route);
        absentSettingResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var productionFactory = new TaskApiFactory("Production", useTestAuthentication: false, localBypassEnabled: true);
        using var productionClient = productionFactory.CreateSecureClient();
        using var productionResponse = await productionClient.GetAsync(TaskOperations(productionFactory).First().Route);
        productionResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            "a local bypass setting must not weaken deployed task routes");
    }

    private static TaskOperation[] TaskOperations(TaskApiFactory factory)
    {
        var operations = factory.Services.GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.DisplayName?.Contains("Task", StringComparison.OrdinalIgnoreCase) == true ||
                               endpoint.DisplayName?.Contains("Tarea", StringComparison.OrdinalIgnoreCase) == true)
            .SelectMany(endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods
                .Where(method => method is "GET" or "POST" or "PUT" or "PATCH" or "DELETE")
                .Select(method => new TaskOperation(new HttpMethod(method), ToConcreteRoute(endpoint.RoutePattern.RawText!)))
                ?? [])
            .ToArray();

        operations.Should().NotBeEmpty("task-3 must expose Task API endpoints before its security boundary can be verified");
        return operations;
    }

    private static string ToConcreteRoute(string routeTemplate) =>
        "/" + Regex.Replace(routeTemplate, "\\{[^}]+\\}", "1").TrimStart('/');

    private sealed record TaskOperation(HttpMethod Method, string Route)
    {
        public HttpRequestMessage CreateRequest(string? role = null)
        {
            var request = new HttpRequestMessage(Method, Route);
            request.Headers.Add("X-Test-Identity", "present");
            if (role is not null)
                request.Headers.Add("X-Test-Roles", role);
            if (Method != HttpMethod.Get && Method != HttpMethod.Delete)
                request.Content = new StringContent("{\"title\":\"security test\"}", Encoding.UTF8, "application/json");
            return request;
        }
    }

    private sealed class TaskApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _environment;
        private readonly bool _useTestAuthentication;
        private readonly bool _localBypassEnabled;

        public TaskApiFactory(string environment, bool useTestAuthentication, bool localBypassEnabled = false)
        {
            _environment = environment;
            _useTestAuthentication = useTestAuthentication;
            _localBypassEnabled = localBypassEnabled;
        }

        public HttpClient CreateSecureClient() => CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(_environment);
            // WebApplicationFactory applies application configuration after the minimal
            // host's early production OIDC guard. Host settings make that mandatory
            // startup configuration available to the guard as well.
            builder.UseSetting("OpenId:Authority", "https://issuer.example.test");
            builder.UseSetting("OpenId:RequireHttpsMetadata", "true");
            builder.UseSetting("Database:Password", "test-password");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OpenId:Authority"] = "https://issuer.example.test",
                ["OpenId:Audience"] = "task-api-tests",
                ["OpenId:RequireHttpsMetadata"] = "true",
                ["Database:Password"] = "test-password",
                ["Cors:AllowedOrigins:0"] = ConfiguredOrigin,
                ["Authentication:EnableLocalBypass"] = _localBypassEnabled.ToString()
            }));

            if (_useTestAuthentication)
            {
                builder.ConfigureServices(services => services
                    .AddAuthentication(TaskTestAuthenticationHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, TaskTestAuthenticationHandler>(TaskTestAuthenticationHandler.SchemeName, _ => { }));
            }
        }
    }

    private sealed class TaskTestAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "TaskSecurityTest";

        public TaskTestAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.ContainsKey("X-Test-Identity"))
                return Task.FromResult(AuthenticateResult.NoResult());

            var claims = new List<Claim>
            {
                new("sub", "task-security-test-user"),
                new(ClaimTypes.Name, "Task security test user")
            };
            if (Request.Headers.TryGetValue("X-Test-Roles", out var roles))
            {
                foreach (var role in roles.SelectMany(value => (value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries)))
                    claims.Add(new Claim("roles", role.Trim()));
            }

            var identity = new ClaimsIdentity(claims, SchemeName, ClaimTypes.Name, "roles");
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
        }
    }
}
