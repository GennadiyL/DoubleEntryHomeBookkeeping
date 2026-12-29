using Administration.DataAccess.Contracts;
using Business.Models.Entities.Administration;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace UnitTests.EntityFramework.SqLite.Synchronization;

/// <summary>
/// Reproduces concurrent first publication against the SQLite test registry.
/// The service has already observed an absent Owner when its first save begins.
/// A separate unit commits the winning Owner and an unfinished Master first.
/// The service then encounters the actual unique constraint on the Owner key.
/// Only Owner inserts trigger the competing write.
/// The competing context runs without this interceptor.
/// The fixture owns both scopes and verifies the resulting publication.
/// </summary>
internal sealed class ConcurrentOwnerInsertInterceptor : SaveChangesInterceptor
{
	private readonly IAdministrationUnitOfWork _registry;
	private readonly Owner _owner;
	private readonly MasterEntity _unfinished;

	public ConcurrentOwnerInsertInterceptor(
		IAdministrationUnitOfWork registry,
		Owner owner,
		MasterEntity unfinished)
	{
		_registry = registry;
		_owner = owner;
		_unfinished = unfinished;
	}

	public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
		DbContextEventData eventData,
		InterceptionResult<int> result,
		CancellationToken cancellationToken = default)
	{
		if (eventData.Context!.ChangeTracker.Entries<Owner>().Any())
		{
			_registry.OwnerRepo.Add(_owner);
			_registry.MasterRepo.Add(_unfinished);
			await _registry.SaveChanges(cancellationToken);
		}
		return result;
	}
}
