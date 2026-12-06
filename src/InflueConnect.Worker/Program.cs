using InflueConnect.Accounts.Api.Extensions;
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
    .AddHealthChecksConfiguration(builder.Configuration);

await using var app = builder.Build();

app.Services.GetRequiredService<IntegrationEventRegistry>().RegisterAccountsEvents();
if (provisioning)
{
    Environment.ExitCode = await app.ProvisionAdminAsync(args);
    return;
}

app.UseWorkerPipeline();

await app.RunAsync();

public partial class Program;
