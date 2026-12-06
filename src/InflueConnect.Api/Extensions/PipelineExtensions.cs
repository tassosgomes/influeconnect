using InflueConnect.Api.Authorization;

namespace InflueConnect.Api.Extensions;

public static class PipelineExtensions
{
    public static WebApplication UseApplicationPipeline(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseForwardedHeaders();
        app.UseExceptionHandler();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.UseMiddleware<AccountGate>();
        app.MapHealthChecksEndpoints();
        app.MapOpenApiConfiguration();
        app.MapApiEndpoints();

        return app;
    }
}
