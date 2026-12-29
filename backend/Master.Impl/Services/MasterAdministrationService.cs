using Administration.DataAccess.Contracts;
using Business.Models.Constants;
using Business.Models.Entities.Administration;
using Business.Models.Entities.Config;
using Business.Models.Entities.Synchronizations;
using Business.Models.Enums;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.Entities;
using Exchange.Models.Databases;
using Master.Impl.Utils;
using Master.Contracts.Services;
using Master.Impl.Operations.MasterRegistry;
using Master.Impl.Operations.MasterStorage;
using Shared.Contracts;
using Shared.Contracts.Storage;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace Master.Impl.Services;

/// <summary>Publishes private SQLite datasets and coordinates their administrative lifecycle.</summary>
internal sealed class MasterAdministrationService : IMasterAdministrationService
{
	private readonly ISharedContext _shared;
	private readonly IAdministrationUnitOfWork _admin;
	private readonly IMasterRegistryOperation _registry;
	private readonly IUnitOfWorkFactory _factory;
	private readonly IResetSynchronizationCommand _reset;
	private readonly IValidateCandidateCommand _validator;
	private readonly ICreateSnapshotCommand _backup;
	private readonly IMasterStorageOperation _storage;

	public MasterAdministrationService(
		ISharedContext shared,
		IAdministrationUnitOfWork admin,
		IMasterRegistryOperation registry,
		IUnitOfWorkFactory factory,
		IResetSynchronizationCommand reset,
		IValidateCandidateCommand validator,
		ICreateSnapshotCommand backup,
		IMasterStorageOperation storage)
	{
		_shared = shared;
		_admin = admin;
		_registry = registry;
		_factory = factory;
		_reset = reset;
		_validator = validator;
		_backup = backup;
		_storage = storage;
	}

	private DateTime Now => _shared.DateTimeService.UtcNow;

	public async Task<IReadOnlyList<MasterPublicInfo>> ListMasters(CancellationToken cancellationToken = default)
	{
		Owner? owner = await _registry.FindOwner(cancellationToken);
		if (owner is null)
		{
			return [];
		}
		await Expire(owner.Id, cancellationToken);
		IReadOnlyList<MasterEntity> pending = await _admin.MasterRepo.GetByOwner(owner.Id, MasterState.Created, cancellationToken);
		IReadOnlyList<MasterEntity> active = await _admin.MasterRepo.GetByOwner(owner.Id, MasterState.Active, cancellationToken);
		return active.Concat(pending).DistinctBy(row => row.Id).Select(row => new MasterPublicInfo
		{
			MasterDatasetKey = row.Id.ToString(),
			State = row.State == MasterState.Created ? MasterPublicState.Created : MasterPublicState.Active
		}).ToList();
	}

	private async Task Expire(Guid owner, CancellationToken token)
	{
		DateTime cutoff = Now.AddDays(-3);
		foreach (MasterEntity row in await _admin.MasterRepo.GetByOwner(owner, MasterState.Created, token))
		{
			if (row.LastOriginatorContact <= cutoff)
			{
				string key = row.Id.ToString();
				try
				{
					await using IStorageLock access = await _registry.Acquire(key, token);
					if (await _admin.MasterRepo.DeleteIfCreated(owner, row.Id, cutoff, token))
					{
						await _registry.Reclaim(key, access);
					}
				}
				catch (MasterBusyException)
				{
					// The next owner request will re-evaluate this publication.
				}
			}
		}
	}

