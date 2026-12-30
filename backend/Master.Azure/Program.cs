using Master.Azure;
using Master.Azure.Authentication;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

FunctionsApplicationBuilder builder = FunctionsApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.ConfigureFunctionsWebApplication();
builder.UseMasterAuthentication();
builder.Services.AddAzureMaster(builder.Configuration);
builder.Build().Run();
