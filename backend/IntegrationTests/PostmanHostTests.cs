using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Dehb.WebApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using NUnit.Framework;

namespace IntegrationTests;

/// <summary>
/// Exercises the local HTTP wrapper with the real application modules.
/// Each test has its own installation, SQLite registry and Master storage.
/// TestServer sends requests through routing, binding and the exception handler.
/// A loopback client supplies the same test identity used by Postman.
/// The collection supplies the example bodies for Local and report creation.
/// Route coverage is checked against the generated OpenAPI document.
/// No cloud credentials, external database or installed Local are used.
/// </summary>
[TestFixture(Category = "Remote")]
internal sealed class PostmanHostTests
{
	private DirectoryInfo _root = null!;
	private WebApplication _app = null!;
	private HttpClient _client = null!;
	private JsonDocument _collection = null!;

	[SetUp]
	public async Task Start()
	{
		_root = Directory.CreateTempSubdirectory("dehb-postman-");
		WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
		{
			EnvironmentName = Environments.Development
		});
		builder.WebHost.UseTestServer();
		string logs = Directory.CreateDirectory(Path.Combine(_root.FullName, "Diagnostics")).FullName;
		await File.WriteAllTextAsync(Path.Combine(logs, "2000-01-01.log"), "expired");
		builder.Configuration["NLog:Directory"] = logs;
		builder.Configuration["DataAccess:LocalDirectory"] = Path.Combine(_root.FullName, "Databases");
		builder.Configuration["fileStorage:Root"] = Path.Combine(_root.FullName, "Masters");
		builder.Services.AddWebApiDiConfiguration(builder.Configuration);
		_app = builder.Build();
		_app.Use(async (context, next) =>
		{
			context.Connection.RemoteIpAddress = IPAddress.Loopback;
			await next(context);
		});
		await _app.ConfigurePostmanHost();
		await _app.StartAsync();
		_client = _app.GetTestClient();
		_collection = JsonDocument.Parse(await File.ReadAllTextAsync(
			Path.Combine(TestContext.CurrentContext.TestDirectory, "Dehb.postman_collection.json")));
	}

	[TearDown]
	public async Task Stop()
	{
		_collection?.Dispose();
		_client?.Dispose();
		if (_app is not null)
		{
			await _app.DisposeAsync();
		}
		_root.Delete(true);
	}

	private IEnumerable<JsonElement> Requests => _collection.RootElement.GetProperty("item").EnumerateArray()
		.SelectMany(folder => folder.GetProperty("item").EnumerateArray())
		.Select(item => item.GetProperty("request"));

	private static string Route(JsonElement request) =>
		"/" + string.Join("/", request.GetProperty("url").GetProperty("path").EnumerateArray().Select(part => part.GetString()));

	private string Example(string path) =>
		Requests.Single(request => Route(request) == path).GetProperty("body").GetProperty("raw").GetString()!;

	private async Task<string> Post(string path, object? input)
	{
		using HttpResponseMessage response = await _client.PostAsJsonAsync(path, input);
		string body = await response.Content.ReadAsStringAsync();
		Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), path + " " + body);
		return body;
	}

	private async Task<string> CreateLocal()
	{
		string body = await Post("/local-setup/create-local", JsonSerializer.Deserialize<JsonElement>(Example("/local-setup/create-local")));
		return JsonSerializer.Deserialize<string>(body)!;
	}

	[Test]
	public async Task StartupCleansExpiredLogsOnceBeforeRequests()
	{
		string expired = Path.Combine(
			_root.FullName,
			"Diagnostics",
			"2000-01-01.log");
		Assert.That(File.Exists(expired), Is.False);
		await File.WriteAllTextAsync(expired, "added after startup");
		await _client.GetStringAsync("/master-administration/list-masters");
		Assert.That(File.Exists(expired), Is.True);
	}

	private async Task<JsonElement[]> ReadLog()
	{
		string directory = Path.Combine(_root.FullName, "Diagnostics");
		List<JsonElement> events = [];
		foreach (string file in Directory.GetFiles(directory, "*.log").Order(StringComparer.Ordinal))
		{
			foreach (string line in await File.ReadAllLinesAsync(file))
			{
				events.Add(JsonSerializer.Deserialize<JsonElement>(line));
			}
		}
		return events.ToArray();
	}

	[Test]
	public async Task SuccessfulRequestLogsOneEntryAndExitWithoutRequestData()
	{
		string owner = Guid.NewGuid().ToString();
		_client.DefaultRequestHeaders.Add("X-Owner-Key", owner);
		await _client.GetStringAsync("/master-administration/list-masters?private=query-secret");
		JsonElement[] events = await ReadLog();
		Assert.That(events, Has.Length.EqualTo(2));
		Assert.That(events.Select(entry => entry.GetProperty("Level").GetString()), Is.All.EqualTo("Warn"));
		const string operation = "MasterAdministrationEndpoint.ListMastersHandler";
		string? enter = events[0].GetProperty("Message").GetString();
		string? exit = events[1].GetProperty("Message").GetString();
		Assert.That(enter, Does.StartWith($"On Enter {operation}. Request "));
		Assert.That(exit, Does.StartWith($"On Exit {operation}. Request ").And.Contain("HTTP 200. ElapsedMs="));
		string text = JsonSerializer.Serialize(events);
		Assert.That(text, Does.Not.Contain("query-secret").And.Not.Contain(owner));
	}

	[Test]
	public async Task MissingLocalWritesOneSanitizedErrorBetweenEntryAndExit()
	{
		string key = Guid.NewGuid().ToString();
		using HttpResponseMessage response = await _client.PostAsJsonAsync("/local-setup/open-local", new { localDatasetKey = key });
		Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
		JsonElement[] events = await ReadLog();
		string[] levels = ["Warn", "Error", "Warn"];
		Assert.That(events.Select(entry => entry.GetProperty("Level").GetString()), Is.EqualTo(levels));
		string[] messages = events.Select(entry => entry.GetProperty("Message").GetString()!).ToArray();
		const string prefix = "On Enter LocalSetupEndpoint.OpenLocalHandler. Request ";
		Assert.That(messages[0], Does.StartWith(prefix));
		string request = messages[0][prefix.Length..];
		Assert.That(messages[1], Is.EqualTo($"On Error LocalSetupEndpoint.OpenLocalHandler. Request {request} HTTP 400."));
		Assert.That(messages[2], Does.StartWith($"On Exit LocalSetupEndpoint.OpenLocalHandler. Request {request} HTTP 400. ElapsedMs="));
		Assert.That(events[1].GetProperty("DeclaringType").GetString(), Is.EqualTo("WebApiExceptionHandler"));
		Assert.That(events[1].GetProperty("ExceptionType").GetString(), Is.EqualTo(nameof(InvalidDataException)));
		Assert.That(JsonSerializer.Serialize(events), Does.Not.Contain(key).And.Not.Contain("The selected Local is unavailable."));
	}

	[Test]
	public async Task CollectionCoversEveryRouteAndMethod()
	{
		JsonElement api = await _client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
		IEnumerable<string> routes = api.GetProperty("paths").EnumerateObject().SelectMany(path =>
			path.Value.EnumerateObject().Select(method => method.Name.ToUpperInvariant() + " " + path.Name));
		IEnumerable<string> requests = Requests.Select(request => request.GetProperty("method").GetString() + " " + Route(request));
		Assert.That(requests, Is.EquivalentTo(routes));
		using HttpResponseMessage unavailable = await _client.GetAsync("/diagnostics/get-latest-sync-report");
		Assert.That(unavailable.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
	}

	[Test]
	public async Task SelectedLocalCanPublishSynchronizeAndDisconnect()
	{
		string localDatasetKey = await CreateLocal();
		await Post("/local-setup/open-local", new { localDatasetKey });
		await Post("/cumulative/rebuild", null);
		await Post("/local-setup/create-master", new { localDatasetKey });
		JsonElement current = await _client.GetFromJsonAsync<JsonElement>("/local-setup/get-current-local");
		string masterDatasetKey = current.GetProperty("masterDatasetKey").GetString()!;
		Assert.That(current.GetProperty("localDatasetKey").GetString(), Is.EqualTo(localDatasetKey));
		Assert.That(await _client.GetStringAsync("/local-setup/get-masters"), Does.Contain(masterDatasetKey));
		string sync = await Post("/synchronization/synchronize", null);
		Assert.That(JsonSerializer.Deserialize<JsonElement>(sync).GetProperty("outcome").GetInt32(), Is.EqualTo(1));
		_client.DefaultRequestHeaders.Add("X-Owner-Key", Guid.NewGuid().ToString());
		Assert.That(await _client.GetStringAsync("/master-administration/list-masters"), Is.EqualTo("[]"));
		_client.DefaultRequestHeaders.Remove("X-Owner-Key");
		await Post("/local-setup/disconnect-local", new { localDatasetKey });
		await Post("/local-setup/delete-master", new { masterDatasetKey });
		Assert.That(await _client.GetStringAsync("/master-administration/list-masters"), Is.EqualTo("[]"));
	}

	[Test]
	public async Task MasterAcceptsBinaryBackupAndReturnsRevisionAndSnapshot()
	{
		string localDatasetKey = await CreateLocal();
		string path = Path.Combine(
			_root.FullName,
			"Databases",
			$"local_{localDatasetKey}.db");
		using ByteArrayContent upload = new(await File.ReadAllBytesAsync(path));
		using HttpResponseMessage created = await _client.PostAsync(
			"/master-administration/create-master?localDatasetKey=" + localDatasetKey, upload);
		created.EnsureSuccessStatusCode();
		string masterDatasetKey = (await created.Content.ReadFromJsonAsync<string>())!;
		using HttpResponseMessage download = await _client.GetAsync(
			$"/master/download?masterDatasetKey={masterDatasetKey}&localDatasetKey={localDatasetKey}&minimumRevision=0");
		download.EnsureSuccessStatusCode();
		Assert.That(download.Headers.GetValues("X-Revision").Single(), Is.EqualTo("0"));
		byte[] snapshot = await download.Content.ReadAsByteArrayAsync();
		Assert.That(Encoding.ASCII.GetString(snapshot[..15]), Is.EqualTo("SQLite format 3"));
		await Post("/master/acknowledge", new { masterDatasetKey, localDatasetKey });
		await Post("/master/synchronize", new
		{
			container = new
			{
				formatVersion = 2,
				schemaVersion = 1,
				masterDatasetKey,
				localDatasetKey
			}
		});
		var registration = new { masterDatasetKey, localDatasetKey = Guid.NewGuid().ToString() };
		Assert.That(await Post("/master-administration/register-local", registration), Is.EqualTo("0"));
		await Post("/master-administration/unregister-local", registration);
		await Post("/master-administration/delete-master", new { masterDatasetKey });
	}

	[Test]
	public async Task ReportExampleCanBeSavedCalculatedAndExported()
	{
		string localDatasetKey = await CreateLocal();
		await Post("/local-setup/open-local", new { localDatasetKey });
		string report = await Post("/reports/add", JsonSerializer.Deserialize<JsonElement>(Example("/reports/add")));
		Guid reportId = JsonSerializer.Deserialize<Guid>(report);
		Assert.That(await _client.GetStringAsync("/report-groups/get-reports-tree"), Does.Contain(reportId.ToString()));
		await Post("/report-handling/prepare", new { reportId });
		string calculation = await Post("/report-handling/calculate", new { reportId });
		string csv = await Post("/report-handling/save-csv", JsonSerializer.Deserialize<JsonElement>(calculation));
		Assert.That(csv, Does.Contain("Monthly turnover"));
	}
}
