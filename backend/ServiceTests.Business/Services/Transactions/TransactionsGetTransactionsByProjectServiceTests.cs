using Business.Models.Exceptions;
using DataAccess.Contracts.Dtos;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Checks transaction listing for the selected Project.
/// The upper bound is the next Local midnight converted to UTC.
/// The extra row is reserved for detecting a truncated list.
/// Invalid input prevents repository searches.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsGetTransactionsByProjectServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task ListUsesInclusiveDayAndFetchesOneExtraRow()
	{
		await AssertList(await Service.GetTransactionsByProject(Project.Id, Day), new TransactionSearch { ProjectId = Project.Id });
	}

	[Test]
	public async Task DeletedProjectStopsTheSearch()
	{
		Project.DeleteRevision = 0;
		Assert.ThrowsAsync<InvalidElementException>(() => Service.GetTransactionsByProject(Project.Id, Day));
		await AssertRejectedFilter();
	}
}
