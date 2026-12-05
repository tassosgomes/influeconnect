namespace InflueConnect.Api.Extensions;

public static class PipelineExtensions
{
    public static WebApplication UseApplicationPipeline(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseExceptionHandler();
        app.MapHealthChecksEndpoints();
        app.MapOpenApiConfiguration();
        app.MapApiEndpoints();

        return app;
    }
}
