using Business.Models.Constants;
using Business.Models.Enums;
using Business.Models.Entities.Config;
using Business.Contracts.Utils.Models;
using Business.Contracts.Services;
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

[TestFixture(Category = "Local")]
public sealed class AccountsCombineElementsServiceTests
{
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private IAccountService _service = null!;
	private IAccountRepository _repository = null!;
	private IAccountGroupRepository _groupRepository = null!;
	private ILocalUnitOfWork _unitOfWork = null!;
	private AccountGroup _group = null!;
	private ITransactionEntryRepository _transactionRepository = null!;
	private ITemplateEntryRepository _templateRepository = null!;
	private List<TransactionEntry> _transactions = null!;
	private List<TemplateEntry> _templates = null!;
	private Account _destination = null!;
	private Account _element = null!;

	[SetUp]
	public void SetUp()
	{
		_repository = Substitute.For<IAccountRepository>();
		_groupRepository = Substitute.For<IAccountGroupRepository>();
		_unitOfWork = Substitute.For<ILocalUnitOfWork>();
		_unitOfWork.SystemConfigRepo.GetAll().Returns(new List<SystemConfig> { new() { Id = Guid.NewGuid(), BaseCurrencyId = Guid.NewGuid() } });
		_transactionRepository = Substitute.For<ITransactionEntryRepository>();
		_templateRepository = Substitute.For<ITemplateEntryRepository>();
		_unitOfWork.TransactionEntryRepo.Returns(_transactionRepository);
		_unitOfWork.TemplateEntryRepo.Returns(_templateRepository);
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
		_element = new Account
		{
			Id = Guid.NewGuid(), GroupId = _group.Id, Group = _group,
			Name = "Existing", Description = "Original description", Order = 1,
			EditRevision = 1, ModificationType = ModificationType.None
		};
		_group.Elements.Add(_element);
		_repository.GetById(_element.Id, CancellationToken.None).Returns(_element);
		_element.CurrencyId = Guid.NewGuid();
		_destination = new Account
		{
			Id = Guid.NewGuid(), Name = "Destination", GroupId = Guid.NewGuid(),
			CurrencyId = _element.CurrencyId, Order = 4, CategoryId = Guid.NewGuid(),
			ProjectId = Guid.NewGuid(), CorrespondentId = Guid.NewGuid(),
			EditRevision = 1, ModificationType = ModificationType.None
		};
		_repository.GetById(_destination.Id, CancellationToken.None).Returns(_destination);
		_transactions = [];
		_templates = [];
		_transactionRepository.GetByAccountId(_element.Id).Returns(_transactions);
		_templateRepository.GetByAccountId(_element.Id).Returns(_templates);
		_unitOfWork.TransactionRepo.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
			.Returns(call => _transactions.FirstOrDefault(entry => entry.TransactionId == call.Arg<Guid>())?.Transaction);
		_unitOfWork.TemplateRepo.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
			.Returns(call => _templates.FirstOrDefault(entry => entry.TemplateId == call.Arg<Guid>())?.Template);
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task CombineElements_References_RedirectsEntriesAndPreservesAmountsAndParents(bool deletedParents)
	{
		Transaction transaction = new() { Id = Guid.NewGuid(), DeleteRevision = deletedParents ? 0 : null };
		Template template = new() { Id = Guid.NewGuid(), DeleteRevision = deletedParents ? 0 : null };
		TransactionEntry entry = new()
		{
			Id = Guid.NewGuid(), TransactionId = transaction.Id, Transaction = transaction,
			AccountId = _element.Id, Account = _element, Amount = -12.5m, Rate = 1.2m
		};
		TemplateEntry templateEntry = new()
		{
			Id = Guid.NewGuid(), TemplateId = template.Id, Template = template,
			AccountId = _element.Id, Account = _element, Amount = 20
		};
		_transactions.Add(entry);
		_templates.Add(templateEntry);
		Guid? categoryId = _destination.CategoryId;
		Guid? projectId = _destination.ProjectId;
		Guid? correspondentId = _destination.CorrespondentId;

		await _service.CombineElements(_destination.Id, _element.Id);

		Assert.Multiple(() =>
		{
			Assert.That(entry.AccountId, Is.EqualTo(_destination.Id));
			Assert.That(entry.Account, Is.SameAs(_destination));
			Assert.That(entry.Amount, Is.EqualTo(-12.5m));
			Assert.That(entry.Rate, Is.EqualTo(1.2m));
			Assert.That(entry.GetBaseAmount(2), Is.EqualTo(-15m));
			Assert.That(entry.TransactionId, Is.EqualTo(transaction.Id));
			Assert.That(entry.Transaction, Is.SameAs(transaction));
			Assert.That(templateEntry.AccountId, Is.EqualTo(_destination.Id));
			Assert.That(templateEntry.Account, Is.SameAs(_destination));
			Assert.That(templateEntry.Amount, Is.EqualTo(20));
			Assert.That(templateEntry.TemplateId, Is.EqualTo(template.Id));
			Assert.That(templateEntry.Template, Is.SameAs(template));
			Assert.That(_element.IsDeleted(), Is.True);
			Assert.That(_element.DeleteRevision, Is.EqualTo(0));
			Assert.That(_element.EditRevision, Is.EqualTo(1));
			Assert.That(_element.Name, Is.EqualTo("Existing"));
			Assert.That(_element.GroupId, Is.EqualTo(_group.Id));
			Assert.That(_element.CurrencyId, Is.EqualTo(_destination.CurrencyId));
			Assert.That(_destination.IsDeleted(), Is.False);
			Assert.That(_destination.ModificationType, Is.EqualTo(ModificationType.None));
			Assert.That(_destination.CategoryId, Is.EqualTo(categoryId));
			Assert.That(_destination.ProjectId, Is.EqualTo(projectId));
			Assert.That(_destination.CorrespondentId, Is.EqualTo(correspondentId));
		});
		_transactionRepository.Received(1).Update(entry);
		_templateRepository.Received(1).Update(templateEntry);
		_repository.Received(1).Update(_element);
		_repository.DidNotReceive().Update(_destination);
		await _transactionRepository.Received(1).GetByAccountId(_element.Id);
		await _templateRepository.Received(1).GetByAccountId(_element.Id);
		await _unitOfWork.Received(1).SaveChanges();
		Received.InOrder(() =>
		{
			_transactionRepository.Update(entry);
			_templateRepository.Update(templateEntry);
			_repository.Update(_element);
			_unitOfWork.SaveChanges();
		});
	}

	[Test]
	public async Task CombineElements_NoReferences_SoftDeletesSource()
	{
		await _service.CombineElements(_destination.Id, _element.Id);
		Assert.That(_element.IsDeleted(), Is.True);
		_transactionRepository.DidNotReceive().Update(Arg.Any<TransactionEntry>());
		_templateRepository.DidNotReceive().Update(Arg.Any<TemplateEntry>());
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public void CombineElements_DifferentCurrencies_RejectsBeforeReadingEntries()
	{
		_destination.CurrencyId = Guid.NewGuid();
		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.CombineElements(_destination.Id, _element.Id));
		Assert.That(_element.IsDeleted(), Is.False);
		Assert.That(_transactionRepository.ReceivedCalls(), Is.Empty);
		Assert.That(_templateRepository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[TestCase(true)]
	[TestCase(false)]
	public void CombineElements_EmptyIdentifier_Rejects(bool source)
	{
		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.CombineElements(
			source ? _destination.Id : Guid.Empty, source ? Guid.Empty : _element.Id));
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[Test]
	public async Task CombineElements_SameAccount_ReturnsWithoutChanges()
	{
		await _service.CombineElements(_element.Id, _element.Id);
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[TestCase(false, false)]
	[TestCase(false, true)]
	[TestCase(true, false)]
	[TestCase(true, true)]
	public void CombineElements_MissingOrDeletedAccount_Rejects(bool destination, bool deleted)
	{
		Account account = destination ? _destination : _element;
		if (deleted)
		{
			account.DeleteRevision = 0;
		}
		else
		{
			_repository.GetById(account.Id, CancellationToken.None).Returns((Account?)null);
		}
		Assert.ThrowsAsync<ElementNotFoundException>(async () => await _service.CombineElements(_destination.Id, _element.Id));
		Assert.That(_transactionRepository.ReceivedCalls(), Is.Empty);
		Assert.That(_templateRepository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[TestCase("source")]
	[TestCase("destination")]
	[TestCase("transaction")]
	[TestCase("template")]
	public void CombineElements_ReadFailure_DoesNotMutateOrWrite(string stage)
	{
		TransactionEntry entry = NewTransactionEntry();
		_transactions.Add(entry);
		switch (stage)
		{
			case "source":
				_repository.GetById(_element.Id, CancellationToken.None).ThrowsAsync(new InvalidOperationException());
				break;
			case "destination":
				_repository.GetById(_destination.Id, CancellationToken.None).ThrowsAsync(new InvalidOperationException());
				break;
			case "transaction":
				_transactionRepository.GetByAccountId(_element.Id).ThrowsAsync(new InvalidOperationException());
				break;
			case "template":
				_templateRepository.GetByAccountId(_element.Id).ThrowsAsync(new InvalidOperationException());
				break;
		}
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.CombineElements(_destination.Id, _element.Id));
		Assert.That(entry.AccountId, Is.EqualTo(_element.Id));
		Assert.That(_element.IsDeleted(), Is.False);
		AssertNoWrites();
	}

	[TestCase("transaction")]
	[TestCase("template")]
	[TestCase("account")]
	public void CombineElements_UpdateFailure_DoesNotSave(string stage)
	{
		_transactions.Add(NewTransactionEntry());
		_templates.Add(new TemplateEntry { Id = Guid.NewGuid(), Template = new Template(), Account = _element, AccountId = _element.Id });
		switch (stage)
		{
			case "transaction":
				_transactionRepository.When(repository => repository.Update(Arg.Any<TransactionEntry>()))
					.Do(_ => throw new InvalidOperationException());
				break;
			case "template":
				_templateRepository.When(repository => repository.Update(Arg.Any<TemplateEntry>()))
					.Do(_ => throw new InvalidOperationException());
				break;
			case "account":
				_repository.When(repository => repository.Update(Arg.Any<Account>()))
					.Do(_ => throw new InvalidOperationException());
				break;
		}
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.CombineElements(_destination.Id, _element.Id));
		AssertNoSave();
	}

	[Test]
	public void CombineElements_SaveFailure_Propagates()
	{
		_unitOfWork.SaveChanges().ThrowsAsync(new InvalidOperationException());
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.CombineElements(_destination.Id, _element.Id));
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task Combine_EqualIds_ReturnsWithoutReads(bool empty)
	{
		Guid id = empty ? Guid.Empty : _element.Id;

		await _service.CombineElements(id, id);

		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		Assert.That(_groupRepository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[Test]
	public async Task Combine_ReplacesRepeatedEntries_TracksEachParentOnceAndPreservesConfiguration()
	{
		Account destination = new() { Id = Guid.NewGuid(), CurrencyId = _element.CurrencyId, GroupId = _group.Id,
			Order = 4, EditRevision = 6, ModificationType = ModificationType.Content };
		_group.Elements.Add(destination);
		_repository.GetById(destination.Id).Returns(destination);
		_element.ModificationType = ModificationType.Order;
		Transaction parent = new() { Id = Guid.NewGuid(), EditRevision = 9, ModificationType = ModificationType.Order };
		Template template = new() { Id = Guid.NewGuid(), EditRevision = 8, DeleteRevision = 0, ModificationType = ModificationType.Order };
		TransactionEntry first = new() { Id = Guid.NewGuid(), TransactionId = parent.Id, Transaction = parent,
			AccountId = _element.Id, Account = _element, Amount = 10, Rate = 1.5m, Position = 0 };
		TransactionEntry second = new() { Id = Guid.NewGuid(), TransactionId = parent.Id, Transaction = parent,
			AccountId = _element.Id, Account = _element, Amount = -10, Rate = 1.5m, Position = 1 };
		TransactionEntry alreadyDestination = new() { Id = Guid.NewGuid(), TransactionId = parent.Id, Transaction = parent,
			AccountId = destination.Id, Account = destination, Amount = 4, Rate = 2, Position = 2 };
		TemplateEntry templateEntry = new() { Id = Guid.NewGuid(), TemplateId = template.Id, Template = template,
			AccountId = _element.Id, Account = _element, Amount = 3, Position = 4 };
		parent.Entries = [first, second, alreadyDestination];
		template.Entries = [templateEntry];
		_unitOfWork.TransactionEntryRepo.GetByAccountId(_element.Id).Returns(new List<TransactionEntry> { first, second });
		_unitOfWork.TemplateEntryRepo.GetByAccountId(_element.Id).Returns(new List<TemplateEntry> { templateEntry });
		_unitOfWork.TransactionRepo.GetById(parent.Id).Returns(parent);
		_unitOfWork.TemplateRepo.GetById(template.Id).Returns(template);

		await _service.CombineElements(destination.Id, _element.Id);

		Assert.That(parent.Entries, Has.Count.EqualTo(3));
		Assert.That(first.Account, Is.SameAs(destination));
		Assert.That(second.AccountId, Is.EqualTo(destination.Id));
		Assert.That(templateEntry.AccountId, Is.EqualTo(destination.Id));
		Assert.That((first.Amount, first.Rate, first.Position), Is.EqualTo((10m, 1.5m, 0)));
		Assert.That((second.Amount, second.Rate, second.Position), Is.EqualTo((-10m, 1.5m, 1)));
		Assert.That((templateEntry.Amount, templateEntry.Position), Is.EqualTo((3m, 4)));
		Assert.That(parent.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
		Assert.That(template.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
		Assert.That(parent.EditRevision, Is.EqualTo(9));
		Assert.That(template.EditRevision, Is.EqualTo(8));
		Assert.That(template.DeleteRevision, Is.Zero);
		Assert.That(_element.ModificationType, Is.EqualTo(ModificationType.Order));
		Assert.That(_element.DeleteRevision, Is.Zero);
		Assert.That(destination.Order, Is.Zero);
		Assert.That(destination.EditRevision, Is.EqualTo(6));
		_unitOfWork.SystemConfigRepo.DidNotReceiveWithAnyArgs().Update(default!);
		_unitOfWork.TransactionRepo.Received(1).Update(parent);
		_unitOfWork.TemplateRepo.Received(1).Update(template);
		_unitOfWork.TransactionEntryRepo.DidNotReceive().Update(alreadyDestination);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public void Combine_MissingParent_DoesNotRewriteEntries()
	{
		Account destination = new() { Id = Guid.NewGuid(), CurrencyId = _element.CurrencyId };
		_repository.GetById(destination.Id).Returns(destination);
		TransactionEntry entry = new() { TransactionId = Guid.NewGuid(), Transaction = null!, AccountId = _element.Id, Account = _element };
		_unitOfWork.TransactionEntryRepo.GetByAccountId(_element.Id).Returns(new List<TransactionEntry> { entry });

		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.CombineElements(destination.Id, _element.Id));

		Assert.That(entry.AccountId, Is.EqualTo(_element.Id));
		Assert.That(_element.DeleteRevision, Is.Null);
		AssertNoWrites();
	}

	[Test]
	public void Combine_BalancingAccountAsSource_RejectsBeforeTransaction()
	{
		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.CombineElements(_element.Id, EntitiesIds.BalancingAccountId));
		Assert.That(_unitOfWork.ReceivedCalls().Any(call => call.GetMethodInfo().Name == nameof(ILocalUnitOfWork.BeginTransaction)), Is.False);
		AssertNoWrites();
	}

	private TransactionEntry NewTransactionEntry() =>
		new() { Id = Guid.NewGuid(), Transaction = new Transaction(), Account = _element, AccountId = _element.Id, Amount = 10, Rate = 1 };


	private void AssertNoWrites()
	{
		_repository.DidNotReceive().Add(Arg.Any<Account>());
		_repository.DidNotReceive().Update(Arg.Any<Account>());
		_transactionRepository.DidNotReceive().Update(Arg.Any<TransactionEntry>());
		_templateRepository.DidNotReceive().Update(Arg.Any<TemplateEntry>());
		AssertNoSave();
	}

	private void AssertNoSave() =>
		Assert.That(_unitOfWork.ReceivedCalls().Any(call =>
			call.GetMethodInfo().Name == nameof(ILocalUnitOfWork.SaveChanges)), Is.False);
}
