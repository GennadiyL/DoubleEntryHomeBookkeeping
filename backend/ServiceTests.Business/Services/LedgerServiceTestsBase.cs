using Business.Impl;
using Business.Models.Entities;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.Entities;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Shared.Impl;
using Tests.Common.DiConfigurations;

namespace ServiceTests.Business.Services;

/// <summary>
/// Resolves a public ledger service in a fresh production business scope.
/// Two live accounts use the same currency.
/// The Local unit of work controls repository results and transaction boundaries.
/// The cumulative command records recalculation requests without running SQL.
/// Shared test services provide a deterministic clock.
/// Each test disposes its own scope and provider.
/// </summary>
public abstract class LedgerServiceTestsBase<TService> where TService : class
{
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	protected TService Service { get; private set; } = null!;
	protected ILocalUnitOfWork Unit { get; private set; } = null!;
	protected ICumulativeAmountCommand Cumulative { get; private set; } = null!;
	protected IUnitOfWorkTransaction TransactionScope { get; private set; } = null!;
	protected Currency Currency { get; private set; } = null!;
	protected Account Cash { get; private set; } = null!;
	protected Account Bank { get; private set; } = null!;

	[SetUp]
	public void SetUp()
	{
		Unit = Substitute.For<ILocalUnitOfWork>();
		Cumulative = Substitute.For<ICumulativeAmountCommand>();
		TransactionScope = Substitute.For<IUnitOfWorkTransaction>();
		Unit.BeginTransaction(Arg.Any<CancellationToken>()).Returns(TransactionScope);
		IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
		factory.CreateLocal().Returns(Unit);
		Currency = new Currency { Id = Guid.NewGuid(), Code = "EUR", Name = "Euro", Symbol = "€", EnglishName = "Euro" };
		Cash = new Account { Id = Guid.NewGuid(), Name = "Cash", CurrencyId = Currency.Id, Currency = Currency };
		Bank = new Account { Id = Guid.NewGuid(), Name = "Bank", CurrencyId = Currency.Id, Currency = Currency };
		Unit.AccountRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { Cash, Bank });
		Unit.AccountRepo.GetById(Cash.Id, Arg.Any<CancellationToken>()).Returns(Cash);
		Unit.AccountRepo.GetById(Bank.Id, Arg.Any<CancellationToken>()).Returns(Bank);
		Unit.CurrencyRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { Currency });

		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddBusinessModule();
		services.AddSharedMockModule();
		services.AddScoped<IUnitOfWorkFactory>(_ => factory);
		services.AddScoped<ICumulativeAmountCommand>(_ => Cumulative);
		_provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
		_scope = _provider.CreateAsyncScope();
		Service = _scope.ServiceProvider.GetRequiredService<TService>();
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}
}
