using Business.Models.Entities;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Verifies entry replacement and change tracking.
/// Both old and new timestamps affect cumulative amounts.
/// A removed account must be recalculated from the earlier timestamp.
/// Deleted transactions cannot be edited.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsUpdateServiceTests : TransactionsServiceTestsBase
{
	[TestCase(-1)]
	[TestCase(1)]
	public async Task RecalculatesRemovedAccountsFromEarlierTimestamp(int days)
	{
		DateTime original = Row.DateTime;
		List<TransactionEntry> previous = Row.Entries;
		Input.DateTime = original.AddDays(days);
		Input.Entries.RemoveAt(1);
		DateTime boundary = days < 0 ? Input.DateTime : original;
		Unit.TransactionEntryRepo.GetPrevious(
			Bank.Id,
			boundary,
			Arg.Any<CancellationToken>()).Returns(18m);
		await Service.Update(Row.Id, Input);
		Assert.That(Row.State, Is.EqualTo(TransactionState.Draft));
		Assert.That(Row.EditRevision, Is.EqualTo(3));
		Assert.That(Row.ModificationType, Is.EqualTo(ModificationType.Content));
		await Unit.TransactionEntryRepo.Received(1).RemoveRange(previous, Arg.Any<CancellationToken>());
		await Cumulative.Received(1).Recalculate(
			Bank.Id,
			boundary,
			18m,
			Arg.Any<CancellationToken>());
		await Unit.Received(1).CommitTransaction(TransactionScope, Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task DeletedTransactionCannotBeEdited()
	{
		Row.DeleteRevision = 0;
		Assert.ThrowsAsync<ElementNotFoundException>(() => Service.Update(Row.Id, Input));
		await Unit.DidNotReceiveWithAnyArgs().SaveChanges(default);
		await Unit.Received(1).RollbackTransaction(TransactionScope, CancellationToken.None);
	}
}
