
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData;
using Microsoft.OData.ModelBuilder;

namespace Backend.Api.Extensions;

/// <summary>
/// Extension methods for registering OData support in the DI container.
/// </summary>
/// <remarks>
/// This extension centralises all OData EDM model and route configuration.
/// To add OData support for a new resource (e.g. WellDto), follow these steps:
/// <list type="number">
///   <item>Register the new entity set: <c>builder.EntitySet&lt;WellDto&gt;("wells");</c></item>
///   <item>Add a corresponding OData endpoint in the target controller.</item>
///   <item>Extend the whitelist of filterable/sortable fields in the handler.</item>
/// </list>
/// </remarks>
public static class ODataExtension
{
    /// <summary>
    /// Registers OData query capabilities and EDM model into the service collection.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to configure.</param>
    /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
    /// <remarks>
    /// Supported OData query options: $select, $expand, $filter, $orderby, $count, $top, $skip.
    /// A hard ceiling of 100 rows per request is enforced via <c>SetMaxTop(100)</c> to
    /// prevent accidental full-table queries from reaching the database.
    ///
    /// <para><b>Adding a new resource to OData:</b></para>
    /// <code>
    /// // 1. Register the entity set (add the line below inside this method):
    /// builder.EntitySet&lt;NewDto&gt;("newResources");
    ///
    /// // 2. Create GetNewResourcesODataQuery + handler in the Application layer.
    /// // 3. Add [HttpGet("odata")] endpoint to the corresponding controller.
    /// </code>
    /// </remarks>
    public static IServiceCollection AddODataConfiguration(this IServiceCollection services)
    {
        var builder = new ODataConventionModelBuilder();

        // ── Registered entity sets ──────────────────────────────────────────────
        // Users resource – used by GET /api/v1/users/odata
        //builder.EntitySet<UserDto>("users");

        // Para agregar nuevo recurso OData:
        // builder.EntitySet<NuevaDto>("nuevos");
        // ────────────────────────────────────────────────────────────────────────

        var model = builder.GetEdmModel();

        services.AddControllers()
            .AddOData(opt => opt
                .Select()
                .Expand()
                .Filter()
                .OrderBy()
                .Count()
                .SetMaxTop(100)
                .AddRouteComponents("odata", model));

        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.SuppressModelStateInvalidFilter = true;
        });

        return services;
    }
}
