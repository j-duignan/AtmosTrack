using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Hosting;

// Phase 1 scaffold: host only. Weather collection functions arrive in Phase 5.
var builder = FunctionsApplication.CreateBuilder(args);

builder.Build().Run();
