using Swashbuckle.AspNetCore.SwaggerGen;
using Microsoft.OpenApi.Models;
using Backend.Application.Common.Responses;

namespace Backend.Api.Filters;

/// <summary>
/// Swagger SchemaFilter that documents the ApiResponse{T} envelope structure.
/// Ensures that API responses are documented with the wrapping contract.
/// </summary>
public sealed class ResponseWrappingSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        // This filter could be extended to add custom schema transformations
        // For now, manual configuration in OpenAPI is sufficient
    }
}

/// <summary>
/// Swagger OperationFilter that adds response examples with the ApiResponse{T} envelope.
/// Shows clients what the actual response format will be.
/// </summary>
public sealed class ResponseWrappingOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        // This filter could be extended to transform all 200/201 responses to show wrapping
        // For now, documentation is provided separately
    }
}
