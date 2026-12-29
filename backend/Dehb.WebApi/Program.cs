using Dehb.WebApi;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddWebApiDiConfiguration(builder.Configuration);

WebApplication app = builder.Build();
await app.ConfigurePostmanHost();
await app.RunAsync();
