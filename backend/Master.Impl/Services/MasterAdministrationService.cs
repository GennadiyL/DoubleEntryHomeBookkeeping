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
using Exchange.Models.Setups;
using Master.Impl.Utils;
using Master.Contracts.Services;
using Master.Impl.Operations.MasterPublication;
using Master.Impl.Operations.MasterRegistry;
using Master.Impl.Operations.MasterStorage;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace Master.Impl.Services;

/// <summary>Publishes private SQLite datasets and coordinates their administrative lifecycle.</summary>
internal sealed class MasterAdministrationService : IMasterAdministrationService
{
	private readonly ISharedContext _shared;
	private readonly IAdministrationUnitOfWork _admin;
	private readonly IMasterRegistryOperation _registry;
	private readonly IUnitOfWorkFactory _factory;
	private readonly IMasterPublicationOperation _publication;
	private readonly ICreateSnapshotCommand _backup;
	private readonly IMasterStorageOperation _storage;
	private readonly IServiceScopeFactory _scopes;

	public MasterAdministrationService(
		ISharedContext shared,
		IAdministrationUnitOfWork admin,
		IMasterRegistryOperation registry,
		IUnitOfWorkFactory factory,
		IMasterPublicationOperation publication,
		ICreateSnapshotCommand backup,
		IMasterStorageOperation storage,
		IServiceScopeFactory scopes)
	{
		_shared = shared;
		_admin = admin;
		_registry = registry;
		_factory = factory;
		_publication = publication;
		_backup = backup;
		_storage = storage;
		_scopes = scopes;
	}

	private DateTime Now => _shared.DateTimeService.UtcNow;

	public async Task<IReadOnlyList<MasterPublicInfo>> ListMasters(CancellationToken cancellationToken = default)
	{
		await using MasterAccess access = await _registry.AcquireOwner(cancellationToken);
		Owner? owner = await _registry.FindOwner(access);
		if (owner is null)
		{
			return [];
		}
		await Expire(owner.Id, access);
		IReadOnlyList<MasterEntity> pending = await _admin.MasterRepo.GetByOwner(
			owner.Id,
			MasterState.Created,
			access.Token);
		IReadOnlyList<MasterEntity> active = await _admin.MasterRepo.GetByOwner(
			owner.Id,
			MasterState.Active,
			access.Token);
		return active.Concat(pending).DistinctBy(row => row.Id).Select(row => new MasterPublicInfo
		{
			MasterDatasetKey = row.Id.ToString(),
			State = row.State == MasterState.Created ? MasterPublicState.Created : MasterPublicState.Active
		}).ToList();
	}

	private async Task Expire(Guid owner, MasterAccess access)
	{
		DateTime cutoff = Now.AddDays(-3);
		foreach (MasterEntity row in await _admin.MasterRepo.GetByOwner(
			owner,
			MasterState.Expired,
			access.Token))
		{
			await PurgeExpired(row, access);
		}
		foreach (MasterEntity row in await _admin.MasterRepo.GetByOwner(
			owner,
			MasterState.Created,
			access.Token))
		{
			if (row.LastOriginatorContact <= cutoff &&
				await _admin.MasterRepo.ExpireIfCreated(
					owner,
					row.Id,
					cutoff,
					access.Token))
			{
				await PurgeExpired(row, access);
			}
		}
	}

	private async Task PurgeExpired(MasterEntity row, MasterAccess access)
	{
		access.Token.ThrowIfCancellationRequested();
		if (await _registry.Reclaim(row.Id.ToString(), access))
		{
			await _admin.MasterRepo.MarkPurgedIfExpired(
				row.OwnerId,
				row.Id,
				access.Token);
		}
	}

