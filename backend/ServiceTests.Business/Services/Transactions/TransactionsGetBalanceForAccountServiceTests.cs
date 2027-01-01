using Business.Contracts.Services.Transactions;
using Business.Models.Entities;
using Business.Models.Enums;
using Business.Models.Exceptions;
using DataAccess.Contracts.Dtos;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Verifies a single account balance for repeated entries.
/// The final position supplies the running amount.
/// The base amount sums all matching entries.
/// Deleted accounts cannot be queried.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsGetBalanceForAccountServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task UsesLastPositionForRunningBalanceAndAllMatchingEntriesForBaseAmount()
	{
		Row.Entries.Add(new TransactionEntry
		{
			Id = Guid.NewGuid(), TransactionId = Row.Id, Transaction = Row,
			AccountId = Cash.Id, Account = Cash, Amount = -2m, Rate = 1m, Position = 2, CumulativeAmount = 20m
		});
		AccountBalanceInfo balance = await Service.GetBalanceForAccount(Cash.Id, Day);
		Assert.That(balance.Amount, Is.EqualTo(20m));
		Assert.That(balance.BaseAmount, Is.EqualTo(10m));
		await Unit.TransactionRepo.Received(1).Search(
			new TransactionSearch { AccountId = Cash.Id, BeforeDateTime = End, State = TransactionState.Confirmed },
			Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task DeletedAccountHasNoBalance()
	{
		Cash.DeleteRevision = 0;
		Assert.ThrowsAsync<ElementNotFoundException>(() => Service.GetBalanceForAccount(Cash.Id, Day));
		await AssertRejectedFilter();
	}
}
