using Business.Models.Constants;
using Business.Models.Entities.Config;
using Business.Models.Enums;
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
using Shared.Impl;
using Tests.Common.DiConfigurations;

namespace ServiceTests.Business.Services.Accounts;

[TestFixture(Category = "Local")]
public sealed class AccountsDeleteServiceTests
{
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private IAccountService _service = null!;
	private IAccountRepository _repository = null!;
	private IAccountGroupRepository _groupRepository = null!;
	private ILocalUnitOfWork _unitOfWork = null!;
	private AccountGroup _group = null!;
	private Account _element = null!;

	[SetUp]
	public void SetUp()
	{
		_repository = Substitute.For<IAccountRepository>();
		_groupRepository = Substitute.For<IAccountGroupRepository>();
		_unitOfWork = Substitute.For<ILocalUnitOfWork>();
		_unitOfWork.SystemConfigRepo.GetAll().Returns(new List<SystemConfig> { new() { Id = Guid.NewGuid(), BaseCurrencyId = Guid.NewGuid() } });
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
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	[Test]
	public async Task Delete_ActiveElement_SoftDeletesAndPreservesFields()
	{
		await _service.Delete(_element.Id);
		Assert.Multiple(() =>
		{
			Assert.That(_element.IsDeleted(), Is.True);
			Assert.That(_element.DeleteRevision, Is.EqualTo(0));
			Assert.That(_element.EditRevision, Is.EqualTo(1));
			Assert.That(_element.Name, Is.EqualTo("Existing"));
			Assert.That(_element.Description, Is.EqualTo("Original description"));
			Assert.That(_element.GroupId, Is.EqualTo(_group.Id));
			Assert.That(_element.Order, Is.EqualTo(1));
			Assert.That(_element.IsFavorite, Is.False);
		});
		_repository.Received(1).Update(_element);
		await _unitOfWork.Received(1).SaveChanges();
		_groupRepository.DidNotReceive().Update(Arg.Any<AccountGroup>());
	}

	[Test]
	public void Delete_EmptyId_RejectsBeforeReading()
	{
		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.Delete(Guid.Empty));
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void Delete_MissingOrDeletedElement_Rejects(bool deleted)
	{
		if (deleted)
		{
			_element.DeleteRevision = 0;
		}
		else
		{
			_repository.GetById(_element.Id, CancellationToken.None).Returns((Account?)null);
		}
		Assert.ThrowsAsync<ElementNotFoundException>(async () => await _service.Delete(_element.Id));
		AssertNoWrites();
	}

	[Test]
	public void Delete_ReadFailure_PropagatesWithoutWrites()
	{
		_repository.GetById(_element.Id, CancellationToken.None).ThrowsAsync(new InvalidOperationException());
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.Delete(_element.Id));
		AssertNoWrites();
	}

	[Test]
	public void Delete_UpdateFailure_DoesNotSave()
	{
		_element.Order = 5;
		_repository.When(repository => repository.Update(Arg.Any<Account>()))
			.Do(_ => throw new InvalidOperationException());
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.Delete(_element.Id));
		AssertNoSave();
	}

	[Test]
	public void Delete_SaveFailure_Propagates()
	{
		_element.Order = 5;
		_unitOfWork.SaveChanges().ThrowsAsync(new InvalidOperationException());
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.Delete(_element.Id));
	}

	[TestCase(false)]
	[TestCase(true)]
	public void Delete_AnyEntryReference_Rejects(bool transaction)
	{
		if (transaction) { _unitOfWork.TransactionEntryRepo.HasByAccountId(_element.Id).Returns(true); }
		else
		{
			_unitOfWork.TemplateEntryRepo.GetByAccountId(_element.Id).Returns(new List<TemplateEntry>
			{
				new() { Account = _element, AccountId = _element.Id, Template = new Template { DeleteRevision = 0 } }
			});
		}

		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.Delete(_element.Id));

		Assert.That(_element.DeleteRevision, Is.Null);
		AssertNoWrites();
	}

	[Test]
	public async Task Delete_PreservesFlags_NormalizesSurvivorsAndPreservesConfiguration(
		[Values(null, 0L, 7L)] long? revision,
		[Values(ModificationType.None, ModificationType.Content, ModificationType.Order,
			ModificationType.Content | ModificationType.Order)] ModificationType flags)
	{
		SystemConfig system = new() { Id = Guid.NewGuid(), CurrentRevision = 7 };
		_unitOfWork.SystemConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { system });
		_element.EditRevision = revision;
		_element.ModificationType = flags;
		Account sibling = new() { Id = Guid.NewGuid(), Order = 8, EditRevision = 4, ModificationType = ModificationType.Content };
		Account deleted = new() { Id = Guid.NewGuid(), Order = 9, DeleteRevision = 0 };
		_group.Elements.Add(sibling);
		_group.Elements.Add(deleted);

		await _service.Delete(_element.Id);

		Assert.That(_element.DeleteRevision, Is.Zero);
		Assert.That(_element.EditRevision, Is.EqualTo(revision));
		Assert.That(_element.ModificationType, Is.EqualTo(flags));
		Assert.That(sibling.Order, Is.Zero);
		Assert.That(sibling.EditRevision, Is.EqualTo(4));
		Assert.That(sibling.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
		Assert.That(deleted.Order, Is.EqualTo(9));
		_unitOfWork.SystemConfigRepo.DidNotReceiveWithAnyArgs().Update(default!);
		Assert.That(system.CurrentRevision, Is.EqualTo(7));
		_repository.DidNotReceive().Update(deleted);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task Delete_DoesNotRequireOrReadConfiguration()
	{
		_unitOfWork.SystemConfigRepo.GetAll().Returns(new List<SystemConfig>());

		await _service.Delete(_element.Id);

		Assert.That(_element.DeleteRevision, Is.Zero);
		await _unitOfWork.SystemConfigRepo.DidNotReceiveWithAnyArgs().GetAll(default);
		_unitOfWork.SystemConfigRepo.DidNotReceiveWithAnyArgs().Update(default!);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public void Delete_BalancingAccount_RejectsBeforeMutation()
	{
		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.Delete(EntitiesIds.BalancingAccountId));
		AssertNoWrites();
	}

	private void AssertNoWrites()
	{
		_repository.DidNotReceive().Add(Arg.Any<Account>());
		_repository.DidNotReceive().Update(Arg.Any<Account>());
		_groupRepository.DidNotReceive().Update(Arg.Any<AccountGroup>());
		AssertNoSave();
	}

	private void AssertNoSave() =>
		Assert.That(_unitOfWork.ReceivedCalls().Any(call =>
			call.GetMethodInfo().Name == nameof(ILocalUnitOfWork.SaveChanges)), Is.False);
}
