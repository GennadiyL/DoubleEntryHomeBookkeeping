using Business.Contracts.Services.Transactions;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Exceptions;
using DataAccess.Contracts.Dtos;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Checks transaction listing for all accounts.
/// The upper bound is the next Local midnight converted to UTC.
/// The extra row is reserved for detecting a truncated list.
/// Invalid input prevents repository searches.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsGetTransactionsServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task ListUsesInclusiveDayAndFetchesOneExtraRow()
	{
		await AssertList(await Service.GetTransactions(Day), new TransactionSearch());
	}

	[Test]
	public async Task UnrepresentableDateStopsTheSearch()
	{
		Assert.ThrowsAsync<InvalidElementException>(() => Service.GetTransactions(DateOnly.MaxValue));
		await AssertRejectedFilter();
	}

	[Test]
	public async Task ExtraRowSignalsTruncationWithoutBeingDisplayed()
	{
		Transaction[] rows = Enumerable.Repeat(Row, AppValues.MaxTransactionListCount)
			.Append(new Transaction { Id = Guid.NewGuid() }).ToArray();
		Unit.TransactionRepo.Search(Arg.Any<TransactionSearch>(), Arg.Any<CancellationToken>()).Returns(rows);
		TransactionListInfo result = await Service.GetTransactions(Day);
		Assert.That(result.LimitExceeded, Is.True);
		Assert.That(result.Transactions, Has.Count.EqualTo(AppValues.MaxTransactionListCount));
		Assert.That(result.Transactions.Any(row => row.Id == rows[^1].Id), Is.False);
	}
}