	private async Task<Owner> GetOrCreateOwner(MasterAccess access)
	{
		Owner? existing = await _registry.FindOwner(access);
		if (existing is not null)
		{
			return existing;
		}

		Owner owner = new() { Id = Guid.NewGuid(), OwnerKey = access.OwnerKey };
		await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
		IAdministrationUnitOfWork insert = scope.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>();
		insert.OwnerRepo.Add(owner);
		try
		{
			await insert.SaveChanges(access.Token);
			return owner;
		}
		catch (Exception error) when (error is not OperationCanceledException)
		{
			Owner? winner = await _registry.FindOwner(access);
			if (winner is null)
			{
				throw;
			}
			return winner;
		}
	}

	public async Task<string> CreateMaster(CreateMasterParam param, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(param);
		MasterKeyHelper.Parse(param.LocalDatasetKey);
		await using MasterAccess access = await _registry.AcquireOwner(cancellationToken);
		Owner owner = await GetOrCreateOwner(access);
		await Expire(owner.Id, access);
		return await _publication.Run(
			owner,
			param,
			access);
	}

	private string WorkingDirectory(string key) =>
		Path.Combine(_shared.ConfigurationService.GetTempDirectory(), MasterStorageNames.Directory(key));

	private LocalRegistration Registration(string key) =>
		new() { Id = Guid.NewGuid(), LocalDatasetKey = key, Registered = Now };

	public Task<long> RegisterLocal(string masterDatasetKey, string localDatasetKey, CancellationToken cancellationToken = default) =>
		ChangeRegistration(masterDatasetKey, localDatasetKey, true, cancellationToken);

	public Task UnregisterLocal(string masterDatasetKey, string localDatasetKey, CancellationToken cancellationToken = default) =>
		ChangeRegistration(masterDatasetKey, localDatasetKey, false, cancellationToken);

	private async Task<long> ChangeRegistration(
		string key,
		string local,
		bool register,
		CancellationToken cancellationToken)
	{
		MasterKeyHelper.Parse(local);
		await using MasterAccess access = await _registry.AcquireOwner(cancellationToken);
		CancellationToken token = access.Token;
		await _registry.Require(
			key,
			register ? null : local,
			access);
		string directory = WorkingDirectory(key);
		try
		{
			await _storage.DownloadMaster(
				key,
				Path.Combine(directory, StorageValues.MasterFileName),
				token);
			IMasterUnitOfWork unit = _factory.CreateMaster(key);
			int version = await unit.GetSchemaVersion(token);
			if (version != StorageValues.SchemaVersion)
			{
				throw new IncompatibleSchemaException(StorageValues.SchemaVersion, version);
			}
			SystemConfig system = (await unit.SystemConfigRepo.GetAll(token)).Single();
			if (system.OwnerKey != access.OwnerKey || system.MasterDatasetKey != key)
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
			await _storage.UploadMaster(
				key,
				Path.Combine(directory, MasterStorageNames.SnapshotFile(system.CurrentRevision)),
				token);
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
		await using MasterAccess access = await _registry.AcquireOwner(cancellationToken);
		Owner owner = await _registry.FindOwner(access) ?? throw MasterKeyHelper.Unavailable();
		Guid id = MasterKeyHelper.Parse(masterDatasetKey);
		if (await _admin.DeletedMasterRepo.Exists(
			owner.Id,
			id,
			access.Token))
		{
			await _registry.Reclaim(masterDatasetKey, access);
			return;
		}
		MasterEntity? row = await _admin.MasterRepo.GetById(
			owner.Id,
			id,
			access.Token);
		if (row is null || row.State is not (MasterState.Created or MasterState.Active))
		{
			throw MasterKeyHelper.Unavailable();
		}
		await using (IUnitOfWorkTransaction transaction = await _admin.BeginTransaction(access.Token))
		{
			if (!await _admin.MasterRepo.Delete(
				owner.Id,
				id,
				access.Token))
			{
				throw MasterKeyHelper.Unavailable();
			}
			_admin.DeletedMasterRepo.Add(new DeletedMaster { Id = id, OwnerId = owner.Id });
			await _admin.SaveChanges(access.Token);
			await _admin.CommitTransaction(transaction, access.Token);
		}
		await _registry.Reclaim(masterDatasetKey, access);
	}
}
