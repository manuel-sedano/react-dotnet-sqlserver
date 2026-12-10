// Template: Test de escenario completo (flujo end-to-end del módulo).
// Reemplazar {MODULO}, {NAMESPACE_BASE} por los reales.
// Ubicación: tests/IntegrationTests/{NAMESPACE_BASE}.Api.IntegrationTests/Scenarios/{MODULO}CompleteScenarioTests.cs

using System.Net;
using FluentAssertions;
using Xunit;

namespace {NAMESPACE_BASE}.Api.IntegrationTests.Scenarios;

/// <summary>
/// Cubre el flujo completo del módulo {MODULO} de punta a punta, más allá de
/// un único endpoint (ej. paginación combinada con filtros, orden de columnas,
/// consistencia del envelope entre distintas páginas).
/// </summary>
public sealed class {MODULO}CompleteScenarioTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public {MODULO}CompleteScenarioTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Listado_ConFiltroPorNombreYPaginacion_DevuelveResultadosConsistentes()
    {
        // Act
        var pageOne = await _client.GetAsync("api/v1/installation-type?page=1&limit=5&name=Locaci");
        var pageTwo = await _client.GetAsync("api/v1/installation-type?page=2&limit=5&name=Locaci");

        // Assert
        pageOne.StatusCode.Should().Be(HttpStatusCode.OK);
        pageTwo.StatusCode.Should().Be(HttpStatusCode.OK);
        // Verificar que no haya solapamiento de Ids entre página 1 y 2, que el
        // total sea consistente entre ambas respuestas, etc.
    }
}