	public async Task<string> CreateMaster(CreateMasterParam param, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(param);
		MasterKeyHelper.Parse(param.LocalDatasetKey);
		Owner? owner = await _registry.FindOwner(cancellationToken);
		if (owner is null)
		{
			owner = new Owner { Id = Guid.NewGuid(), OwnerKey = _registry.GetOwnerKey() };
			_admin.OwnerRepo.Add(owner);
			await _admin.SaveChanges(cancellationToken);
		}
		await Expire(owner.Id, cancellationToken);
		string key = Guid.NewGuid().ToString();
		string directory = WorkingDirectory(key);
		await using IStorageLock access = await _registry.Acquire(key, cancellationToken);
		using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, access.CancellationToken);
		CancellationToken token = linked.Token;
		try
		{
			_shared.DirectoryService.CreateDirectory(directory);
			string path = Path.Combine(directory, StorageValues.MasterFileName);
			await using (FileStream destination = _shared.FileService.Open(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				await param.Snapshot.CopyToAsync(destination, token);
			}
			IMasterUnitOfWork unit = _factory.CreateMaster(key);
			await _validator.Validate(unit, token);
			LocalConfig local = (await unit.LocalConfigRepo.GetAll(token)).Single();
			SystemConfig system = (await unit.SystemConfigRepo.GetAll(token)).Single();
			if (local.LocalDatasetKey != param.LocalDatasetKey || system.OwnerKey is not null ||
				system.MasterDatasetKey is not null || local.LastLocalEdit == default)
			{
				throw new InvalidDataException("A standalone snapshot of the originating Local is required.");
			}
			MasterEntity row = new MasterEntity
			{
				Id = Guid.Parse(key), OwnerId = owner.Id, OriginatorKey = local.LocalDatasetKey,
				State = MasterState.New, LastOriginatorEdit = local.LastLocalEdit
			};
			await Reconcile(row, token);
			MasterEntity? old = (await _admin.MasterRepo.GetByOriginator(owner.Id, row.OriginatorKey, MasterState.Created, token)).SingleOrDefault();
			if (old is not null && old.LastOriginatorEdit >= row.LastOriginatorEdit)
			{
				if (old.LastOriginatorEdit > row.LastOriginatorEdit)
				{
					throw new MasterOperationException(MasterFailure.StaleCreation, "A newer publication exists.");
				}
				string previous = old.Id.ToString();
				await using IStorageLock lease = await _registry.Acquire(previous, token);
				MasterEntity previousMaster = await _registry.Require(
					previous,
					row.OriginatorKey,
					token);
				await _registry.Contact(
					previousMaster,
					false,
					token);
				return previous;
			}
			_admin.MasterRepo.Add(row);
			await _admin.SaveChanges(token);
			try
			{
				await _reset.Reset(unit, token);
				system.OwnerKey = _registry.GetOwnerKey();
				system.MasterDatasetKey = key;
				system.CurrentRevision = 0;
				unit.SystemConfigRepo.Update(system);
				unit.LocalRegistrationRepo.Add(Registration(local.LocalDatasetKey));
				await unit.SaveChanges(token);
				await _backup.CreateSnapshot(key, token);
				await _storage.PublishNew(key, Path.Combine(directory, MasterStorageNames.SnapshotFile(0)), access, token);
				await Publish(row, old, token);
				return key;
			}
			catch
			{
				if (await _admin.MasterRepo.DeleteIfNew(owner.Id, row.Id, CancellationToken.None))
				{
					await _registry.Reclaim(key, access);
				}
				throw;
			}
		}
		finally
		{
			await _factory.CloseMaster(key);
			_storage.Close(directory);
		}
	}

	private async Task Reconcile(MasterEntity row, CancellationToken token)
	{
		foreach (MasterEntity attempt in await _admin.MasterRepo.GetByOriginator(row.OwnerId, row.OriginatorKey, MasterState.New, token))
		{
			string key = attempt.Id.ToString();
			await using IStorageLock lease = await _registry.Acquire(key, token);
			if (await _admin.MasterRepo.DeleteIfNew(row.OwnerId, attempt.Id, token))
			{
				await _registry.Reclaim(key, lease);
			}
		}
	}

