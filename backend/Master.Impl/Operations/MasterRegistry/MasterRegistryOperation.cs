using Administration.DataAccess.Contracts;
using Business.Models.Entities.Administration;
using Business.Models.Entities.Synchronizations;
using Business.Models.Enums;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using Exchange.Models.Setups;
using Master.Contracts.Services.Security;
using Master.Impl.Operations.MasterStorage;
using Master.Impl.Utils;
using Shared.Contracts;
using Shared.Contracts.Storage;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace Master.Impl.Operations.MasterRegistry;

/// <summary>Checks ownership and publication state under the same lease used for SQLite writes.</summary>
internal sealed class MasterRegistryOperation : IMasterRegistryOperation
{
	private readonly IAdministrationUnitOfWork _admin;
	private readonly IMasterOwnerContext _caller;
	private readonly ISharedContext _shared;
	private readonly IPurgeDeletedCommand _purge;
	private readonly IStorageProcessorFactory _processors;
	private readonly IStorageLockFactory _locks;

	public MasterRegistryOperation(
		IAdministrationUnitOfWork admin,
		IMasterOwnerContext caller,
		ISharedContext shared,
		IPurgeDeletedCommand purge,
		IStorageProcessorFactory processors,
		IStorageLockFactory locks)
	{
		_admin = admin;
		_caller = caller;
		_shared = shared;
		_purge = purge;
		_processors = processors;
		_locks = locks;
	}

	public async Task<MasterAccess> AcquireOwner(CancellationToken token)
	{
		string ownerKey = _caller.GetOwnerKey();
		MasterKeyHelper.Parse(ownerKey);
		IStorageLock lease = await _locks.Acquire($"locks/{ownerKey}.lock", token);
		return new MasterAccess(
			lease,
			ownerKey,
			token);
	}

	public Task<Owner?> FindOwner(MasterAccess access)
	{
		access.Token.ThrowIfCancellationRequested();
		return _admin.OwnerRepo.GetByOwnerKey(access.OwnerKey, access.Token);
	}

	public async Task<MasterEntity> Require(
		string key,
		string? originator,
		MasterAccess access)
	{
		Guid id = MasterKeyHelper.Parse(key);
		CancellationToken token = access.Token;
		Owner owner = await FindOwner(access) ?? throw MasterKeyHelper.Unavailable();
		MasterEntity? row = await _admin.MasterRepo.GetById(
			owner.Id,
			id,
			token);
		if (row is null)
		{
			if (await _admin.DeletedMasterRepo.Exists(
				owner.Id,
				id,
				token))
			{
				throw new MasterOperationException(MasterFailure.MasterDeleted, "The owner deleted this Master.");
			}
			throw MasterKeyHelper.Unavailable();
		}
		if (row.State is MasterState.Expired or MasterState.Purged)
		{
			throw row.OriginatorKey == originator ? MasterKeyHelper.Removed() : MasterKeyHelper.Unavailable();
		}
		if (row.State == MasterState.New)
		{
			throw MasterKeyHelper.Unavailable();
		}
		if (row.State == MasterState.Created && row.OriginatorKey != originator)
		{
			throw new MasterOperationException(MasterFailure.MasterNotActive, "Only the originator may bootstrap this Master.");
		}
		return row;
	}

	public async Task Contact(
		MasterEntity row,
		bool activate,
		CancellationToken token)
	{
		if (row.State != MasterState.Created)
		{
			return;
		}
		if (activate)
		{
			if (!await _admin.MasterRepo.Activate(
				row.OwnerId,
				row.Id,
				row.OriginatorKey,
				token))
			{
				throw MasterKeyHelper.Unavailable();
			}
		}
		else
		{
			await _admin.MasterRepo.RecordOriginatorContact(
				row.OwnerId,
				row.Id,
				row.OriginatorKey,
				_shared.DateTimeService.UtcNow,
				token);
		}
	}

	public async Task<(bool Registered, bool Changed)> Cleanup(
		IMasterUnitOfWork unit,
		string? submittingKey,
		CancellationToken token)
	{
		List<LocalRegistration> registrations = (await unit.LocalRegistrationRepo.GetAll(token)).ToList();
		bool changed = false;
		if (submittingKey is not null)
		{
			DateTime cutoff = _shared.DateTimeService.UtcNow.AddDays(-90);
			foreach (LocalRegistration expired in registrations.Where(item => (item.SyncDateTime ?? item.Registered) < cutoff).ToArray())
			{
				unit.LocalRegistrationRepo.Remove(expired);
				registrations.Remove(expired);
				changed = true;
			}
			await unit.SaveChanges(token);
		}
		long? through = registrations.Count == 0 ? long.MaxValue :
			registrations.Where(item => item.SyncDateTime.HasValue).Min(item => (long?)item.SyncRevision);
		if (through.HasValue)
		{
			changed |= await _purge.Purge(
				unit,
				through.Value,
				token) > 0;
		}
		return (registrations.Any(item => item.LocalDatasetKey == submittingKey), changed);
	}

	public async Task<bool> Reclaim(
		string key,
		MasterAccess access,
		long? keep = null)
	{
		CancellationToken token = access.OwnershipToken;
		try
		{
			token.ThrowIfCancellationRequested();
			IStorageProcessor processor = _processors.CreateProcessor();
			string prefix = MasterStorageNames.Directory(key) + "/snapshot_";
			foreach (string name in await processor.List(prefix + "*.db", token))
			{
				if (name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".db", StringComparison.Ordinal) &&
					long.TryParse(name[prefix.Length..^3], out long revision) && revision != keep)
				{
					await processor.Delete(
						name,
						null,
						token);
				}
			}
			if (keep is null)
			{
				await processor.Delete(
					MasterStorageNames.MasterRelativePath(key),
					null,
					token);
			}
			return true;
		}
		catch (Exception error)
		{
			_shared.LogService.Error("Master storage reclamation failed.", error);
			return false;
		}
	}
}
