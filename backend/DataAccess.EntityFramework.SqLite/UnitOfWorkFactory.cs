using Business.Models.Constants;
using Shared.Contracts;
using DataAccess.Contracts;
using DataAccess.EntityFramework.SqLite.Interceptors;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.EntityFramework.SqLite;

/// <summary>
/// Creates and caches database units within one API dependency scope.
/// Local is cached once; Master is cached by its working database path.
/// Snapshots are cached by dataset key and exact revision.
/// Each cache entry owns one directly instantiated AppDbContext.
/// Repositories are created lazily using the current scoped service provider.
/// Synchronous and asynchronous disposal release every owned context.
/// Each cached unit owns and disposes its context.
/// Instances and their contexts are intended for sequential operation use.
/// </summary>
internal sealed class UnitOfWorkFactory : IUnitOfWorkFactory, IDisposable, IAsyncDisposable
{
	private readonly IServiceProvider _serviceProvider;
	private readonly Lazy<string> _localDirectory;
	private readonly ISharedContext _sharedContext;
	private readonly Dictionary<(Type Role, string Path, long Revision), AppUnitOfWork> _units = new();
	private bool _disposed;

	public UnitOfWorkFactory(
		IServiceProvider serviceProvider,
		IConfiguration configuration,
		ISharedContext sharedContext)
	{
		_serviceProvider = serviceProvider;
		_localDirectory = new Lazy<string>(() => GetDirectory(configuration, StorageValues.LocalDirectoryConfigurationKey));
		_sharedContext = sharedContext;
	}

	public IMasterUnitOfWork CreateMaster(string masterDatasetKey) =>
		CreateMaster(masterDatasetKey, Path.Combine(_sharedContext.ConfigurationService.GetTempDirectory(), StorageValues.MasterDirectoryName(masterDatasetKey)));

	public Task CloseMaster(string masterDatasetKey) =>
		CloseMaster(masterDatasetKey, Path.Combine(_sharedContext.ConfigurationService.GetTempDirectory(), StorageValues.MasterDirectoryName(masterDatasetKey)));

	public IMasterUnitOfWork CreateMaster(string masterDatasetKey, string directoryPath)
	{
		ValidateKey(masterDatasetKey);
		return GetOrCreate(
			typeof(IMasterUnitOfWork),
			0,
			Path.Combine(Path.GetFullPath(directoryPath), StorageValues.MasterFileName),
			(context, provider) => new MasterUnitOfWork(
				context,
				provider,
				masterDatasetKey));
	}

	public Task CloseMaster(string masterDatasetKey, string directoryPath)
	{
		ValidateKey(masterDatasetKey);
		return Close(
			typeof(IMasterUnitOfWork),
			Path.Combine(Path.GetFullPath(directoryPath), StorageValues.MasterFileName),
			0);
	}

	public ISnapshotUnitOfWork CreateSnapshot(string masterDatasetKey, long revision)
	{
		ValidateKey(masterDatasetKey);
		ArgumentOutOfRangeException.ThrowIfNegative(revision);
		return GetOrCreate(
			typeof(ISnapshotUnitOfWork),
			revision,
			Path.Combine(
				_sharedContext.ConfigurationService.GetTempDirectory(),
				StorageValues.MasterDirectoryName(masterDatasetKey),
				StorageValues.SnapshotFileName(revision)),
			(context, provider) => new SnapshotUnitOfWork(
				context,
				provider,
				masterDatasetKey,
				revision));
	}

	public Task CloseSnapshot(string masterDatasetKey, long revision)
	{
		ValidateKey(masterDatasetKey);
		ArgumentOutOfRangeException.ThrowIfNegative(revision);
		return Close(
			typeof(ISnapshotUnitOfWork),
			Path.Combine(
				_sharedContext.ConfigurationService.GetTempDirectory(),
				StorageValues.MasterDirectoryName(masterDatasetKey),
				StorageValues.SnapshotFileName(revision)),
			revision);
	}

	public ILocalUnitOfWork CreateLocal() =>
		GetOrCreate(
			typeof(ILocalUnitOfWork),
			0,
			Path.Combine(_localDirectory.Value, StorageValues.LocalFileName),
			(context, provider) => new LocalUnitOfWork(
				context,
				provider,
				_sharedContext));

	public Task CloseLocal() =>
		Close(
			typeof(ILocalUnitOfWork),
			Path.Combine(_localDirectory.Value, StorageValues.LocalFileName),
			0);


	public ICandidateUnitOfWork CreateCandidate() =>
		GetOrCreate(
			typeof(ICandidateUnitOfWork),
			0,
			Path.Combine(_localDirectory.Value, StorageValues.CandidateFileName),
			(context, provider) => new CandidateUnitOfWork(context, provider));


	public Task CloseCandidate() =>
		Close(
			typeof(ICandidateUnitOfWork),
			Path.Combine(_localDirectory.Value, StorageValues.CandidateFileName),
			0);


	private async Task Close(
		Type role,
		string path,
		long revision)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		if (_units.TryGetValue((role, path, revision), out AppUnitOfWork? entry))
		{
			await entry.DisposeAsync();
			_units.Remove((role, path, revision));
		}
	}

	private TUnit GetOrCreate<TUnit>(
		Type role,
		long revision,
		string path,
		Func<AppDbContext, IServiceProvider, TUnit> create) where TUnit : AppUnitOfWork
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		if (_units.TryGetValue((role, path, revision), out AppUnitOfWork? cached))
		{
			return (TUnit)cached;
		}
		string connectionString = new SqliteConnectionStringBuilder
		{
			DataSource = path,
			Mode = SqliteOpenMode.ReadWrite,
			Pooling = false,
			ForeignKeys = true
		}.ToString();
		DbContextOptionsBuilder<SqLiteAppDbContext> options = new();
		if (role == typeof(ILocalUnitOfWork))
		{
			options.AddInterceptors(CorruptDatabaseInterceptor.Instance);
		}
		options.UseSqlite(connectionString);
		SqLiteAppDbContext context = new(options.Options);
		try
		{
			TUnit unit = create(context, _serviceProvider);
			_units.Add((role, path, revision), unit);
			return unit;
		}
		catch
		{
			context.Dispose();
			throw;
		}
	}

	private static string GetDirectory(IConfiguration configuration, string key)
	{
		string? directory = configuration[key];
		if (string.IsNullOrWhiteSpace(directory))
		{
			throw new InvalidOperationException($"Configuration '{key}' is required.");
		}
		return Path.GetFullPath(directory);
	}

	private static void ValidateKey(string masterDatasetKey)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(masterDatasetKey);
		if (masterDatasetKey.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
			masterDatasetKey.Contains('/') ||
			masterDatasetKey.Contains('\\') ||
			masterDatasetKey.Contains(':'))
		{
			throw new ArgumentException("The dataset key must be a valid filename component.", nameof(masterDatasetKey));
		}
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		List<Exception> errors = new();
		foreach (AppUnitOfWork entry in _units.Values)
		{
			try
			{
				entry.Dispose();
			}
			catch (Exception exception)
			{
				errors.Add(exception);
			}
		}
		_units.Clear();
		if (errors.Count != 0)
		{
			throw new AggregateException(errors);
		}
	}

	public async ValueTask DisposeAsync()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		List<Exception> errors = new();
		foreach (AppUnitOfWork entry in _units.Values)
		{
			try
			{
				await entry.DisposeAsync();
			}
			catch (Exception exception)
			{
				errors.Add(exception);
			}
		}
		_units.Clear();
		if (errors.Count != 0)
		{
			throw new AggregateException(errors);
		}
	}
}
