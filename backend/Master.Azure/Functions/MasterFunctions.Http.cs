using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Business.Models.Exceptions;
using Exchange.Models.Databases;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Primitives;
using Shared.Contracts;

namespace Master.Azure.Functions;

public sealed partial class MasterFunctions
{
	private sealed record MasterKeyParam
	{
		public required string MasterDatasetKey { get; init; }
	}

	private sealed record RegistrationParam
	{
		public required string MasterDatasetKey { get; init; }
		public required string LocalDatasetKey { get; init; }
	}

	private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
	{
		RespectNullableAnnotations = true,
		AllowDuplicateProperties = false
	};

	private static async Task<T> ReadBody<T>(HttpRequest request, CancellationToken token) where T : class
	{
		if (!request.HasJsonContentType())
		{
			throw new BadHttpRequestException("Expected a JSON body.", StatusCodes.Status415UnsupportedMediaType);
		}
		try
		{
			return await JsonSerializer.DeserializeAsync<T>(
				request.Body,
				JsonOptions,
				token) ?? throw new BadHttpRequestException("Missing request body.");
		}
		catch (JsonException error)
		{
			throw new BadHttpRequestException("Invalid JSON body.", error);
		}
	}

	private static string QueryKey(HttpRequest request, string name)
	{
		if (!request.Query.TryGetValue(name, out StringValues values) || values.Count != 1 || string.IsNullOrWhiteSpace(values[0]))
		{
			throw new BadHttpRequestException("Expected one dataset key.");
		}
		return values[0]!;
	}

	private static long MinimumRevision(HttpRequest request)
	{
		if (!request.Query.TryGetValue("minimumRevision", out StringValues values))
		{
			return 0;
		}
		if (values.Count != 1 || !long.TryParse(
			values[0],
			NumberStyles.None,
			CultureInfo.InvariantCulture,
			out long revision))
		{
			throw new BadHttpRequestException("Invalid minimum revision.");
		}
		return revision;
	}

	private async Task<IActionResult> Execute(
		HttpRequest request,
		Func<CancellationToken, Task<IActionResult>> operation,
		CancellationToken cancellationToken,
		[CallerMemberName] string functionName = "")
	{
		ILogService log = _sharedContext.LogService;
		string requestId = request.HttpContext.TraceIdentifier;
		long started = Stopwatch.GetTimestamp();
		if (log.IsWarnEnabled)
		{
			log.Warn($"On Enter {functionName}. Request {requestId}.", memberName: functionName);
		}

		using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(
			cancellationToken, request.HttpContext.RequestAborted);
		int? status = null;
		string outcome = "Cancelled";
		try
		{
			request.HttpContext.Response.Headers.CacheControl = "no-store";
			linked.Token.ThrowIfCancellationRequested();
			IActionResult result = await operation(linked.Token);
			status = (result as IStatusCodeActionResult)?.StatusCode ?? StatusCodes.Status200OK;
			outcome = "Completed";
			return result;
		}
		catch (Exception error) when (error is not OperationCanceledException || !linked.IsCancellationRequested)
		{
			(status, outcome) = MapFailure(error);
			if (log.IsErrorEnabled)
			{
				log.Error(
					$"On Exit {functionName}. Request {requestId}. HTTP {status} {outcome}.",
					error,
					memberName: functionName);
			}
			return new JsonResult(new { status, failure = outcome }) { StatusCode = status };
		}
		finally
		{
			if (log.IsWarnEnabled)
			{
				string result = status.HasValue ? $"HTTP {status} {outcome}" : outcome;
				string elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds.ToString("F3", CultureInfo.InvariantCulture);
				log.Warn($"On Exit {functionName}. Request {requestId}. {result}. ElapsedMs={elapsed}", memberName: functionName);
			}
		}
	}

	private static (int Status, string Failure) MapFailure(Exception error) => error switch
	{
		MasterOperationException operation => (
			operation.Failure is MasterFailure.MasterDeleted or MasterFailure.RegistrationRemoved or MasterFailure.MasterUnavailable
				? StatusCodes.Status404NotFound : StatusCodes.Status409Conflict,
			operation.Failure.ToString()),
		BadHttpRequestException request => (request.StatusCode, "InvalidRequest"),
		MasterBusyException => (StatusCodes.Status409Conflict, "MasterBusy"),
		IncompatibleSchemaException => (StatusCodes.Status409Conflict, "IncompatibleSchema"),
		InvalidSyncBatchException => (StatusCodes.Status400BadRequest, "InvalidSyncBatch"),
		InvalidDataException or ArgumentException or SqliteException { SqliteErrorCode: 11 or 26 } =>
			(StatusCodes.Status400BadRequest, "InvalidRequest"),
		_ => (StatusCodes.Status500InternalServerError, "ServerError")
	};
}
