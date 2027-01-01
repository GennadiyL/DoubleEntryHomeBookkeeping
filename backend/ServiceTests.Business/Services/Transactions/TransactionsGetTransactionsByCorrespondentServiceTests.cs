using Business.Models.Exceptions;
using DataAccess.Contracts.Dtos;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Checks transaction listing for the selected Correspondent.
/// The upper bound is the next Local midnight converted to UTC.
/// The extra row is reserved for detecting a truncated list.
/// Invalid input prevents repository searches.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsGetTransactionsByCorrespondentServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task ListUsesInclusiveDayAndFetchesOneExtraRow()
	{
		await AssertList(await Service.GetTransactionsByCorrespondent(Correspondent.Id, Day), new TransactionSearch { CorrespondentId = Correspondent.Id });
	}

	[Test]
	public async Task DeletedCorrespondentStopsTheSearch()
	{
		Correspondent.DeleteRevision = 0;
		Assert.ThrowsAsync<InvalidElementException>(() => Service.GetTransactionsByCorrespondent(Correspondent.Id, Day));
		await AssertRejectedFilter();
	}
}
