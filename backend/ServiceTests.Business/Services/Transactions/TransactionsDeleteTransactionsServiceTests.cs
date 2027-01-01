using Business.Models.Entities;
using Business.Models.Exceptions;
using DataAccess.Contracts.Dtos;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Verifies range deletion for all accounts.
/// The date interval includes the entire last Local day.
/// A matching row is marked for deletion inside the transaction.
/// Invalid criteria must leave the ledger unchanged.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsDeleteTransactionsServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task SameDayRangeSoftDeletesMatchingRows()
	{
		await Service.DeleteTransactions(Day, Day);
		await AssertDeletion(new TransactionSearch());
	}

	[Test]
	public async Task ReversedRangeCannotRemoveTransactions()
	{
		Assert.ThrowsAsync<InvalidElementException>(() => Service.DeleteTransactions(Day, Day.AddDays(-1)));
		await AssertRejectedFilter();
		await Unit.DidNotReceiveWithAnyArgs().BeginTransaction(default);
	}

	[Test]
	public async Task EmptyRangeDoesNotCommitOrRecalculate()
	{
		Unit.TransactionRepo.Search(Arg.Any<TransactionSearch>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Transaction>());
		await Service.DeleteTransactions(Day, Day.AddDays(1));
		await Unit.Received(1).RollbackTransaction(TransactionScope, CancellationToken.None);
		await Unit.DidNotReceiveWithAnyArgs().SaveChanges(default);
		Assert.That(Cumulative.ReceivedCalls(), Is.Empty);
	}
}
