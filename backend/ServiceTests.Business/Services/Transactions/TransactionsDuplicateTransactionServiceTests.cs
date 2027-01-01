using Business.Contracts.Services.Transactions;
using NSubstitute;
using NUnit.Framework;
using Tests.Common.Factories;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Verifies duplication of a confirmed transfer.
/// The editor receives fresh time and cleared running balances.
/// The original entries and the database remain unchanged.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsDuplicateTransactionServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task DuplicateUsesCurrentTimeAndClearsCumulativeAmountsWithoutSaving()
	{
		DuplicateTransactionInfo copy = await Service.DuplicateTransaction(Row.Id);
		Assert.That(copy.DateTime, Is.EqualTo(SharedMockFactory.DateTimeService.UtcNow));
		Assert.That(copy.Description, Is.EqualTo(Row.Description));
		Assert.That(copy.Entries.Select(entry => entry.Amount), Is.EqualTo(new[] { 12m, -12m }));
		Assert.That(copy.Entries.Select(entry => entry.CumulativeAmount), Is.All.Zero);
		Assert.That(Row.Entries[0].CumulativeAmount, Is.EqualTo(8m));
		await Unit.DidNotReceiveWithAnyArgs().SaveChanges(default);
	}
}
