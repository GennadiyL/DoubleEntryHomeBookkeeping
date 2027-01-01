using Business.Models.Entities;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Checks balance after amount rounding when adding a transfer.
/// An unbalanced transfer becomes a Draft.
/// Base currency entries require a unit rate.
/// A rejected entry rolls back the transaction.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsAddServiceTests : TransactionsServiceTestsBase
{
	[TestCase(12.004, TransactionState.Confirmed)]
	[TestCase(12.015, TransactionState.Draft)]
	public async Task BalanceAfterRoundingDeterminesState(double amount, TransactionState state)
	{
		Input.Entries[0].Amount = (decimal)amount;
		Guid id = await Service.Add(Input);
		Assert.That(id, Is.Not.EqualTo(Guid.Empty));
		Unit.TransactionRepo.Received(1).Add(Arg.Is<Transaction>(row =>
			row.Id == id && row.State == state && row.Entries.Count == 2 &&
			row.Entries[0].AccountId == Cash.Id && row.Entries[1].Position == 1));
		await Unit.Received(1).CommitTransaction(TransactionScope, Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task NonUnitBaseCurrencyRateRollsBackBeforeWrites()
	{
		Input.Entries[0].Rate = 2m;
		Assert.ThrowsAsync<InvalidElementException>(() => Service.Add(Input));
		Unit.TransactionRepo.DidNotReceiveWithAnyArgs().Add(default!);
		await Unit.Received(1).RollbackTransaction(TransactionScope, CancellationToken.None);
	}
}
