using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Shared.Contracts.Storage;

namespace Master.Azure;

/// <summary>
/// Checks the configured Blob container through the same processor factory as Master.
/// Each authenticated POST creates one unique text object under the test prefix.
/// The caller cannot supply a path, payload or storage credentials.
/// A successful write is followed by a byte comparison and a delete attempt.
/// Cleanup has its own time budget so cancellation during reading still allows deletion.
/// A rejected write never authorizes deletion of an existing object.
/// Responses identify the operation without exposing exception messages or data.
/// </summary>
public sealed partial class StorageSmokeTest
{
	private static readonly TimeSpan CleanupTimeout = TimeSpan.FromSeconds(15);
	private readonly IStorageProcessorFactory _factory;
	private readonly ILogger<StorageSmokeTest> _logger;

	public StorageSmokeTest(IStorageProcessorFactory factory, ILogger<StorageSmokeTest> logger)
	{
		_factory = factory;
		_logger = logger;
	}

	[Function(nameof(StorageSmokeTest))]
	public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequest request, CancellationToken cancellationToken)
	{
		string name = $"test/{Guid.NewGuid():N}.txt";
		string step = "configure";
		try
		{
			IStorageProcessor storage = _factory.CreateProcessor();
			byte[] expected = Encoding.UTF8.GetBytes(Guid.NewGuid().ToString("N"));
			using MemoryStream source = new(expected, false);
			step = "write";
			await storage.Write(
				name,
				source,
				false,
				cancellationToken: cancellationToken);
			try
			{
				step = "read";
				using MemoryStream destination = new();
				await storage.Read(
					name,
					destination,
					cancellationToken: cancellationToken);
				step = "compare";
				if (!expected.AsSpan().SequenceEqual(destination.ToArray()))
				{
					return Failure(name, step);
				}
			}
			finally
			{
				string previousStep = step;
				step = "delete";
				using CancellationTokenSource cleanup = new(CleanupTimeout);
				await storage.Delete(name, cancellationToken: cleanup.Token);
				step = previousStep;
			}

			return new JsonResult(new { success = true, blob = name });
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception exception)
		{
			LogFailure(step, name, exception.GetType().Name);
			return Failure(name, step);
		}
	}

	[LoggerMessage(Level = LogLevel.Error, Message = "Storage smoke test failed at {Step} for {Blob} with {ErrorType}.")]
	private partial void LogFailure(
		string step,
		string blob,
		string errorType);

	private static JsonResult Failure(string name, string step)
	{
		return new JsonResult(new
		{
			success = false,
			blob = name,
			failedStep = step
		})
		{
			StatusCode = StatusCodes.Status500InternalServerError
		};
	}
}
