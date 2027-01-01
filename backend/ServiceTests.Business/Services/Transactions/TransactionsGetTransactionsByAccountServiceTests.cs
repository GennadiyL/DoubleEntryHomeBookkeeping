using Business.Models.Exceptions;
using DataAccess.Contracts.Dtos;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Checks transaction listing for the selected Account.
/// The upper bound is the next Local midnight converted to UTC.
/// The extra row is reserved for detecting a truncated list.
/// Invalid input prevents repository searches.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsGetTransactionsByAccountServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task ListUsesInclusiveDayAndFetchesOneExtraRow()
	{
		await AssertList(await Service.GetTransactionsByAccount(Cash.Id, Day), new TransactionSearch { AccountId = Cash.Id });
	}

	[Test]
	public async Task DeletedAccountStopsTheSearch()
	{
		Cash.DeleteRevision = 0;
		Assert.ThrowsAsync<InvalidElementException>(() => Service.GetTransactionsByAccount(Cash.Id, Day));
		await AssertRejectedFilter();
	}
}
