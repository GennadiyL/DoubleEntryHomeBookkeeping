using Business.Models.Entities.Config;
using DataAccess.EntityFramework.Utils;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.Entities;
using DataAccess.Core.EntityFramework.Contracts;
using DataAccess.EntityFramework.SqLite.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Shared.Contracts;

namespace DataAccess.EntityFramework.SqLite.Commands;

/// <summary>
/// Installs a prepared Candidate as the Local database.
/// Completes SQLite journaling before either file is moved.
/// Rejects installation while either unit has an active transaction.
/// Factory close operations release connections and invalidate cached units.
/// Atomic file replacement preserves the old database if replacement fails.
/// Cancellation is observed before the final synchronous replacement.
/// The caller excludes Local editing throughout preparation and installation.
/// Acknowledgement and pending-batch decisions belong to synchronization.
/// </summary>
internal sealed class InstallCandidateCommand : IInstallCandidateCommand
{
	private readonly IUnitOfWorkFactory _factory;
	private readonly IDatabaseFiles _paths;
	private readonly ISharedContext _shared;

	public InstallCandidateCommand(
		IUnitOfWorkFactory factory,
		IDatabaseFiles paths,
		ISharedContext shared)
	{
		_factory = factory;
		_paths = paths;
		_shared = shared;
	}

	public async Task InstallAfterSynchronization(CancellationToken cancellationToken = default)
	{
		DatabaseFacade local = ((IEntityFrameworkUnitOfWork)_factory.CreateLocal()).Database;
		string localPath = local.GetDbConnection().DataSource;
		string candidatePath = await CloseCandidate(null, cancellationToken);
		await JournalSql.CompleteJournal(local, cancellationToken);
		await _factory.CloseLocal();
		Replace(
			candidatePath,
			localPath,
			cancellationToken);
	}

	[Obsolete("Use InstallNewLocal for a new Local or InstallAfterPublication for a standalone Local.")]
	public async Task InstallInitial(bool replaceCorrupted)
	{
		string candidatePath = await CloseCandidate(null, CancellationToken.None);
		string localPath = Path.Combine(Path.GetDirectoryName(candidatePath)!,
			Business.Models.Constants.StorageValues.LocalFileName);
		await _factory.CloseLocal();
		if (!replaceCorrupted && _shared.FileService.Exists(localPath))
		{
			throw new IOException("A Local database already exists.");
		}
		foreach (string suffix in new[] { "-wal", "-shm", "-journal" })
		{
			_shared.FileService.Delete(localPath + suffix);
		}
		if (replaceCorrupted)
		{
			Replace(
				candidatePath,
				localPath,
				CancellationToken.None);
		}
		else
		{
			_shared.FileService.Move(candidatePath, localPath);
		}
	}

	public async Task InstallNewLocal(string localDatasetKey, CancellationToken cancellationToken = default)
	{
		string localPath = _paths.GetLocalPath(localDatasetKey);
		string candidatePath = await CloseCandidate(localDatasetKey, cancellationToken);
		cancellationToken.ThrowIfCancellationRequested();
		_shared.FileService.Move(candidatePath, localPath);
	}

	public async Task InstallAfterPublication(
		string localDatasetKey,
		DateTime expectedEdit,
		CancellationToken cancellationToken = default)
	{
		string localPath = _paths.GetLocalPath(localDatasetKey);
		string candidatePath = await CloseCandidate(localDatasetKey, cancellationToken);
		using IDisposable? write = LocalDatabaseLock.ProtectInstallation(_shared, localPath);
		await _factory.CloseLocal(localDatasetKey);
		ILocalUnitOfWork local = _factory.CreateLocal(localDatasetKey);
		try
		{
			await JournalSql.CompleteJournal(((IEntityFrameworkUnitOfWork)local).Database, cancellationToken);
			await using IUnitOfWorkTransaction transaction = await local.BeginTransaction(cancellationToken);
			LocalConfig current = (await local.LocalConfigRepo.GetAll(cancellationToken)).Single();
			SystemConfig system = (await local.SystemConfigRepo.GetAll(cancellationToken)).Single();
			if (current.LocalDatasetKey != localDatasetKey ||
				current.LastLocalEdit != expectedEdit ||
				system.MasterDatasetKey is not null ||
				system.OwnerKey is not null)
			{
				throw new InvalidOperationException("The Local changed during publication.");
			}
			await local.CommitTransaction(transaction, cancellationToken);
		}
		finally
		{
			await _factory.CloseLocal(localDatasetKey);
		}
		Replace(
			candidatePath,
			localPath,
			cancellationToken);
	}

	private async Task<string> CloseCandidate(string? localDatasetKey, CancellationToken cancellationToken)
	{
		ICandidateUnitOfWork candidate = localDatasetKey is null
			? _factory.CreateCandidate()
			: _factory.CreateCandidate(localDatasetKey);
		DatabaseFacade database = ((IEntityFrameworkUnitOfWork)candidate).Database;
		string path = database.GetDbConnection().DataSource;
		await JournalSql.CompleteJournal(database, cancellationToken);
		if (localDatasetKey is null)
		{
			await _factory.CloseCandidate();
		}
		else
		{
			await _factory.CloseCandidate(localDatasetKey);
		}
		return path;
	}

	private void Replace(
		string candidatePath,
		string localPath,
		CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		_shared.FileService.Replace(
			candidatePath,
			localPath,
			null!);
	}
}
