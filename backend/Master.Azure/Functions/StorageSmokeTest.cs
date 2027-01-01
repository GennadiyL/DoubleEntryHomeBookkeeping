using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Shared.Contracts;
using Shared.Contracts.Storage;

namespace Master.Azure.Functions;

/// <summary>
/// Checks the configured Blob container through the same processor factory as Master.
/// Each authenticated POST creates one unique text object under the test prefix.
/// The caller cannot supply a path, payload or storage credentials.
/// A successful write is followed by a byte comparison and a delete attempt.
/// Cleanup has its own time budget so cancellation during reading still allows deletion.
/// A rejected write never authorizes deletion of an existing object.
/// Responses identify the operation without exposing exception messages or data.
/// </summary>
public sealed class StorageSmokeTest
{
	private static readonly TimeSpan CleanupTimeout = TimeSpan.FromSeconds(15);
	private readonly IStorageProcessorFactory _factory;
	private readonly ISharedContext _sharedContext;

	public StorageSmokeTest(IStorageProcessorFactory factory, ISharedContext sharedContext)
	{
		_factory = factory;
		_sharedContext = sharedContext;
	}

	[Function(nameof(StorageSmokeTest))]
	public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequest request, CancellationToken cancellationToken)
	{
		const string functionName = nameof(StorageSmokeTest);
		ILogService log = _sharedContext.LogService;
		string requestId = request.HttpContext.TraceIdentifier;
		long started = Stopwatch.GetTimestamp();
		if (log.IsWarnEnabled)
		{
			log.Warn($"On Enter {functionName}. Request {requestId}.", memberName: functionName);
		}

		string name = $"test/{Guid.NewGuid():N}.txt";
		string step = "configure";
		int? status = null;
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
					status = StatusCodes.Status500InternalServerError;
					if (log.IsErrorEnabled)
					{
						log.Error($"On Error {functionName}. Request {requestId}. HTTP {status} {step}. Blob {name}.", memberName: functionName);
					}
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

			status = StatusCodes.Status200OK;
			return new JsonResult(new { success = true, blob = name });
		}
		catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
		{
			status = StatusCodes.Status500InternalServerError;
			if (log.IsErrorEnabled)
			{
				log.Error(
					$"On Error {functionName}. Request {requestId}. HTTP {status} {step}. Blob {name}.",
					exception,
					memberName: functionName);
			}
			return Failure(name, step);
		}
		finally
		{
			if (log.IsWarnEnabled)
			{
				string outcome = status switch
				{
					null => "Cancelled",
					StatusCodes.Status200OK => $"HTTP {status} Completed",
					_ => $"HTTP {status} {step}"
				};
				string elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds.ToString("F3", CultureInfo.InvariantCulture);
				log.Warn($"On Exit {functionName}. Request {requestId}. {outcome}. ElapsedMs={elapsed}", memberName: functionName);
			}
		}
	}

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
