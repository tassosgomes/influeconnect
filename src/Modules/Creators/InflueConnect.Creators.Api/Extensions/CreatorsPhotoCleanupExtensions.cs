using InflueConnect.Creators.Contracts.Events;
using InflueConnect.Creators.Infra.Data.Photos;
using InflueConnect.Creators.Infra.Photos.Cleanup;
using InflueConnect.SharedKernel.Application;
using Microsoft.Extensions.DependencyInjection;

namespace InflueConnect.Creators.Api.Extensions;

public static class CreatorsPhotoCleanupExtensions
{
    public static IServiceCollection AddCreatorsPhotoCleanup(this IServiceCollection services)
    {
        services.AddScoped<PhotoDeletionQueue>();
        services.AddScoped<ExpiredPhotoUploads>();
        services.AddScoped<PhotoCleanup>();
        services.AddScoped<IIntegrationEventHandler<ShowcasePhotoReplaced>>(provider =>
            provider.GetRequiredService<PhotoDeletionQueue>());
        services.AddHostedService<PhotoCleanupWorker>();
        return services;
    }
}
