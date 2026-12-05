using InflueConnect.Infra.Observability.Extensions;
using InflueConnect.Worker.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservabilityConfiguration(typeof(Program).Assembly);
builder.Services
    .AddModulesConfiguration(builder.Configuration, builder.Environment)
    .AddWorkerConfiguration()
    .AddHealthChecksConfiguration(builder.Configuration);

var app = builder.Build();

app.UseWorkerPipeline();

await app.RunAsync();

public partial class Program;
