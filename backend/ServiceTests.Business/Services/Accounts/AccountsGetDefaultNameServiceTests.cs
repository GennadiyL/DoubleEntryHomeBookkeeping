using Business.Contracts.Services;
using Business.Impl;
using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Enums;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Shared.Impl;
using Tests.Common.DiConfigurations;

namespace ServiceTests.Business.Services.Accounts;

/// <summary>
/// Verifies currency-aware account-name generation through the service contract.
/// Uses production Business registration with substituted persistence.
/// Naming settings are read again for each preview operation.
/// Currency codes form a suffix without an intervening separator.
/// Missing classification slots retain their configured separators.
/// Both base and foreign currencies follow the same naming rules.
/// Invalid required currencies fail without writing any persistent data.
/// Disabled currency naming does not require or resolve a currency.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class AccountsGetDefaultNameServiceTests
{
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private ILocalUnitOfWork _unit = null!;
	private IAccountService _service = null!;
	private LocalConfig _config = null!;
	private Currency _currency = null!;

	private Category _category = null!;
	private Correspondent _correspondent = null!;
	private Project _project = null!;

	[SetUp]
	public void SetUp()
	{
		_unit = Substitute.For<ILocalUnitOfWork>();
		_config = new LocalConfig { AccountNameAddCurrency = true };
		_currency = new Currency { Id = Guid.NewGuid(), EnglishName = "Ukrainian Hryvnia", Code = "UAH", Name = "Hryvnia", Symbol = "₴" };
		_unit.LocalConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<LocalConfig> { _config });
		_unit.CurrencyRepo.GetById(_currency.Id, Arg.Any<CancellationToken>()).Returns(_currency);
		_category = new Category { Id = Guid.NewGuid(), Name = "Cat" };
		_correspondent = new Correspondent { Id = Guid.NewGuid(), Name = "Corr" };
		_project = new Project { Id = Guid.NewGuid(), Name = "Proj" };
		_unit.CategoryRepo.GetById(_category.Id, Arg.Any<CancellationToken>()).Returns(_category);
		_unit.CorrespondentRepo.GetById(_correspondent.Id, Arg.Any<CancellationToken>()).Returns(_correspondent);
		_unit.ProjectRepo.GetById(_project.Id, Arg.Any<CancellationToken>()).Returns(_project);
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddBusinessModule();
		services.AddSharedMockModule();
		IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
		factory.CreateLocal().Returns(_unit);
		services.AddScoped<IUnitOfWorkFactory>(_ => factory);
		services.AddScoped<ICumulativeAmountCommand>(_ => Substitute.For<ICumulativeAmountCommand>());
		_provider = services.BuildServiceProvider(true);
		_scope = _provider.CreateAsyncScope();
		_service = _scope.ServiceProvider.GetRequiredService<IAccountService>();
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	[TestCase("UAH", "/", "//(UAH)")]
	[TestCase("USD", "|", "||(USD)")]
	[TestCase("EUR", "/", "//(EUR)")]
	public async Task GetDefaultName_EmptySlots_UsesCodeSuffix(string code, string separator, string expected)
	{
		_currency.Code = code;
		_config.AccountNameSeparator = separator;
		using CancellationTokenSource source = new();

		Assert.That(await _service.GetDefaultName(null, null, null, _currency.Id, source.Token), Is.EqualTo(expected));
		await _unit.CurrencyRepo.Received(1).GetById(_currency.Id, source.Token);
		await _unit.DidNotReceiveWithAnyArgs().SaveChanges(default);
	}

	[Test]
	public async Task GetDefaultName_ReadsCurrentOrderNamesAndFlag()
	{
		Correspondent correspondent = new() { Id = Guid.NewGuid(), Name = "Store" };
		Category category = new() { Id = Guid.NewGuid(), Name = "Food" };
		Project project = new() { Id = Guid.NewGuid(), Name = "Life" };
		_unit.CorrespondentRepo.GetById(correspondent.Id, Arg.Any<CancellationToken>()).Returns(correspondent);
		_unit.CategoryRepo.GetById(category.Id, Arg.Any<CancellationToken>()).Returns(category);
		_unit.ProjectRepo.GetById(project.Id, Arg.Any<CancellationToken>()).Returns(project);

		Assert.That(await _service.GetDefaultName(correspondent.Id, category.Id, project.Id, _currency.Id), Is.EqualTo("Store/Food/Life(UAH)"));
		_config.AccountNameOrder = AccountNameOrder.ProjectCategoryCorrespondent;
		Assert.That(await _service.GetDefaultName(correspondent.Id, category.Id, project.Id, _currency.Id), Is.EqualTo("Life/Food/Store(UAH)"));
		_config.AccountNameAddCurrency = false;
		Assert.That(await _service.GetDefaultName(correspondent.Id, category.Id, project.Id, null), Is.EqualTo("Life/Food/Store"));
		await _unit.DidNotReceiveWithAnyArgs().SaveChanges(default);
	}

	[TestCase(false)]
	[TestCase(true)]
	public void GetDefaultName_MissingRequiredCurrency_Rejects(bool empty)
	{
		Assert.ThrowsAsync<InvalidCurrencyException>(async () => await _service.GetDefaultName(null, null, null, empty ? Guid.Empty : null));
		_unit.DidNotReceiveWithAnyArgs().SaveChanges(default);
	}

	[TestCase(false)]
	[TestCase(true)]
	public void GetDefaultName_UnknownOrDeletedCurrency_Rejects(bool deleted)
	{
		if (deleted) { _currency.DeleteRevision = 0; }
		else { _unit.CurrencyRepo.GetById(_currency.Id, Arg.Any<CancellationToken>()).Returns((Currency?)null); }
		Assert.ThrowsAsync<CurrencyNotFoundException>(async () => await _service.GetDefaultName(null, null, null, _currency.Id));
		_unit.DidNotReceiveWithAnyArgs().SaveChanges(default);
	}

	[Test]
	public async Task GetDefaultName_FlagOff_DoesNotResolveCurrency()
	{
		_config.AccountNameAddCurrency = false;
		Assert.That(await _service.GetDefaultName(null, null, null, Guid.NewGuid()), Is.EqualTo("//"));
		Assert.That(await _service.GetDefaultName(null, null, null, null), Is.EqualTo("//"));
		await _unit.CurrencyRepo.DidNotReceiveWithAnyArgs().GetById(default, default);
	}

	[TestCase(AccountNameOrder.CorrespondentCategoryProject, "Corr/Cat/Proj")]
	[TestCase(AccountNameOrder.CorrespondentProjectCategory, "Corr/Proj/Cat")]
	[TestCase(AccountNameOrder.CategoryCorrespondentProject, "Cat/Corr/Proj")]
	[TestCase(AccountNameOrder.CategoryProjectCorrespondent, "Cat/Proj/Corr")]
	[TestCase(AccountNameOrder.ProjectCorrespondentCategory, "Proj/Corr/Cat")]
	[TestCase(AccountNameOrder.ProjectCategoryCorrespondent, "Proj/Cat/Corr")]
	public async Task GetDefaultName_AllOrders_UsesCurrentClassificationNames(AccountNameOrder order, string expected)
	{
		_config.AccountNameAddCurrency = false;
		_config.AccountNameOrder = order;

		string name = await _service.GetDefaultName(_correspondent.Id, _category.Id, _project.Id, null);

		Assert.That(name, Is.EqualTo(expected));
		AssertNoWrites();
	}

	[TestCase(false, false, false, "//")]
	[TestCase(true, false, false, "Corr//")]
	[TestCase(false, true, false, "/Cat/")]
	[TestCase(false, false, true, "//Proj")]
	[TestCase(true, true, false, "Corr/Cat/")]
	[TestCase(true, false, true, "Corr//Proj")]
	[TestCase(false, true, true, "/Cat/Proj")]
	public async Task GetDefaultName_AbsentSlots_RetainsSeparators(bool correspondent, bool category, bool project, string expected)
	{
		_config.AccountNameAddCurrency = false;
		string name = await _service.GetDefaultName(correspondent ? _correspondent.Id : null,
			category ? _category.Id : null, project ? _project.Id : null, null);

		Assert.That(name, Is.EqualTo(expected));
		AssertNoWrites();
	}

	[Test]
	public async Task GetDefaultName_UsesCurrentSeparatorAndRenamedClassifications()
	{
		_config.AccountNameAddCurrency = false;
		_config.AccountNameSeparator = "|";
		_category.Name = "Renamed";

		Assert.That(await _service.GetDefaultName(null, _category.Id, null, null), Is.EqualTo("|Renamed|"));

		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void GetDefaultName_MissingOrInvalidSettings_Fails(bool invalid)
	{
		_config.AccountNameAddCurrency = false;
		if (invalid) { _config.AccountNameOrder = AccountNameOrder.Undefined; }
		else { _unit.LocalConfigRepo.GetAll().Returns(new List<LocalConfig>()); }

		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.GetDefaultName(null, null, null, null));

		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void GetDefaultName_InvalidClassification_Rejects(bool deleted)
	{
		_config.AccountNameAddCurrency = false;
		if (deleted) { _category.DeleteRevision = 0; }
		else { _unit.CategoryRepo.GetById(_category.Id).Returns((Category?)null); }

		Assert.ThrowsAsync<ElementNotFoundException>(async () => await _service.GetDefaultName(null, _category.Id, null, null));

		AssertNoWrites();
	}

	[Test]
	public async Task GetDefaultName_ForwardCancellationToRepositories()
	{
		_config.AccountNameAddCurrency = false;
		using CancellationTokenSource cancellation = new();
		CancellationToken token = cancellation.Token;

		await _service.GetDefaultName(_correspondent.Id, _category.Id, _project.Id, null, token);

		await _unit.LocalConfigRepo.Received(1).GetAll(token);
		await _unit.CategoryRepo.Received(1).GetById(_category.Id, token);
		await _unit.CorrespondentRepo.Received(1).GetById(_correspondent.Id, token);
		await _unit.ProjectRepo.Received(1).GetById(_project.Id, token);
		AssertNoWrites();
	}

	private void AssertNoWrites()
	{
		_unit.AccountRepo.DidNotReceive().Add(Arg.Any<Account>());
		_unit.AccountRepo.DidNotReceive().Update(Arg.Any<Account>());
		_unit.SystemConfigRepo.DidNotReceive().Update(Arg.Any<SystemConfig>());
		_unit.TransactionEntryRepo.DidNotReceive().Update(Arg.Any<TransactionEntry>());
		_unit.TemplateEntryRepo.DidNotReceive().Update(Arg.Any<TemplateEntry>());
		Assert.That(_unit.ReceivedCalls().Any(call => call.GetMethodInfo().Name == nameof(ILocalUnitOfWork.SaveChanges)), Is.False);
	}
}
