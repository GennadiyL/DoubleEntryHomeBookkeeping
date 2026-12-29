using Business.Models.Entities.Config;
using Business.Models.Entities.Synchronizations;
using DataAccess.Contracts;
using DataAccess.EntityFramework.Utils;
using DataAccess.Contracts.Commands;
using DataAccess.Core.EntityFramework.Contracts;
using DataAccess.EntityFramework.SqLite.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace DataAccess.EntityFramework.SqLite.Commands;

/// <summary>
/// Prepares the downloaded Candidate database through its factory-owned context.
/// Runs after the caller validates the downloaded database.
/// Replaces Local-only configuration and synchronization recovery JSON.
/// Removes deletion markers and rebuilds balances in the same Candidate transaction.
/// Repository writes and SQL use the same Candidate connection.
/// The caller decides which pending batches are confirmed.
/// This command neither installs files nor closes units of work.
/// Failure leaves activation to the caller's rollback and cleanup.
/// </summary>
internal sealed class PrepareCandidateCommand : IPrepareCandidateCommand
{
	private readonly IUnitOfWorkFactory _factory;

	public PrepareCandidateCommand(IUnitOfWorkFactory factory) => _factory = factory;

	[Obsolete("Use Prepare with an explicit candidate unit of work.")]
	public Task Prepare(
		LocalConfig configuration,
		LocalJson pending,
		CancellationToken cancellationToken = default) =>
		Prepare(
			_factory.CreateCandidate(),
			configuration,
			pending,
			cancellationToken);

	public async Task Prepare(
		IAppUnitOfWork candidate,
		LocalConfig configuration,
		LocalJson pending,
		CancellationToken cancellationToken = default)
	{
		IEntityFrameworkUnitOfWork unit = (IEntityFrameworkUnitOfWork)candidate;
		DbContext context = unit.Database.GetService<ICurrentDbContext>().Context;
		if (unit.Database.CurrentTransaction is null)
		{
			throw new InvalidOperationException("Candidate preparation requires a transaction.");
		}
		await unit.Database.ExecuteSqlRawAsync("DELETE FROM LocalRegistration;", cancellationToken);
		await TrackingSql.Purge(
			unit.Database,
			long.MaxValue,
			cancellationToken);
		await context.Set<LocalConfig>().ExecuteDeleteAsync(cancellationToken);
		await context.Set<LocalJson>().ExecuteDeleteAsync(cancellationToken);
		candidate.LocalConfigRepo.Add(configuration);
		candidate.LocalJsonRepo.Add(pending);
		await candidate.SaveChanges(cancellationToken);
		foreach (Business.Models.Entities.Account account in await candidate.AccountRepo.GetAll(cancellationToken))
		{
			await CumulativeAmountSql.Execute(
				unit.Database,
				account.Id,
				null,
				0m,
				cancellationToken);
		}
	}
}
