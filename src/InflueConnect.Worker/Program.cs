using InflueConnect.Accounts.Api.Extensions;
using InflueConnect.Creators.Api.Extensions;
using InflueConnect.Infra.Observability.Extensions;
using InflueConnect.Infra.Persistence.Outbox;
using InflueConnect.Worker.Extensions;

var provisioning = args.IsAdminProvisioning();
var builder = WebApplication.CreateBuilder(provisioning ? [] : args);

builder.AddObservabilityConfiguration(typeof(Program).Assembly);
builder.Services
    .AddModulesConfiguration(builder.Configuration, builder.Environment)
    .AddAccountsEmailDelivery(builder.Configuration)
    .AddWorkerConfiguration()
    .AddCreatorsPhotoCleanup()
    .AddHealthChecksConfiguration(builder.Configuration);

await using var app = builder.Build();

var eventRegistry = app.Services.GetRequiredService<IntegrationEventRegistry>();
eventRegistry.RegisterAccountsEvents();
eventRegistry.RegisterCreatorsEvents();
if (provisioning)
{
    Environment.ExitCode = await app.ProvisionAdminAsync(args);
    return;
}

app.UseWorkerPipeline();

await app.RunAsync();

public partial class Program;
