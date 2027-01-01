using System.Text;
using System.Text.Json;
using Administration.DataAccess.Contracts;
using Administration.DataAccess.EntityFramework;
using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Business.Impl;
using Business.Models.Exceptions;
using DataAccess.Core.EntityFramework.Contracts;
using Exchange.Models.Setups;
using Master.Azure;
using Master.Azure.Authentication;
using Master.Azure.Functions;
using Master.Contracts.Services;
using Master.Contracts.Services.Security;
using Master.Contracts.Services.Synchronizations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using NUnit.Framework;
using Shared.Azure;
using Shared.Contracts;
using Shared.Contracts.Storage;
using Shared.Impl;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.LocalSetups;
using Synchronization.Impl;

namespace UnitTests.Master;

/// <summary>
/// Exercises all eight HTTP functions with real Master services in fresh invocation scopes.
/// The production configuration is checked without contacting Azure SQL or Blob Storage.
/// Local scenarios use an isolated SQLite registry and file storage in a temporary directory.
/// The uploaded Local is created by the same offline service used by Windows.
/// Each request receives its own verified test identity, independent of the supplied headers.
/// The tests distinguish registration loss and confirmed deletion from foreign Master access.
/// Downloaded streams remain readable after the service finishes its work.
/// </summary>
[TestFixture(Category = "Local")]
internal sealed class AzureMasterFunctionsTests
{
	private readonly Guid _tenant = Guid.NewGuid();
	private readonly Guid _owner = Guid.NewGuid();
	private readonly Guid _other = Guid.NewGuid();
	private DirectoryInfo _root = null!;
	private IConfigurationRoot _configuration = null!;
	private ServiceProvider _provider = null!;
	private string Databases => Path.Combine(_root.FullName, "Databases");

	[SetUp]
	public async Task Setup()
	{
		_root = Directory.CreateTempSubdirectory("dehb-functions-");
		_configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
		_configuration["Entra:TenantId"] = _tenant.ToString();
		_configuration["Entra:ApiClientId"] = Guid.NewGuid().ToString();
		_configuration["Entra:DesktopClientId"] = Guid.NewGuid().ToString();
		_configuration["ConnectionStrings:Administration"] = "Server=localhost;Database=Registry;Integrated Security=true";
		_configuration["DataAccess:LocalDirectory"] = Databases;
		_configuration["fileStorage:Root"] = _root.CreateSubdirectory("storage").FullName;
		ServiceCollection services = AzureServices();
		services.RemoveAll<IStorageLockFactory>();
		services.RemoveAll<IStorageProcessorFactory>();
		services.AddLocalStorageModule();
		string database = Path.Combine(_root.FullName, "registry.db");
		services.AddAdministrationEntityFrameworkModule(options => options.UseSqlite($"Data Source={database};Pooling=False"));
		services.AddCurrencyCatalog();
		services.AddLocalDatabaseMasterAdapter();
		services.AddDatabaseSynchronization();
		_provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
		await using AsyncServiceScope scope = _provider.CreateAsyncScope();
		IAdministrationUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>();
		await ((IEntityFrameworkUnitOfWork)unit).Database.EnsureCreatedAsync();
	}

	private ServiceCollection AzureServices()
	{
		ServiceCollection services = new();
		services.AddLogging();
		services.AddRouting();
		services.AddSingleton<IConfiguration>(_configuration);
		services.AddMasterAuthentication(_configuration);
		services.AddAzureMaster(_configuration);
		return services;
	}

	[TearDown]
	public async Task Cleanup()
	{
		if (_provider is not null)
		{
			await _provider.DisposeAsync();
		}
		_root.Delete(true);
	}

