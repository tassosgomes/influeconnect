using InflueConnect.Api.Authorization;

namespace InflueConnect.Api.Extensions;

public static class PipelineExtensions
{
    public static WebApplication UseApplicationPipeline(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseExceptionHandler();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseMiddleware<AccountGate>();
        app.UseRateLimiter();
        app.MapHealthChecksEndpoints();
        app.MapOpenApiConfiguration();
        app.MapApiEndpoints();

        return app;
    }
}
