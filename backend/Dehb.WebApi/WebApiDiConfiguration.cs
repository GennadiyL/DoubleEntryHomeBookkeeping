using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Administration.DataAccess.Contracts;
using Administration.DataAccess.EntityFramework;
using Business.Impl;
using Business.Models.Constants;
using DataAccess.Core.EntityFramework.Contracts;
using DataAccess.EntityFramework.SqLite;
using Master.Contracts.Services.Security;
using Master.Impl;
using Messaging.InProcessBus;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Reporting.Impl;
using Shared.Contracts;
using Shared.Impl;
using Shared.NLog;
using Synchronization.Impl;

namespace Dehb.WebApi;

/// <summary>
/// Defines the Web API composition entry point.
/// Registers the application modules and exception handling required by the web host.
/// The Web API startup path invokes this configuration while building services.
/// It composes business, data-access, shared, adapter, messaging, and HTTP concerns.
/// It does not map endpoints or execute requests.
/// </summary>
public static class WebApiDiConfiguration
{
	public static void AddWebApiDiConfiguration(this IServiceCollection services, IConfiguration configuration)
	{
		ConfigureJsonSerializerOptions(services);
		services.AddOpenApi();
		services.AddProblemDetails();
		services.AddExceptionHandler<WebApiExceptionHandler>();
		configuration[StorageValues.LocalDirectoryConfigurationKey] = Path.GetFullPath(
			configuration[StorageValues.LocalDirectoryConfigurationKey]!, AppContext.BaseDirectory);
		string root = Path.GetFullPath(configuration["fileStorage:Root"]!, AppContext.BaseDirectory);
		configuration["fileStorage:Root"] = root;
		SqliteConnectionStringBuilder registry = new() { DataSource = Path.Combine(root, "registry.db"), Pooling = false };
		services.AddSingleton<IConfiguration>(configuration);
		services.AddSharedModule();
		services.AddNLogModule();
		services.AddBusinessModule();
		services.AddReportingModule();
		services.AddEntityFrameworkSqLiteModule();
		services.AddAdministrationEntityFrameworkModule(options => options.UseSqlite(registry.ConnectionString));
		services.AddHttpContextAccessor();
		services.AddScoped<IMasterOwnerContext, PostmanOwnerContext>();
		services.AddMasterModule();
		services.AddMasterAdministration();
		services.AddLocalDatabaseMasterAdapter();
		services.AddDatabaseSynchronization();
		services.AddMessagingInProcessBusModule();
	}

	public static async Task ConfigurePostmanHost(this WebApplication app)
	{
		await app.InitializeLocalStorage();
		app.Use(async (context, next) =>
		{
			if (context.Connection.RemoteIpAddress is not IPAddress address || !IPAddress.IsLoopback(address))
			{
				context.Response.StatusCode = StatusCodes.Status403Forbidden;
				return;
			}
			await next(context);
		});
		if (app.Environment.IsDevelopment())
		{
			app.MapOpenApi();
		}
		app.UseMiddleware<RequestLoggingMiddleware>();
		app.UseExceptionHandler();
		app.AddEndpointsConfiguration();
	}

	private static async Task InitializeLocalStorage(this WebApplication app)
	{
		await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
		ISharedContext shared = scope.ServiceProvider.GetRequiredService<ISharedContext>();
		shared.LogService.CleanUp();
		shared.DirectoryService.CreateDirectory(app.Configuration["fileStorage:Root"]!);
		IAdministrationUnitOfWork registry = scope.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>();
		await ((IEntityFrameworkUnitOfWork)registry).Database.EnsureCreatedAsync();
	}

	private static void ConfigureJsonSerializerOptions(IServiceCollection services)
	{
		services.ConfigureHttpJsonOptions(options =>
		{
			options.SerializerOptions.PropertyNameCaseInsensitive = true;
			options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
			options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
			options.SerializerOptions.PreferredObjectCreationHandling = JsonObjectCreationHandling.Populate;
		});
	}
}
