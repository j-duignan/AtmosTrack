using AtmosTrack.Infrastructure;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

// Telemetry goes to Application Insights when APPLICATIONINSIGHTS_CONNECTION_STRING is configured.
builder.Services
    .AddApplicationInsightsTelemetryWorkerService()
    .ConfigureFunctionsApplicationInsights();

// Same data access and weather providers as the web app. Connection strings and options come from
// configuration (local.settings.json locally, app settings / Key Vault references in Azure).
builder.Services.AddInfrastructure(builder.Configuration);

builder.Build().Run();
