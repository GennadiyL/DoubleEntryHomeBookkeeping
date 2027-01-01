using System.Text.Json;
using Master.Azure.Functions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Shared.Azure;
using Shared.Contracts;
using Shared.Contracts.Storage;
using Shared.Impl;

namespace UnitTests.Master;

/// <summary>
/// Exercises the HTTP function with a local processor substitute.
/// Each test uses fresh storage and a real request object.
/// Captures the uploaded bytes before the function disposes its stream.
/// Checks cleanup ownership and cancellation independently of Azure.
/// Simulates failures without disclosing storage exception details.
/// These direct calls exercise storage after the HTTP middleware has authorized the request.
/// </summary>
[TestFixture(Category = "Local")]
internal sealed class StorageSmokeTestTests
{
	private IStorageProcessor _storage = null!;
	private ILogService _log = null!;
	private StorageSmokeTest _function = null!;
	private byte[] _payload = [];
	private string _name = string.Empty;

	[SetUp]
	public void SetUp()
	{
		IStorageProcessorFactory factory = Substitute.For<IStorageProcessorFactory>();
		_storage = Substitute.For<IStorageProcessor>();
		factory.CreateProcessor().Returns(_storage);
		ISharedContext shared = Substitute.For<ISharedContext>();
		_log = shared.LogService;
		_log.IsErrorEnabled.Returns(true);
		_log.IsWarnEnabled.Returns(true);
		_function = new StorageSmokeTest(factory, shared);
		_storage.Write(
			Arg.Any<string>(),
			Arg.Any<Stream>(),
			false,
			cancellationToken: Arg.Any<CancellationToken>()).Returns(call =>
		{
			_name = call.Arg<string>();
			using MemoryStream copy = new();
			call.Arg<Stream>().CopyTo(copy);
			_payload = copy.ToArray();
			return Task.CompletedTask;
		});
		_storage.Read(
			Arg.Any<string>(),
			Arg.Any<Stream>(),
			cancellationToken: Arg.Any<CancellationToken>()).Returns(call =>
		{
			call.Arg<Stream>().Write(_payload);
			return Task.CompletedTask;
		});
	}

	[Test]
	public async Task MissingContainerUriFailsDuringAzureProcessorConfiguration()
	{
		ServiceCollection services = new();
		services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
		services.AddLogging();
		services.AddSharedModule();
		services.AddSharedAzureModule();
		using ServiceProvider provider = services.BuildServiceProvider();
		using IServiceScope scope = provider.CreateScope();
		_function = ActivatorUtilities.CreateInstance<StorageSmokeTest>(scope.ServiceProvider);

		JsonResult result = await Invoke();
		JsonElement body = JsonSerializer.SerializeToElement(result.Value);
		Assert.That(result.StatusCode, Is.EqualTo(500));
		Assert.That(body.GetProperty("failedStep").GetString(), Is.EqualTo("configure"));
	}

	[Test]
	public async Task RoundTripUsesUniqueNamesAndDeletesOnlyTheUploadedBlob()
	{
		JsonResult result = await Invoke();
		JsonElement body = JsonSerializer.SerializeToElement(result.Value);
		Assert.That(result.StatusCode ?? 200, Is.EqualTo(200));
		Assert.That(body.GetProperty("success").GetBoolean(), Is.True);
		Assert.That(body.GetProperty("blob").GetString(), Is.EqualTo(_name));
		Assert.That(_name, Does.Match(@"^test/[0-9a-f]{32}\.txt$"));
		Assert.That(_payload, Is.Not.Empty);
		AssertLogged("HTTP 200 Completed");
		await _storage.Received(1).Read(
			_name,
			Arg.Any<Stream>(),
			cancellationToken: Arg.Any<CancellationToken>());
		await _storage.Received(1).Delete(_name, cancellationToken: Arg.Any<CancellationToken>());
		string first = _name;
		await Invoke();
		Assert.That(_name, Is.Not.EqualTo(first));
	}

	[TestCase("write")]
	[TestCase("read")]
	[TestCase("compare")]
	[TestCase("delete")]
	public async Task FailureReportsStepAndCleansUpOnlyAfterSuccessfulWrite(string step)
	{
		Task error = Task.FromException(new IOException("sensitive details"));
		if (step == "write")
		{
			_storage.Write(
				Arg.Any<string>(),
				Arg.Any<Stream>(),
				false,
				cancellationToken: Arg.Any<CancellationToken>()).Returns(error);
		}
		else if (step == "delete")
		{
			_storage.Delete(Arg.Any<string>(), cancellationToken: Arg.Any<CancellationToken>()).Returns(error);
		}
		else
		{
			_storage.Read(
				Arg.Any<string>(),
				Arg.Any<Stream>(),
				cancellationToken: Arg.Any<CancellationToken>()).Returns(step == "read" ? error : Task.CompletedTask);
		}

		JsonResult result = await Invoke();
		JsonElement body = JsonSerializer.SerializeToElement(result.Value);
		Assert.That(result.StatusCode, Is.EqualTo(500));
		Assert.That(body.GetProperty("success").GetBoolean(), Is.False);
		Assert.That(body.GetProperty("failedStep").GetString(), Is.EqualTo(step));
		Assert.That(body.GetRawText(), Does.Not.Contain("sensitive details"));
		_log.Received(step == "compare" ? 0 : 1).Error(
			$"On Error StorageSmokeTest. Request smoke-id. HTTP 500 {step}. Blob {body.GetProperty("blob").GetString()}.",
			Arg.Any<IOException>(),
			Arg.Any<string>(),
			Arg.Any<int>(),
			nameof(StorageSmokeTest));
		if (step == "compare")
		{
			_log.Received(1).Error(
				$"On Error StorageSmokeTest. Request smoke-id. HTTP 500 {step}. Blob {_name}.",
				Arg.Any<string>(),
				Arg.Any<int>(),
				nameof(StorageSmokeTest));
		}
		AssertLogged($"HTTP 500 {step}");
		await _storage.Received(step == "write" ? 0 : 1).Delete(Arg.Any<string>(), cancellationToken: Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task CancelledReadUsesIndependentCleanupToken()
	{
		using CancellationTokenSource request = new();
		_storage.Read(
			Arg.Any<string>(),
			Arg.Any<Stream>(),
			cancellationToken: request.Token).Returns(_ =>
		{
			request.Cancel();
			return Task.FromCanceled(request.Token);
		});

		Assert.CatchAsync<OperationCanceledException>(async () => await Invoke(request.Token));
		AssertLogged("Cancelled");
		await _storage.Received(1).Delete(_name, cancellationToken: Arg.Is<CancellationToken>(token => !token.IsCancellationRequested));
	}

	private void AssertLogged(string outcome)
	{
		_log.Received(1).Warn(
			"On Enter StorageSmokeTest. Request smoke-id.",
			Arg.Any<string>(),
			Arg.Any<int>(),
			nameof(StorageSmokeTest));
		string prefix = $"On Exit StorageSmokeTest. Request smoke-id. {outcome}. ElapsedMs=";
		_log.Received(1).Warn(
			Arg.Is<string>(message => message.StartsWith(prefix, StringComparison.Ordinal)),
			Arg.Any<string>(),
			Arg.Any<int>(),
			nameof(StorageSmokeTest));
	}

	private async Task<JsonResult> Invoke(CancellationToken cancellationToken = default)
	{
		DefaultHttpContext context = new() { TraceIdentifier = "smoke-id" };
		context.Request.Method = HttpMethods.Post;
		return (JsonResult)await _function.Run(context.Request, cancellationToken);
	}
}
