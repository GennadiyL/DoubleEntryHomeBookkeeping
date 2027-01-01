using Business.Contracts.Services.Transactions;
using Business.Models.Entities;
using Business.Models.Exceptions;
using DataAccess.Contracts.Dtos;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Verifies lookup by a single transaction identity.
/// The returned entries follow position order and include editor labels.
/// A missing identity raises the public business exception.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class TransactionsGetByIdServiceTests : TransactionsServiceTestsBase
{
	[Test]
	public async Task ReturnsEntriesByPositionWithCurrencyLabels()
	{
		TransactionInfo result = await Service.GetById(Row.Id);
		await Unit.TransactionRepo.Received(1).Search(
			Arg.Is<TransactionSearch>(criteria => criteria.Ids != null && criteria.Ids.Single() == Row.Id),
			Arg.Any<CancellationToken>());
		Assert.That(result.DateTime.Kind, Is.EqualTo(DateTimeKind.Utc));
		Assert.That(result.Entries.Select(entry => entry.AccountId), Is.EqualTo(new[] { Cash.Id, Bank.Id }));
		Assert.That(result.Entries[0].CurrencyName, Is.EqualTo(Currency.Name));
	}

	[Test]
	public void MissingTransactionThrows()
	{
		Unit.TransactionRepo.Search(Arg.Any<TransactionSearch>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Transaction>());
		Assert.ThrowsAsync<ElementNotFoundException>(() => Service.GetById(Row.Id));
	}
}
