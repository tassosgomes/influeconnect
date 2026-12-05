namespace InflueConnect.Worker.Extensions;

public static class PipelineExtensions
{
    public static WebApplication UseWorkerPipeline(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapHealthChecksEndpoints();

        return app;
    }
}