	[Test]
	public async Task ProductionGraphUsesAzureSqlAndBlobStorageWithoutLocalSettings()
	{
		_configuration["DataAccess:LocalDirectory"] = null;
		_configuration["fileStorage:Root"] = null;
		await using ServiceProvider provider = AzureServices().BuildServiceProvider(new ServiceProviderOptions
		{
			ValidateScopes = true,
			ValidateOnBuild = true
		});
		await using AsyncServiceScope scope = provider.CreateAsyncScope();
		IServiceProvider services = scope.ServiceProvider;
		Assert.That(ActivatorUtilities.CreateInstance<MasterFunctions>(services), Is.Not.Null);
		ILogService log = services.GetServices<ILogService>().Single();
		Assert.That(log.GetType().Assembly, Is.EqualTo(typeof(SharedAzureDiConfiguration).Assembly));
		Assert.That(services.GetRequiredService<ISharedContext>().LogService, Is.SameAs(log));
		Assert.That(provider.GetRequiredService<ILogService>(), Is.SameAs(log));
		IAdministrationUnitOfWork registry = services.GetRequiredService<IAdministrationUnitOfWork>();
		Assert.That(((IEntityFrameworkUnitOfWork)registry).Database.IsSqlServer(), Is.True);
		Assert.That(services.GetRequiredService<IStorageProcessorFactory>().GetType().Assembly, Is.EqualTo(typeof(SharedAzureDiConfiguration).Assembly));
		Assert.That(services.GetRequiredService<IStorageLockFactory>().GetType().Assembly, Is.EqualTo(typeof(SharedAzureDiConfiguration).Assembly));
		Assert.Throws<InvalidOperationException>(() => services.GetRequiredService<IMasterOwnerContext>().GetOwnerKey());
		_configuration["ConnectionStrings:Administration"] = null;
		Assert.Throws<InvalidOperationException>(() => AzureServices());
	}

	private async Task<string> CreateLocal()
	{
		await using AsyncServiceScope scope = _provider.CreateAsyncScope();
		ICurrencyCatalogService catalog = scope.ServiceProvider.GetRequiredService<ICurrencyCatalogService>();
		CurrencyProfile currency = (await catalog.GetAll()).Single(row => row.Code == "EUR");
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		return await setup.CreateLocal(new CreateLocalParam { DisplayName = "Test", BaseCurrencyId = currency.Id });
	}

	private async Task<IActionResult> Invoke(
		Guid identity,
		Func<MasterFunctions, HttpRequest, Task<IActionResult>> function,
		object? body = null,
		string query = "")
	{
		await using AsyncServiceScope scope = _provider.CreateAsyncScope();
		IServiceProvider services = scope.ServiceProvider;
		services.GetRequiredService<AzureMasterOwnerContext>().Initialize(_tenant, identity);
		MasterFunctions functions = ActivatorUtilities.CreateInstance<MasterFunctions>(services);
		DefaultHttpContext http = new() { RequestServices = services };
		http.Request.Headers["X-Owner-Key"] = _owner.ToString();
		http.Request.QueryString = new QueryString(query);
		http.Request.ContentType = body is byte[] ? "application/octet-stream" : "application/json";
		byte[] payload = body switch
		{
			null => [],
			byte[] binary => binary,
			string json => Encoding.UTF8.GetBytes(json),
			_ => JsonSerializer.SerializeToUtf8Bytes(body)
		};
		using MemoryStream stream = new(payload, false);
		http.Request.Body = stream;
		http.Request.ContentLength = stream.Length;
		IActionResult result = await function(functions, http.Request);
		Assert.That(http.Response.Headers.CacheControl.ToString(), Is.EqualTo("no-store"));
		Assert.That(stream.CanRead, Is.True);
		return result;
	}

	private static void AssertFailure(
		IActionResult result,
		int status,
		string code)
	{
		JsonResult error = (JsonResult)result;
		Assert.That(error.StatusCode, Is.EqualTo(status));
		JsonElement body = JsonSerializer.SerializeToElement(error.Value);
		Assert.That(body.GetProperty("failure").GetString(), Is.EqualTo(code));
	}

	private async Task<IReadOnlyList<MasterPublicInfo>> List(Guid owner)
	{
		JsonResult result = (JsonResult)await Invoke(owner, (functions, request) => functions.ListMasters(request, default));
		return (IReadOnlyList<MasterPublicInfo>)result.Value!;
	}

