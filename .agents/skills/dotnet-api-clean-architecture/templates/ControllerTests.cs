// Template: Test de integración del Controller.
// Reemplazar {MODULO}, {NAMESPACE_BASE} por los reales.
// Ubicación: tests/IntegrationTests/{NAMESPACE_BASE}.Api.IntegrationTests/Endpoints/{MODULO}ControllerTests.cs

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace {NAMESPACE_BASE}.Api.IntegrationTests.Endpoints;

public sealed class {MODULO}ControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public {MODULO}ControllerTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAll_SinFiltros_RetornaOkConEnvelopePaginado()
    {
        // Act
        var response = await _client.GetAsync("api/v1/installation-type?page=1&limit=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<ApiResponseTestModel<List<{MODULO}DtoTestModel>>>();
        body.Should().NotBeNull();
        body!.Meta.Should().NotBeNull();
    }

    [Fact]
    public async Task GetAll_LimitFueraDeRango_RetornaBadRequest()
    {
        // Act
        var response = await _client.GetAsync("api/v1/installation-type?page=1&limit=101");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetById_IdInexistente_RetornaNotFound()
    {
        // Act
        var response = await _client.GetAsync("api/v1/installation-type/999999");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}

// Nota: ApiResponseTestModel<T> y {MODULO}DtoTestModel son modelos de
// deserialización propios de los tests de integración (reflejan el envelope
// real de ApiResponse<T>), no las clases de producción.
