using Business.Contracts.Services;
using Business.Contracts.Services.Transactions;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Enums;
using DataAccess.Contracts.Dtos;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Transactions;

/// <summary>
/// Provides a confirmed transfer and its matching editor input.
/// The stored entries are intentionally returned in reverse position order.
/// The fixture exposes distinct account and classification identities.
/// The business module performs real validation, mapping and recalculation.
/// Date boundaries follow the selected Local calendar day.
/// Common assertions verify full search criteria and commit behavior.
/// </summary>
public abstract class TransactionsServiceTestsBase : LedgerServiceTestsBase<ITransactionService>
{
	protected static readonly DateOnly Day = new(2025, 3, 5);
	protected static DateTime Start => Day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();
	protected static DateTime End => Day.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();
	protected Transaction Row { get; private set; } = null!;
	protected TransactionParam Input { get; private set; } = null!;
	protected Category Category { get; private set; } = null!;
	protected Project Project { get; private set; } = null!;
	protected Correspondent Correspondent { get; private set; } = null!;

	[SetUp]
	public void SetUpTransactions()
	{
		SystemConfig config = new() { BaseCurrencyId = Currency.Id, AmountPrecision = 2, RatePrecision = 4 };
		Unit.SystemConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { config });
		Category = new Category { Id = Guid.NewGuid() };
		Project = new Project { Id = Guid.NewGuid() };
		Correspondent = new Correspondent { Id = Guid.NewGuid() };
		Unit.CategoryRepo.GetById(Category.Id, Arg.Any<CancellationToken>()).Returns(Category);
		Unit.ProjectRepo.GetById(Project.Id, Arg.Any<CancellationToken>()).Returns(Project);
		Unit.CorrespondentRepo.GetById(Correspondent.Id, Arg.Any<CancellationToken>()).Returns(Correspondent);
		Row = new Transaction
		{
			Id = Guid.NewGuid(),
			DateTime = Start.AddHours(12),
			State = TransactionState.Confirmed,
			Description = "Transfer",
			EditRevision = 3
		};
		Row.Entries.Add(new TransactionEntry
		{
			Id = Guid.NewGuid(), TransactionId = Row.Id, Transaction = Row,
			AccountId = Bank.Id, Account = Bank, Amount = -12m, Rate = 1m, Position = 1, CumulativeAmount = 8m
		});
		Row.Entries.Add(new TransactionEntry
		{
			Id = Guid.NewGuid(), TransactionId = Row.Id, Transaction = Row,
			AccountId = Cash.Id, Account = Cash, Amount = 12m, Rate = 1m, Position = 0, CumulativeAmount = 22m
		});
		Unit.TransactionRepo.GetById(Row.Id, Arg.Any<CancellationToken>()).Returns(Row);
		Unit.TransactionEntryRepo.GetByTransactionId(Row.Id, Arg.Any<CancellationToken>()).Returns(Row.Entries);
		Unit.TransactionRepo.Search(Arg.Any<TransactionSearch>(), Arg.Any<CancellationToken>()).Returns(new[] { Row });
		Input = new TransactionParam { DateTime = Row.DateTime, Description = Row.Description };
		Input.Entries.Add(new TransactionEntryParam { AccountId = Cash.Id, Amount = 12m, Rate = 1m });
		Input.Entries.Add(new TransactionEntryParam { AccountId = Bank.Id, Amount = -12m, Rate = 1m });
	}

	protected async Task AssertList(TransactionListInfo result, TransactionSearch filter)
	{
		Assert.That(result.Transactions.Single().Id, Is.EqualTo(Row.Id));
		Assert.That(result.LimitExceeded, Is.False);
		TransactionSearch expected = filter with { BeforeDateTime = End, MaximumCount = AppValues.MaxTransactionListCount + 1 };
		await Unit.TransactionRepo.Received(1).Search(expected, Arg.Any<CancellationToken>());
	}

	protected async Task AssertDeletion(TransactionSearch filter)
	{
		TransactionSearch expected = filter with { FromDateTime = Start, BeforeDateTime = End };
		await Unit.TransactionRepo.Received(1).Search(expected, Arg.Any<CancellationToken>());
		Assert.That(Row.DeleteRevision, Is.Zero);
		Unit.TransactionRepo.Received(1).Update(Row);
		await Unit.Received(1).CommitTransaction(TransactionScope, Arg.Any<CancellationToken>());
	}

	protected async Task AssertRejectedFilter()
	{
		await Unit.TransactionRepo.DidNotReceiveWithAnyArgs().Search(default!, default);
		await Unit.DidNotReceiveWithAnyArgs().SaveChanges(default);
	}
}
