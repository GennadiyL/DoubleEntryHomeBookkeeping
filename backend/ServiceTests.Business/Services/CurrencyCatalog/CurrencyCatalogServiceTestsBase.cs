using Business.Impl;
using Microsoft.Extensions.DependencyInjection;
using ServiceTests.Business.Services.Currencies;
using Shared.Contracts;
using Shared.Impl;

namespace ServiceTests.Business.Services.CurrencyCatalog;

/// <summary>
/// Creates an isolated catalog cache for tests that substitute the offline file.
/// The regular currency fixture resolves the catalog with the bundled file.
/// Each replacement provider owns its cache across all child scopes.
/// Tests control the content and lifetime of asynchronous reads.
/// No replacement changes the default catalog used by other tests.
/// </summary>
public abstract class CurrencyCatalogServiceTestsBase : CurrenciesServiceTestsBase
{
	protected static ServiceProvider CreateProvider(IFileService files)
	{
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddCurrencyCatalog();
		services.AddSingleton(files);
		return services.BuildServiceProvider(true);
	}
}
