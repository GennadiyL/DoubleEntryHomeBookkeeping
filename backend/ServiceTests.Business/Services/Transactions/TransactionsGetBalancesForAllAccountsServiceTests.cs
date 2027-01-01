using Business.Contracts.Services.Transactions;
using Business.Models.Entities;
using Business.Models.Enums;
using DataAccess.Contracts.Dtos;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Checks the balance overview for live accounts.
/// Accounts without entries remain visible with a zero balance.
/// Only confirmed transactions through the selected day contribute.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsGetBalancesForAllAccountsServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task ExcludesDeletedAccountsButRetainsZeroBalances()
	{
		Bank.DeleteRevision = 0;
		Account unused = new() { Id = Guid.NewGuid(), CurrencyId = Currency.Id, Currency = Currency };
		Unit.AccountRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { Cash, Bank, unused });
		List<AccountBalanceInfo> balances = await Service.GetBalancesForAllAccounts(Day);
		Assert.That(balances.Select(balance => balance.AccountId), Is.EquivalentTo(new[] { Cash.Id, unused.Id }));
		Assert.That(balances.Single(balance => balance.AccountId == unused.Id).Amount, Is.Zero);
		Assert.That(balances.Single(balance => balance.AccountId == Cash.Id).Amount, Is.EqualTo(22m));
		await Unit.TransactionRepo.Received(1).Search(
			new TransactionSearch { BeforeDateTime = End, State = TransactionState.Confirmed },
			Arg.Any<CancellationToken>());
	}
}