	[TestCase("null")]
	[TestCase("{")]
	[TestCase("{}")]
	[TestCase("{\"container\":null}")]
	[TestCase("{\"container\":{},\"container\":{}}")]
	public async Task RejectsInvalidSyncBodies(string json)
	{
		IActionResult result = await Invoke(
			_owner,
			(functions, request) => functions.Synchronize(request, default),
			json);
		AssertFailure(
			result,
			400,
			"InvalidRequest");
	}

	[TestCase("?masterDatasetKey=a")]
	[TestCase("?masterDatasetKey=a&localDatasetKey=b&minimumRevision=-1")]
	[TestCase("?masterDatasetKey=a&localDatasetKey=b&minimumRevision=1&minimumRevision=2")]
	[TestCase("?masterDatasetKey=a&masterDatasetKey=b&localDatasetKey=c")]
	public async Task RejectsIncompleteOrAmbiguousQueries(string query)
	{
		IActionResult result = await Invoke(
			_owner,
			(functions, request) => functions.Download(request, default),
			query: query);
		AssertFailure(
			result,
			400,
			"InvalidRequest");
	}

	[Test]
	public async Task LogsTheFunctionNameAndWaitsForCompletionWithoutLoggingRequestData()
	{
		IMasterAdministrationService service = Substitute.For<IMasterAdministrationService>();
		ISharedContext shared = Substitute.For<ISharedContext>();
		ILogService log = shared.LogService;
		log.IsWarnEnabled.Returns(true);
		MasterFunctions functions = new(
			service,
			Substitute.For<IMasterService>(),
			shared);
		HttpRequest request = new DefaultHttpContext().Request;
		request.HttpContext.TraceIdentifier = "request-id";
		request.Headers.Authorization = "Bearer private-token";
		request.QueryString = new QueryString("?localDatasetKey=private-key");
		using MemoryStream snapshot = new("private-snapshot"u8.ToArray());
		request.Body = snapshot;
		TaskCompletionSource<string> pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
		service.CreateMaster(Arg.Any<CreateMasterParam>(), Arg.Any<CancellationToken>()).Returns(pending.Task);

		Task<IActionResult> response = functions.CreateMaster(request, default);
		log.Received(1).Warn(
			"On Enter CreateMaster. Request request-id.",
			Arg.Any<string>(),
			Arg.Any<int>(),
			nameof(MasterFunctions.CreateMaster));
		Assert.That(log.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(ILogService.Warn)), Is.EqualTo(1));
		pending.SetResult("private-result");
		Assert.That(((JsonResult)await response).Value, Is.EqualTo("private-result"));
		const string prefix = "On Exit CreateMaster. Request request-id. HTTP 200 Completed. ElapsedMs=";
		log.Received(1).Warn(
			Arg.Is<string>(message => message.StartsWith(prefix, StringComparison.Ordinal)),
			Arg.Any<string>(),
			Arg.Any<int>(),
			nameof(MasterFunctions.CreateMaster));
		IEnumerable<object?> arguments = log.ReceivedCalls().SelectMany(call => call.GetArguments());
		Assert.That(string.Join(" ", arguments), Does.Not.Contain("private-"));
	}

	[Test]
	public async Task ErrorsRemainVisibleWhenWarningsAreDisabled()
	{
		ISharedContext shared = Substitute.For<ISharedContext>();
		ILogService log = shared.LogService;
		log.IsWarnEnabled.Returns(false);
		log.IsErrorEnabled.Returns(true);
		MasterFunctions functions = new(
			Substitute.For<IMasterAdministrationService>(),
			Substitute.For<IMasterService>(),
			shared);
		HttpRequest request = new DefaultHttpContext().Request;
		request.ContentLength = 0;
		AssertFailure(
			await functions.CreateMaster(request, default),
			400,
			"InvalidRequest");
		Assert.That(log.ReceivedCalls().Any(call => call.GetMethodInfo().Name == nameof(ILogService.Warn)), Is.False);
		log.Received(1).Error(
			$"On Error CreateMaster. Request {request.HttpContext.TraceIdentifier}. HTTP 400 InvalidRequest.",
			Arg.Any<BadHttpRequestException>(),
			Arg.Any<string>(),
			Arg.Any<int>(),
			nameof(MasterFunctions.CreateMaster));
	}

	[Test]
	public async Task PreservesBusyOutcomeAndHidesInternalErrors()
	{
		IMasterAdministrationService service = Substitute.For<IMasterAdministrationService>();
		ISharedContext shared = Substitute.For<ISharedContext>();
		ILogService log = shared.LogService;
		log.IsErrorEnabled.Returns(true);
		log.IsWarnEnabled.Returns(true);
		MasterFunctions functions = new(
			service,
			Substitute.For<IMasterService>(),
			shared);
		HttpRequest request = new DefaultHttpContext().Request;
		service.ListMasters(Arg.Any<CancellationToken>()).Returns(
			Task.FromException<IReadOnlyList<MasterPublicInfo>>(new MasterBusyException()),
			Task.FromException<IReadOnlyList<MasterPublicInfo>>(new InvalidOperationException("private details")));
		AssertFailure(
			await functions.ListMasters(request, default),
			409,
			"MasterBusy");
		JsonResult failure = (JsonResult)await functions.ListMasters(request, default);
		AssertFailure(
			failure,
			500,
			"ServerError");
		Assert.That(JsonSerializer.Serialize(failure.Value), Does.Not.Contain("private details"));
		IEnumerable<string> levels = log.ReceivedCalls()
			.Select(call => call.GetMethodInfo().Name)
			.Where(name => name is nameof(ILogService.Warn) or nameof(ILogService.Error));
		string[] expected = [nameof(ILogService.Warn), nameof(ILogService.Error), nameof(ILogService.Warn)];
		Assert.That(levels, Is.EqualTo(expected.Concat(expected)));
		log.Received(1).Error(
			$"On Error ListMasters. Request {request.HttpContext.TraceIdentifier}. HTTP 409 MasterBusy.",
			Arg.Any<MasterBusyException>(),
			Arg.Any<string>(),
			Arg.Any<int>(),
			nameof(MasterFunctions.ListMasters));
		log.Received(1).Error(
			$"On Error ListMasters. Request {request.HttpContext.TraceIdentifier}. HTTP 500 ServerError.",
			Arg.Any<InvalidOperationException>(),
			Arg.Any<string>(),
			Arg.Any<int>(),
			nameof(MasterFunctions.ListMasters));
		AssertListResults(
			log,
			request.HttpContext.TraceIdentifier,
			"HTTP 409 MasterBusy",
			"HTTP 500 ServerError");
	}

	private static void AssertListResults(
		ILogService log,
		string requestId,
		params string[] outcomes)
	{
		string[] warnings = log.ReceivedCalls()
			.Where(call => call.GetMethodInfo().Name == nameof(ILogService.Warn))
			.Select(call => (string)call.GetArguments()[0]!)
			.ToArray();
		Assert.That(warnings, Has.Length.EqualTo(outcomes.Length * 2));
		for (int index = 0; index < outcomes.Length; index++)
		{
			Assert.That(warnings[index * 2], Is.EqualTo($"On Enter ListMasters. Request {requestId}."));
			string prefix = $"On Exit ListMasters. Request {requestId}. {outcomes[index]}. ElapsedMs=";
			string exit = warnings[index * 2 + 1];
			Assert.That(exit, Does.StartWith(prefix));
			Assert.That(exit[prefix.Length..], Does.Match(@"^\d+\.\d{3}$"));
		}
	}

	[TestCase(true)]
	[TestCase(false)]
	public void CancelsBeforeInvokingMaster(bool workerCancelled)
	{
		IMasterAdministrationService service = Substitute.For<IMasterAdministrationService>();
		ISharedContext shared = Substitute.For<ISharedContext>();
		ILogService log = shared.LogService;
		log.IsWarnEnabled.Returns(true);
		log.IsErrorEnabled.Returns(true);
		MasterFunctions functions = new(
			service,
			Substitute.For<IMasterService>(),
			shared);
		DefaultHttpContext http = new() { RequestAborted = new CancellationToken(!workerCancelled) };
		Assert.ThrowsAsync<OperationCanceledException>(() => functions.ListMasters(http.Request, new CancellationToken(workerCancelled)));
		Assert.That(service.ReceivedCalls(), Is.Empty);
		AssertListResults(
			log,
			http.TraceIdentifier,
			"Cancelled");
		Assert.That(log.ReceivedCalls().Any(call => call.GetMethodInfo().Name == nameof(ILogService.Error)), Is.False);
	}

	[Test]
	public async Task LifecycleKeepsRegistrationsAndDeletionEvidencePrivateToTheOwner()
	{
		string local = await CreateLocal();
		byte[] backup = await File.ReadAllBytesAsync(Path.Combine(Databases, $"local_{local}.db"));
		JsonResult created = (JsonResult)await Invoke(
			_owner,
			(functions, request) => functions.CreateMaster(request, default),
			backup,
			$"?localDatasetKey={local}");
		string master = (string)created.Value!;
		Assert.That((await List(_owner)).Single().State, Is.EqualTo(MasterPublicState.Created));
		Assert.That(await List(_other), Is.Empty);
		string download = $"?masterDatasetKey={master}&localDatasetKey={local}&minimumRevision=0";
		IActionResult foreign = await Invoke(
			_other,
			(functions, request) => functions.Download(request, default),
			query: download);
		AssertFailure(
			foreign,
			404,
			"MasterUnavailable");
		FileStreamResult file = (FileStreamResult)await Invoke(
			_owner,
			async (functions, request) =>
			{
				IActionResult result = await functions.Download(request, default);
				Assert.That(request.HttpContext.Response.Headers["X-Revision"].ToString(), Is.EqualTo("0"));
				return result;
			},
			query: download);
		await using (Stream snapshot = file.FileStream)
		{
			Assert.That(file.ContentType, Is.EqualTo("application/octet-stream"));
			byte[] header = new byte[15];
			await snapshot.ReadExactlyAsync(header);
			Assert.That(Encoding.ASCII.GetString(header), Is.EqualTo("SQLite format 3"));
		}
		JsonResult acknowledged = (JsonResult)await Invoke(
			_owner,
			(functions, request) => functions.Acknowledge(request, default),
			new { masterDatasetKey = master, localDatasetKey = local, installedRevision = 0 });
		Assert.That(((AcknowledgeResponse)acknowledged.Value!).IsSuccess, Is.True);
		Assert.That((await List(_owner)).Single().State, Is.EqualTo(MasterPublicState.Active));

		string second = Guid.NewGuid().ToString();
		object registration = new { masterDatasetKey = master, localDatasetKey = second };
		JsonResult registered = (JsonResult)await Invoke(
			_owner,
			(functions, request) => functions.RegisterLocal(request, default),
			registration);
		Assert.That(registered.Value, Is.EqualTo(0L));
		object sync = new
		{
			container = new { formatVersion = 2, schemaVersion = 1, masterDatasetKey = master, localDatasetKey = second, revision = 0 }
		};
		JsonResult synchronized = (JsonResult)await Invoke(
			_owner,
			(functions, request) => functions.Synchronize(request, default),
			sync);
		Assert.That(((SynchronizeResponse)synchronized.Value!).Revision, Is.Zero);
		Assert.That(await Invoke(
			_owner,
			(functions, request) => functions.UnregisterLocal(request, default),
			registration), Is.TypeOf<OkResult>());
		AssertFailure(
			await Invoke(
				_owner,
				(functions, request) => functions.Synchronize(request, default),
				sync),
			404,
			"RegistrationRemoved");
		object delete = new { masterDatasetKey = master, ownerKey = _owner };
		AssertFailure(
			await Invoke(
				_other,
				(functions, request) => functions.DeleteMaster(request, default),
				delete),
			404,
			"MasterUnavailable");
		Assert.That(await Invoke(
			_owner,
			(functions, request) => functions.DeleteMaster(request, default),
			delete), Is.TypeOf<OkResult>());
		Assert.That(await List(_owner), Is.Empty);
		AssertFailure(
			await Invoke(
				_owner,
				(functions, request) => functions.Download(request, default),
				query: download),
			404,
			"MasterDeleted");
		AssertFailure(
			await Invoke(
				_other,
				(functions, request) => functions.Download(request, default),
				query: download),
			404,
			"MasterUnavailable");
	}
}
