using Scalar.AspNetCore;

namespace InflueConnect.Api.Extensions;

public static class OpenApiExtensions
{
    public static IServiceCollection AddOpenApiConfiguration(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOpenApi("v1");
        return services;
    }

    public static WebApplication MapOpenApiConfiguration(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi("/openapi/{documentName}.json");
            app.MapScalarApiReference("/scalar", options =>
            {
                options.WithTitle("InflueConnect API v1");
                options.WithOpenApiRoutePattern("/openapi/{documentName}.json");
            });
        }

        return app;
    }
}
