using Business.Contracts.Services;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Cumulative;

/// <summary>
/// Verifies a full rebuild of cumulative amounts.
/// A single transaction covers all live accounts.
/// A failure during a later recalculation rolls back earlier work.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class CumulativeRebuildServiceTests : LedgerServiceTestsBase<ICumulativeService>
{
	[Test]
	public async Task RecalculatesLiveAccountsAndCommitsOnce()
	{
		Bank.DeleteRevision = 0;
		using CancellationTokenSource source = new();
		await Service.Rebuild(source.Token);
		await Cumulative.Received(1).Recalculate(Cash.Id, source.Token);
		await Cumulative.DidNotReceive().Recalculate(Bank.Id, Arg.Any<CancellationToken>());
		await Unit.Received(1).CommitTransaction(TransactionScope, source.Token);
	}

	[Test]
	public async Task FailureRollsBackAllAccounts()
	{
		Cumulative.Recalculate(Bank.Id, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());
		Assert.ThrowsAsync<InvalidOperationException>(() => Service.Rebuild());
		await Cumulative.Received(1).Recalculate(Cash.Id, Arg.Any<CancellationToken>());
		await Unit.Received(1).RollbackTransaction(TransactionScope, CancellationToken.None);
		await Unit.DidNotReceiveWithAnyArgs().CommitTransaction(default!, default);
	}
}
