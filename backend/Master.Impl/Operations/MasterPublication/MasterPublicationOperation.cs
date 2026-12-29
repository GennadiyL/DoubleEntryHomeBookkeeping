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
using Master.Impl.Operations.MasterRegistry;
using Master.Impl.Operations.MasterStorage;
using Shared.Contracts;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace Master.Impl.Operations.MasterPublication;

/// <summary>
/// Creates or resumes a publication from an authenticated owner's standalone backup.
/// Validates the originator and compares the edit time in the uploaded database.
/// Keeps local settings out of the Master and registers the originator at revision zero.
/// A New row identifies the private attempt until the complete database is available.
/// Replacing a Created predecessor and publishing its successor share a registry transaction.
/// Active publications are never replacement candidates.
/// The operation closes the working copy and leaves the caller's upload stream open.
/// </summary>
internal sealed class MasterPublicationOperation : IMasterPublicationOperation
{
	private readonly ISharedContext _shared;
	private readonly IAdministrationUnitOfWork _admin;
	private readonly IMasterRegistryOperation _registry;
	private readonly IUnitOfWorkFactory _factory;
	private readonly IResetSynchronizationCommand _reset;
	private readonly IValidateCandidateCommand _validator;
	private readonly ICreateSnapshotCommand _backup;
	private readonly IMasterStorageOperation _storage;

