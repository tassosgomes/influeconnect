using InflueConnect.Accounts.Api.Extensions;
using InflueConnect.Infra.Observability.Extensions;
using InflueConnect.Infra.Persistence.Outbox;
using InflueConnect.Worker.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservabilityConfiguration(typeof(Program).Assembly);
builder.Services
    .AddModulesConfiguration(builder.Configuration, builder.Environment)
    .AddAccountsEmailDelivery(builder.Configuration)
    .AddWorkerConfiguration()
    .AddHealthChecksConfiguration(builder.Configuration);

var app = builder.Build();

app.Services.GetRequiredService<IntegrationEventRegistry>().RegisterAccountsEvents();
app.UseWorkerPipeline();

await app.RunAsync();

public partial class Program;