	private async Task Publish(MasterEntity row, MasterEntity? old, CancellationToken token)
	{
		await using IStorageLock? previous = old is null ? null : await _registry.Acquire(old.Id.ToString(), token);
		await using (IUnitOfWorkTransaction transaction = await _admin.BeginTransaction(token))
		{
			if (old is not null && !await _admin.MasterRepo.DeleteIfCreated(row.OwnerId, old.Id, null, token))
			{
				throw MasterKeyHelper.Unavailable();
			}
			if (!await _admin.MasterRepo.Publish(row.OwnerId, row.Id, Now, token))
			{
				throw MasterKeyHelper.Unavailable();
			}
			await _admin.CommitTransaction(transaction, token);
		}
		if (old is not null)
		{
			await _registry.Reclaim(old.Id.ToString(), previous!);
		}
	}

	private string WorkingDirectory(string key) =>
		Path.Combine(_shared.ConfigurationService.GetTempDirectory(), MasterStorageNames.Directory(key));

	private LocalRegistration Registration(string key) =>
		new() { Id = Guid.NewGuid(), LocalDatasetKey = key, Registered = Now };

	public Task<long> RegisterLocal(string masterDatasetKey, string localDatasetKey, CancellationToken cancellationToken = default) =>
		ChangeRegistration(masterDatasetKey, localDatasetKey, true, cancellationToken);

	public Task UnregisterLocal(string masterDatasetKey, string localDatasetKey, CancellationToken cancellationToken = default) =>
		ChangeRegistration(masterDatasetKey, localDatasetKey, false, cancellationToken);

	private async Task<long> ChangeRegistration(string key, string local, bool register, CancellationToken token)
	{
		MasterKeyHelper.Parse(local);
		await using IStorageLock access = await _registry.Acquire(key, token);
		await _registry.Require(
			key,
			register ? null : local,
			token);
		string directory = WorkingDirectory(key);
		try
		{
			await _storage.DownloadMaster(key, Path.Combine(directory, StorageValues.MasterFileName), access, token);
			IMasterUnitOfWork unit = _factory.CreateMaster(key);
			SystemConfig system = (await unit.SystemConfigRepo.GetAll(token)).Single();
			if (system.OwnerKey != _registry.GetOwnerKey() || system.MasterDatasetKey != key)
			{
				throw MasterKeyHelper.Unavailable();
			}
			LocalRegistration? existing = await unit.LocalRegistrationRepo.GetByLocalDatasetKey(local, token);
			if (register == (existing is not null))
			{
				return system.CurrentRevision;
			}
			if (register)
			{
				unit.LocalRegistrationRepo.Add(Registration(local));
			}
			else
			{
				unit.LocalRegistrationRepo.Remove(existing!);
			}
			await unit.SaveChanges(token);
			await _registry.Cleanup(
				unit,
				null,
				token);
			await _backup.CreateSnapshot(key, token);
			await _storage.UploadMaster(key, Path.Combine(directory, MasterStorageNames.SnapshotFile(system.CurrentRevision)), access, token);
			return system.CurrentRevision;
		}
		finally
		{
			await _factory.CloseMaster(key);
			_storage.Close(directory);
		}
	}

	public async Task DeleteMaster(string masterDatasetKey, CancellationToken cancellationToken = default)
	{
		await using IStorageLock lease = await _registry.Acquire(masterDatasetKey, cancellationToken);
		Owner owner = await _registry.FindOwner(cancellationToken) ?? throw MasterKeyHelper.Unavailable();
		Guid id = MasterKeyHelper.Parse(masterDatasetKey);
		if (!await _admin.DeletedMasterRepo.Exists(
			owner.Id,
			id,
			cancellationToken))
		{
			await using IUnitOfWorkTransaction transaction = await _admin.BeginTransaction(cancellationToken);
			if (!await _admin.MasterRepo.Delete(
				owner.Id,
				id,
				cancellationToken))
			{
				throw MasterKeyHelper.Unavailable();
			}
			_admin.DeletedMasterRepo.Add(new DeletedMaster { Id = id, OwnerId = owner.Id });
			await _admin.SaveChanges(cancellationToken);
			await _admin.CommitTransaction(transaction, cancellationToken);
		}
		await _registry.Reclaim(masterDatasetKey, lease);
	}
}