	public MasterPublicationOperation(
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

	public async Task<string> Run(
		Owner owner,
		CreateMasterParam param,
		MasterAccess access)
	{
		string key = Guid.NewGuid().ToString();
		string directory = WorkingDirectory(key);
		try
		{
			_shared.DirectoryService.CreateDirectory(directory);
			string path = Path.Combine(directory, StorageValues.MasterFileName);
			await using (FileStream destination = _shared.FileService.Open(
				path,
				FileMode.CreateNew,
				FileAccess.Write,
				FileShare.None))
			{
				await param.Snapshot.CopyToAsync(destination, access.Token);
			}
			IMasterUnitOfWork unit = _factory.CreateMaster(key);
			return await CreatePublication(
				unit,
				owner,
				param.LocalDatasetKey,
				access);
		}
		finally
		{
			await _factory.CloseMaster(key);
			_storage.Close(directory);
		}
	}

	private async Task<string> CreatePublication(
		IMasterUnitOfWork unit,
		Owner owner,
		string originator,
		MasterAccess access)
	{
		CancellationToken token = access.Token;
		await _validator.Validate(unit, token);
		LocalConfig local = (await unit.LocalConfigRepo.GetAll(token)).Single();
		SystemConfig system = (await unit.SystemConfigRepo.GetAll(token)).Single();
		if (local.LocalDatasetKey != originator ||
			system.OwnerKey is not null ||
			system.MasterDatasetKey is not null ||
			local.LastLocalEdit == default)
		{
			throw new InvalidDataException("A standalone snapshot of the originating Local is required.");
		}
		MasterEntity row = new()
		{
			Id = Guid.Parse(unit.MasterDatasetKey),
			OwnerId = owner.Id,
			OriginatorKey = originator,
			State = MasterState.New,
			LastOriginatorEdit = local.LastLocalEdit
		};
		await Reconcile(row, access);
		MasterEntity? old = await FindCreated(row, token);
		if (old is not null && old.LastOriginatorEdit >= row.LastOriginatorEdit)
		{
			return await Resume(
				old,
				row.LastOriginatorEdit,
				access);
		}

		await _reset.Reset(unit, token);
		system.OwnerKey = owner.OwnerKey;
		system.MasterDatasetKey = unit.MasterDatasetKey;
		system.CurrentRevision = 0;
		unit.SystemConfigRepo.Update(system);
		unit.LocalRegistrationRepo.Add(Registration(originator));
		await unit.SaveChanges(token);
		await _backup.CreateSnapshot(unit.MasterDatasetKey, token);
		return await StageAndPublish(
			row,
			old,
			access);
	}

	private async Task<MasterEntity?> FindCreated(MasterEntity row, CancellationToken token) =>
		(await _admin.MasterRepo.GetByOriginator(
			row.OwnerId,
			row.OriginatorKey,
			MasterState.Created,
			token)).SingleOrDefault();

	private async Task<string> Resume(
		MasterEntity old,
		DateTime edit,
		MasterAccess access)
	{
		string key = old.Id.ToString();
		MasterEntity current = await _registry.Require(
			key,
			old.OriginatorKey,
			access);
		if (current.State != MasterState.Created)
		{
			throw MasterKeyHelper.Unavailable();
		}
		if (current.LastOriginatorEdit > edit)
		{
			throw new MasterOperationException(MasterFailure.StaleCreation, "A newer publication exists.");
		}
		await _registry.Contact(
			current,
			false,
			access.Token);
		return key;
	}

	private async Task<string> StageAndPublish(
		MasterEntity row,
		MasterEntity? old,
		MasterAccess access)
	{
		CancellationToken token = access.Token;
		string key = row.Id.ToString();
		await Stage(row, token);
		try
		{
			MasterEntity? current = await FindCreated(row, token);
			if (old?.Id != current?.Id)
			{
				throw new MasterBusyException();
			}
			await _storage.PublishNew(
				key,
				Path.Combine(WorkingDirectory(key), MasterStorageNames.SnapshotFile(0)),
				null,
				token);
			await Publish(
				row,
				old,
				access);
			return key;
		}
		catch when (!access.OwnershipToken.IsCancellationRequested)
		{
			try
			{
				await DiscardAttempt(
					row,
					access,
					access.OwnershipToken);
			}
			catch (Exception cleanup)
			{
				_shared.LogService.Error("Failed to clean up the staged publication. The next Create will reconcile it.", cleanup);
			}
			throw;
		}
	}

	private async Task Stage(MasterEntity row, CancellationToken token)
	{
		_admin.MasterRepo.Add(row);
		try
		{
			await _admin.SaveChanges(token);
		}
		catch (Exception error) when (error is not OperationCanceledException)
		{
			IReadOnlyList<MasterEntity> staged = await _admin.MasterRepo.GetByOriginator(
				row.OwnerId,
				row.OriginatorKey,
				MasterState.New,
				token);
			if (staged.Any(other => other.Id != row.Id))
			{
				throw new MasterBusyException(error);
			}
			throw;
		}
	}

	private async Task Reconcile(MasterEntity row, MasterAccess access)
	{
		foreach (MasterEntity attempt in await _admin.MasterRepo.GetByOriginator(
			row.OwnerId,
			row.OriginatorKey,
			MasterState.New,
			access.Token))
		{
			await DiscardAttempt(
				attempt,
				access,
				access.Token);
		}
	}

	private async Task DiscardAttempt(
		MasterEntity attempt,
		MasterAccess access,
		CancellationToken token)
	{
		if (await _admin.MasterRepo.DeleteIfNew(
			attempt.OwnerId,
			attempt.Id,
			token) ||
			await _admin.MasterRepo.GetById(
				attempt.OwnerId,
				attempt.Id,
				token) is null)
		{
			await _registry.Reclaim(attempt.Id.ToString(), access);
		}
	}

	private async Task Publish(
		MasterEntity row,
		MasterEntity? old,
		MasterAccess access)
	{
		CancellationToken token = access.Token;
		token.ThrowIfCancellationRequested();
		await using (IUnitOfWorkTransaction transaction = await _admin.BeginTransaction(token))
		{
			if (old is not null &&
				!await _admin.MasterRepo.DeleteIfCreated(
					row.OwnerId,
					old.Id,
					null,
					token))
			{
				throw MasterKeyHelper.Unavailable();
			}
			if (!await _admin.MasterRepo.Publish(
				row.OwnerId,
				row.Id,
				Now,
				token))
			{
				throw MasterKeyHelper.Unavailable();
			}
			await _admin.CommitTransaction(transaction, token);
		}
		if (old is not null)
		{
			await _registry.Reclaim(old.Id.ToString(), access);
		}
	}

	private string WorkingDirectory(string key) =>
		Path.Combine(_shared.ConfigurationService.GetTempDirectory(), MasterStorageNames.Directory(key));

	private LocalRegistration Registration(string key) => new()
	{
		Id = Guid.NewGuid(),
		LocalDatasetKey = key,
		Registered = Now
	};
}
