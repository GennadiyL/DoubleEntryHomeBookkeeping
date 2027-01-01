using Business.Models.Entities;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Verifies soft deletion and cumulative amount maintenance.
/// Repeated account entries must trigger a single recalculation.
/// A failed recalculation prevents commit.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsDeleteServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task RecalculatesOnlyOncePerAccountAndPreservesEditRevision()
	{
		Row.Entries.Add(new TransactionEntry
		{
			Id = Guid.NewGuid(), TransactionId = Row.Id, Transaction = Row,
			AccountId = Bank.Id, Account = Bank, Position = 2, Rate = 1m, Amount = 1m
		});
		await Service.Delete(Row.Id);
		Assert.That(Row.DeleteRevision, Is.Zero);
		Assert.That(Row.EditRevision, Is.EqualTo(3));
		await Cumulative.Received(1).Recalculate(
			Bank.Id,
			Row.DateTime,
			0m,
			Arg.Any<CancellationToken>());
		await Unit.Received(1).CommitTransaction(TransactionScope, Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task RecalculationFailureRollsBackDeletion()
	{
		Cumulative.Recalculate(
			Cash.Id,
			Row.DateTime,
			0m,
			Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());
		Assert.ThrowsAsync<InvalidOperationException>(() => Service.Delete(Row.Id));
		await Unit.Received(1).RollbackTransaction(TransactionScope, CancellationToken.None);
		await Unit.DidNotReceiveWithAnyArgs().CommitTransaction(default!, default);
	}
}
