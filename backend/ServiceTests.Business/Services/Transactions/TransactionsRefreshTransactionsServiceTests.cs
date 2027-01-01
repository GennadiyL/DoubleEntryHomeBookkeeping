using Business.Contracts.Services.Transactions;
using Business.Models.Exceptions;
using DataAccess.Contracts.Dtos;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Checks refresh of an existing filtered selection.
/// Only distinct displayed identities are requested.
/// Missing rows are reported once and competing filters are rejected.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsRefreshTransactionsServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task DeduplicatesSelectionAndReportsMissingIdsOnce()
	{
		Guid removed = Guid.NewGuid();
		TransactionRefreshParam input = new() { Date = Day, AccountId = Cash.Id };
		input.TransactionIds.AddRange([Row.Id, removed, removed]);
		TransactionRefreshInfo result = await Service.RefreshTransactions(input);
		Assert.That(result.Transactions.Single().Id, Is.EqualTo(Row.Id));
		Assert.That(result.RemovedTransactionIds, Is.EqualTo(new[] { removed }));
		await Unit.TransactionRepo.Received(1).Search(
			Arg.Is<TransactionSearch>(search => search.AccountId == Cash.Id && search.BeforeDateTime == End &&
				search.Ids != null && search.Ids.SequenceEqual(new[] { Row.Id, removed })),
			Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task MultipleFiltersAreRejectedBeforeQuerying()
	{
		TransactionRefreshParam input = new() { Date = Day, AccountId = Cash.Id, CategoryId = Category.Id };
		Assert.ThrowsAsync<InvalidElementException>(() => Service.RefreshTransactions(input));
		await AssertRejectedFilter();
	}
}
