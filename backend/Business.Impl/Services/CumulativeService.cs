using Business.Contracts.Services;
using Business.Contracts.Utils.Merging;
using Business.Impl.Operations.Cumulative;
using Business.Models.Entities;
using DataAccess.Contracts;
using DataAccess.Core.Entities;

namespace Business.Impl.Services;

/// <summary>
/// Owns the outer transaction for complete cumulative rebuilding.
/// Enumerates live accounts and invokes the shared business operation.
/// All provider commands use the same unit-of-work scope.
/// Successful rebuilding commits once at the end of this function.
/// Failure rolls back every account updated by the action.
/// Rollback is attempted even when the caller cancels.
/// The service changes no synchronization metadata.
/// Snapshot installation remains the caller's responsibility.
/// </summary>
internal sealed class CumulativeService : ICumulativeService
{
	private readonly IUnitOfWorkFactory _unitOfWorkFactory;
	private readonly ICumulativeOperation _operation;

	public CumulativeService(IUnitOfWorkFactory unitOfWorkFactory, ICumulativeOperation operation)
	{
		_unitOfWorkFactory = unitOfWorkFactory;
		_operation = operation;
	}

	public async Task Rebuild(CancellationToken cancellationToken = default)
	{
		IUnitOfWorkTransaction transaction = await _unitOfWorkFactory.CreateLocal().BeginTransaction(cancellationToken);
		try
		{
			ICollection<Account> accounts = await _unitOfWorkFactory.CreateLocal().AccountRepo.GetAll(cancellationToken);
			foreach (Account account in accounts.Where(account => !account.IsDeleted()))
			{
				await _operation.Recalculate(account.Id, cancellationToken);
			}
			await _unitOfWorkFactory.CreateLocal().CommitTransaction(transaction, cancellationToken);
		}
		catch
		{
			await _unitOfWorkFactory.CreateLocal().RollbackTransaction(transaction, CancellationToken.None);
			throw;
		}
	}
}
