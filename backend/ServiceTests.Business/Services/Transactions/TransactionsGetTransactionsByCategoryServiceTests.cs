using Business.Models.Exceptions;
using DataAccess.Contracts.Dtos;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Checks transaction listing for the selected Category.
/// The upper bound is the next Local midnight converted to UTC.
/// The extra row is reserved for detecting a truncated list.
/// Invalid input prevents repository searches.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsGetTransactionsByCategoryServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task ListUsesInclusiveDayAndFetchesOneExtraRow()
	{
		await AssertList(await Service.GetTransactionsByCategory(Category.Id, Day), new TransactionSearch { CategoryId = Category.Id });
	}

	[Test]
	public async Task DeletedCategoryStopsTheSearch()
	{
		Category.DeleteRevision = 0;
		Assert.ThrowsAsync<InvalidElementException>(() => Service.GetTransactionsByCategory(Category.Id, Day));
		await AssertRejectedFilter();
	}
}
