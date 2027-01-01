using Business.Models.Exceptions;
using DataAccess.Contracts.Dtos;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Verifies range deletion for the selected Category.
/// The date interval includes the entire last Local day.
/// A matching row is marked for deletion inside the transaction.
/// Invalid criteria must leave the ledger unchanged.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsDeleteTransactionsByCategoryServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task SameDayRangeSoftDeletesMatchingRows()
	{
		await Service.DeleteTransactionsByCategory(
			Category.Id,
			Day,
			Day);
		await AssertDeletion(new TransactionSearch { CategoryId = Category.Id });
	}

	[Test]
	public async Task DeletedCategoryCannotRemoveTransactions()
	{
		Category.DeleteRevision = 0;
		Assert.ThrowsAsync<InvalidElementException>(() => Service.DeleteTransactionsByCategory(
			Category.Id,
			Day,
			Day));
		await AssertRejectedFilter();
		await Unit.Received(1).RollbackTransaction(TransactionScope, CancellationToken.None);
	}
}
