using InflueConnect.Api.Extensions;
using InflueConnect.Infra.Observability.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservabilityConfiguration(typeof(Program).Assembly);
builder.Services
    .AddErrorHandlingConfiguration()
    .AddOpenApiConfiguration()
    .AddAuthenticationConfiguration(builder.Configuration)
    .AddAuthorizationConfiguration()
    .AddForwardedHeadersConfiguration(builder.Configuration)
    .AddRateLimitingConfiguration(builder.Configuration)
    .AddModulesConfiguration(builder.Configuration, builder.Environment)
    .AddHealthChecksConfiguration(builder.Configuration);

var app = builder.Build();

app.UseApplicationPipeline();

await app.RunAsync();

public partial class Program;
