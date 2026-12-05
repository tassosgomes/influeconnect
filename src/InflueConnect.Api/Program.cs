using InflueConnect.Api.Extensions;
using InflueConnect.Infra.Observability.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservabilityConfiguration(typeof(Program).Assembly);
builder.Services
    .AddErrorHandlingConfiguration()
    .AddOpenApiConfiguration()
    .AddModulesConfiguration(builder.Configuration, builder.Environment)
    .AddHealthChecksConfiguration(builder.Configuration);

var app = builder.Build();

app.UseApplicationPipeline();

await app.RunAsync();

public partial class Program;
