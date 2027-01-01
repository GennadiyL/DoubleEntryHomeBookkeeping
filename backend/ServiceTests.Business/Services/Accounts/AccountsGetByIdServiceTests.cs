using Business.Models.Constants;
using Business.Models.Enums;
using Business.Models.Entities.Config;
using Business.Contracts.Services;
using Business.Contracts.Services.Accounts;
using Business.Contracts.Utils.Merging;
using Business.Impl;
using Business.Models.Entities;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Contracts.Repositories;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using Shared.Contracts;
using Shared.Impl;
using Tests.Common.DiConfigurations;

namespace ServiceTests.Business.Services.Accounts;

/// <summary>
/// Verifies lookups through the public service and production DI.
/// A live entity returns detached editor values and a group label.
/// Missing or deleted records cannot be opened.
/// Invalid references must fail without modifying stored rows.
/// Repository lookups receive the caller's cancellation token.
/// Failures propagate without invoking SaveChanges.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class AccountsGetByIdServiceTests
{
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private IAccountService _service = null!;
	private IAccountRepository _repository = null!;
	private IAccountGroupRepository _groupRepository = null!;
	private ILocalUnitOfWork _unitOfWork = null!;
	private AccountGroup _group = null!;
	private ICurrencyRepository _currencyRepository = null!;
	private Currency _currency = null!;
	private Account _account = null!;
	private Category _category = null!;
	private Correspondent _correspondent = null!;
	private Project _project = null!;

	[SetUp]
	public void SetUp()
	{
		_repository = Substitute.For<IAccountRepository>();
		_groupRepository = Substitute.For<IAccountGroupRepository>();
		_unitOfWork = Substitute.For<ILocalUnitOfWork>();
		_currencyRepository = Substitute.For<ICurrencyRepository>();
		_unitOfWork.CurrencyRepo.Returns(_currencyRepository);
		_currency = new Currency { Id = Guid.NewGuid(), EnglishName = "US Dollar", Code = "USD", Symbol = "$", Name = "US Dollar" };
		_currencyRepository.GetById(_currency.Id, CancellationToken.None).Returns(_currency);
		_unitOfWork.AccountRepo.Returns(_repository);
		_unitOfWork.AccountGroupRepo.Returns(_groupRepository);
		IServiceCollection services = new ServiceCollection();
		services.AddSharedModule();
		services.AddBusinessModule();
		services.AddScoped<ICumulativeAmountCommand>(_ => Substitute.For<ICumulativeAmountCommand>());
		services.AddSharedMockModule();
		IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
		factory.CreateLocal().Returns(_unitOfWork);
		services.AddScoped<IUnitOfWorkFactory>(_ => factory);
		_provider = services.BuildServiceProvider(true);
		_scope = _provider.CreateAsyncScope();
		_service = _scope.ServiceProvider.GetRequiredService<IAccountService>();
		_group = new AccountGroup { Id = Guid.NewGuid(), Name = "Group" };
		_groupRepository.GetWithContentsById(_group.Id).Returns(_group);
		_groupRepository.GetById(_group.Id, Arg.Any<CancellationToken>()).Returns(_group);
		_groupRepository.GetWithContentsById(_group.Id, Arg.Any<CancellationToken>()).Returns(_group);
		_currencyRepository.GetById(_currency.Id, Arg.Any<CancellationToken>()).Returns(_currency);
		_account = new Account { Id = Guid.NewGuid(), Name = "Existing", GroupId = _group.Id, Group = _group,
			CurrencyId = _currency.Id, Currency = _currency, Order = 0, EditRevision = 5 };
		_group.Elements.Add(_account);
		_repository.GetById(_account.Id, Arg.Any<CancellationToken>()).Returns(_account);
		_category = new Category { Id = Guid.NewGuid(), Name = "Cat" };
		_correspondent = new Correspondent { Id = Guid.NewGuid(), Name = "Corr" };
		_project = new Project { Id = Guid.NewGuid(), Name = "Proj" };
		_unitOfWork.CategoryRepo.GetById(_category.Id, Arg.Any<CancellationToken>()).Returns(_category);
		_unitOfWork.CorrespondentRepo.GetById(_correspondent.Id, Arg.Any<CancellationToken>()).Returns(_correspondent);
		_unitOfWork.ProjectRepo.GetById(_project.Id, Arg.Any<CancellationToken>()).Returns(_project);
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task GetById_ReturnsDetachedEditorFields(bool classifications)
	{
		_account.CategoryId = classifications ? _category.Id : null;
		_account.CorrespondentId = classifications ? _correspondent.Id : null;
		_account.ProjectId = classifications ? _project.Id : null;
		_account.Description = "Notes";
		_account.IsFavorite = true;
		_account.Group = null!;
		_account.Currency = null!;

		AccountInfo info = await _service.GetById(_account.Id);

		Assert.Multiple(() =>
		{
			Assert.That(info.Id, Is.EqualTo(_account.Id));
			Assert.That(info.GroupId, Is.EqualTo(_group.Id));
			Assert.That(info.GroupName, Is.EqualTo(_group.Name));
			Assert.That(info.CurrencyId, Is.EqualTo(_currency.Id));
			Assert.That(info.CurrencyName, Is.EqualTo(_currency.Name));
			Assert.That(info.Name, Is.EqualTo("Existing"));
			Assert.That(info.Description, Is.EqualTo("Notes"));
			Assert.That(info.Order, Is.Zero);
			Assert.That(info.IsFavorite, Is.True);
			Assert.That(info.CategoryId, Is.EqualTo(classifications ? _category.Id : null));
			Assert.That(info.CategoryName, Is.EqualTo(classifications ? _category.Name : null));
			Assert.That(info.CorrespondentId, Is.EqualTo(classifications ? _correspondent.Id : null));
			Assert.That(info.CorrespondentName, Is.EqualTo(classifications ? _correspondent.Name : null));
			Assert.That(info.ProjectId, Is.EqualTo(classifications ? _project.Id : null));
			Assert.That(info.ProjectName, Is.EqualTo(classifications ? _project.Name : null));
		});
		info.Name = "DTO changed";
		Assert.That(_account.Name, Is.EqualTo("Existing"));
		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void GetById_UnknownOrEmpty_ThrowsNotFound(bool empty)
	{
		Assert.ThrowsAsync<ElementNotFoundException>(async () => await _service.GetById(empty ? Guid.Empty : Guid.NewGuid()));
		AssertNoWrites();
	}

	[TestCase(0L)]
	[TestCase(8L)]
	public void GetById_Deleted_ThrowsNotFound(long revision)
	{
		_account.DeleteRevision = revision;
		Assert.ThrowsAsync<ElementNotFoundException>(async () => await _service.GetById(_account.Id));
		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void GetById_InvalidGroup_ThrowsNotFound(bool deleted)
	{
		if (deleted) { _group.DeleteRevision = 0; }
		else { _groupRepository.GetById(_group.Id).Returns((AccountGroup?)null); }
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.GetById(_account.Id));
		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void GetById_InvalidCurrency_ThrowsNotFound(bool deleted)
	{
		if (deleted) { _currency.DeleteRevision = 0; }
		else { _currencyRepository.GetById(_currency.Id).Returns((Currency?)null); }
		Assert.ThrowsAsync<CurrencyNotFoundException>(async () => await _service.GetById(_account.Id));
		AssertNoWrites();
	}

	[Test]
	public async Task GetById_ForwardCancellationToRepositories()
	{
		using CancellationTokenSource cancellation = new();
		CancellationToken token = cancellation.Token;

		await _service.GetById(_account.Id, token);

		await _repository.Received(1).GetById(_account.Id, token);
		await _groupRepository.Received(1).GetById(_group.Id, token);
		await _currencyRepository.Received(1).GetById(_currency.Id, token);
		AssertNoWrites();
	}

	[Test]
	public void GetById_Cancellation_Propagates()
	{
		using CancellationTokenSource cancellation = new();
		cancellation.Cancel();
		_repository.GetById(_account.Id, cancellation.Token).ThrowsAsync(new OperationCanceledException(cancellation.Token));

		Assert.ThrowsAsync<OperationCanceledException>(async () => await _service.GetById(_account.Id, cancellation.Token));

		AssertNoWrites();
	}

	private void AssertNoWrites()
	{
		_repository.DidNotReceive().Add(Arg.Any<Account>());
		_repository.DidNotReceive().Update(Arg.Any<Account>());
		_unitOfWork.SystemConfigRepo.DidNotReceive().Update(Arg.Any<SystemConfig>());
		_unitOfWork.TransactionEntryRepo.DidNotReceive().Update(Arg.Any<TransactionEntry>());
		_unitOfWork.TemplateEntryRepo.DidNotReceive().Update(Arg.Any<TemplateEntry>());
		Assert.That(_unitOfWork.ReceivedCalls().Any(call => call.GetMethodInfo().Name == nameof(ILocalUnitOfWork.SaveChanges)), Is.False);
	}
}
