using Business.Models.Constants;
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
using Shared.Contracts;
using Shared.Impl;
using Tests.Common.DiConfigurations;

namespace ServiceTests.Business.Services.Accounts;

[TestFixture(Category = "Local")]
public sealed class AccountsMoveToAnotherGroupServiceTests
{
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private IAccountService _service = null!;
	private IAccountRepository _repository = null!;
	private IAccountGroupRepository _groupRepository = null!;
	private ILocalUnitOfWork _unitOfWork = null!;
	private AccountGroup _group = null!;
	private AccountGroup _destination = null!;
	private Account _element = null!;

	[SetUp]
	public void SetUp()
	{
		_repository = Substitute.For<IAccountRepository>();
		_groupRepository = Substitute.For<IAccountGroupRepository>();
		_unitOfWork = Substitute.For<ILocalUnitOfWork>();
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
		_destination = new AccountGroup { Id = Guid.NewGuid(), Name = "Destination" };
		_groupRepository.GetWithContentsById(_destination.Id).Returns(_destination);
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
	public async Task MoveToAnotherGroup_ValidMove_ChangesOnlyGroupOrderAndTracking()
	{
		_destination.Elements.Add(new Account { Id = Guid.NewGuid(), Name = "Other", Order = 3 });
		_destination.Elements.Add(new Account { Id = Guid.NewGuid(), Name = "Deleted", Order = 7, DeleteRevision = 0 });
		await _service.MoveToAnotherGroup(_element.Id, _destination.Id);
		Assert.Multiple(() =>
		{
			Assert.That(_element.GroupId, Is.EqualTo(_destination.Id));
			Assert.That(_element.Group, Is.SameAs(_destination));
			Assert.That(_element.Order, Is.EqualTo(1));
			Assert.That(_element.ModificationType.HasFlag(ModificationType.Content), Is.True);
			Assert.That(_element.EditRevision, Is.EqualTo(1));
			Assert.That(_element.Name, Is.EqualTo("Existing"));
			Assert.That(_element.Description, Is.EqualTo("Original description"));
			Assert.That(_element.IsFavorite, Is.False);
			Assert.That(_element.IsDeleted(), Is.False);
			Assert.That(_destination.Elements.First().Order, Is.Zero);
			Assert.That(_destination.Elements.Last().Order, Is.EqualTo(7));
		});
		_repository.Received(1).Update(_element);
		await _unitOfWork.Received(1).SaveChanges();
		_groupRepository.DidNotReceive().Update(Arg.Any<AccountGroup>());
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task MoveToAnotherGroup_EmptyDestination_IncludingRoot_StartsAtZero(bool root)
	{
		if (root)
		{
			_destination.ParentId = _destination.Id;
			_destination.Parent = _destination;
		}
		await _service.MoveToAnotherGroup(_element.Id, _destination.Id);
		Assert.That(_element.Order, Is.EqualTo(0));
		Assert.That(_element.GroupId, Is.EqualTo(_destination.Id));
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task MoveToAnotherGroup_SameGroup_DoesNotWrite()
	{
		await _service.MoveToAnotherGroup(_element.Id, _group.Id);
		Assert.That(_element.ModificationType, Is.EqualTo(ModificationType.None));
		Assert.That(_element.Group, Is.SameAs(_group));
		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task MoveToAnotherGroup_DuplicateName_AllowsIncludingDeleted(bool deleted)
	{
		_destination.Elements.Add(new Account { Id = Guid.NewGuid(), Name = _element.Name, DeleteRevision = deleted ? 0 : null });
		await _service.MoveToAnotherGroup(_element.Id, _destination.Id);
		Assert.That(_element.GroupId, Is.EqualTo(_destination.Id));
	}

	[Test]
	public async Task MoveToAnotherGroup_DifferentCaseAndGroupNames_DoNotConflict()
	{
		_destination.Name = _element.Name;
		_destination.Children.Add(new AccountGroup { Id = Guid.NewGuid(), Name = _element.Name });
		_destination.Elements.Add(new Account { Id = Guid.NewGuid(), Name = _element.Name.ToUpperInvariant() });
		await _service.MoveToAnotherGroup(_element.Id, _destination.Id);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[TestCase(true)]
	[TestCase(false)]
	public void MoveToAnotherGroup_EmptyIdentifier_RejectsBeforeReading(bool source)
	{
		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.MoveToAnotherGroup(
			source ? Guid.Empty : _element.Id, source ? _destination.Id : Guid.Empty));
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		Assert.That(_groupRepository.ReceivedCalls(), Is.Empty);
		AssertUnchanged();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void MoveToAnotherGroup_MissingOrDeletedElement_Rejects(bool deleted)
	{
		if (deleted)
		{
			_element.DeleteRevision = 0;
		}
		else
		{
			_repository.GetById(_element.Id, CancellationToken.None).Returns((Account?)null);
		}
		Assert.ThrowsAsync<ElementNotFoundException>(async () => await _service.MoveToAnotherGroup(_element.Id, _destination.Id));
		AssertUnchanged();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void MoveToAnotherGroup_MissingOrDeletedDestination_Rejects(bool deleted)
	{
		if (deleted)
		{
			_destination.DeleteRevision = 0;
		}
		else
		{
			_groupRepository.GetWithContentsById(_destination.Id).Returns((AccountGroup?)null);
		}
		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.MoveToAnotherGroup(_element.Id, _destination.Id));
		AssertUnchanged();
	}

	[Test]
	public async Task MoveToAnotherGroup_LargeOrder_Normalizes()
	{
		_destination.Elements.Add(new Account { Id = Guid.NewGuid(), Name = "Last", Order = int.MaxValue });
		await _service.MoveToAnotherGroup(_element.Id, _destination.Id);
		Assert.That(_destination.Elements.Single().Order, Is.Zero);
		Assert.That(_element.Order, Is.EqualTo(1));
	}

	[TestCase(false)]
	[TestCase(true)]
	public void MoveToAnotherGroup_ReadFailure_PropagatesWithoutWrites(bool destination)
	{
		if (destination)
		{
			_groupRepository.GetWithContentsById(_destination.Id).ThrowsAsync(new InvalidOperationException());
		}
		else
		{
			_repository.GetById(_element.Id, CancellationToken.None).ThrowsAsync(new InvalidOperationException());
		}
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.MoveToAnotherGroup(_element.Id, _destination.Id));
		AssertUnchanged();
	}

	[Test]
	public void MoveToAnotherGroup_UpdateFailure_DoesNotSave()
	{
		_repository.When(repository => repository.Update(Arg.Any<Account>())).Do(_ => throw new InvalidOperationException());
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.MoveToAnotherGroup(_element.Id, _destination.Id));
		AssertNoSave();
	}

	[Test]
	public void MoveToAnotherGroup_SaveFailure_Propagates()
	{
		_unitOfWork.SaveChanges().ThrowsAsync(new InvalidOperationException());
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.MoveToAnotherGroup(_element.Id, _destination.Id));
	}

	[Test]
	public async Task Move_NormalizesBothGroups_PreservesCurrencyAndAddsBothFlags()
	{
		Guid currencyId = Guid.NewGuid();
		_element.CurrencyId = currencyId;
		_element.EditRevision = 5;
		Account sibling = new() { Id = Guid.NewGuid(), Order = 9, ModificationType = ModificationType.Content };
		_group.Elements.Add(sibling);
		Account existing = new() { Id = Guid.NewGuid(), Name = _element.Name, Order = 8 };
		Account deleted = new() { Id = Guid.NewGuid(), Order = 4, DeleteRevision = 0 };
		AccountGroup destination = new() { Id = Guid.NewGuid(), Elements = [existing, deleted] };
		_groupRepository.GetWithContentsById(destination.Id).Returns(destination);

		await _service.MoveToAnotherGroup(_element.Id, destination.Id);

		Assert.That(_element.CurrencyId, Is.EqualTo(currencyId));
		Assert.That(_element.GroupId, Is.EqualTo(destination.Id));
		Assert.That(_element.Order, Is.EqualTo(1));
		Assert.That(_element.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
		Assert.That(_element.EditRevision, Is.EqualTo(5));
		Assert.That(sibling.Order, Is.Zero);
		Assert.That(sibling.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
		Assert.That(existing.Order, Is.Zero);
		Assert.That(deleted.Order, Is.EqualTo(4));
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task Move_BalancingAccountPreservesContent()
	{
		Guid currencyId = Guid.NewGuid();
		_element.CurrencyId = currencyId;
		_element.EditRevision = 5;
		_element.Id = EntitiesIds.BalancingAccountId;
		_repository.GetById(_element.Id, Arg.Any<CancellationToken>()).Returns(_element);
		_element.Name = "Renamed balancing account";
		AccountGroup destination = new() { Id = Guid.NewGuid(), Name = "Destination" };
		_groupRepository.GetWithContentsById(destination.Id, Arg.Any<CancellationToken>()).Returns(destination);
		await _service.MoveToAnotherGroup(_element.Id, destination.Id);
		Assert.That(_element.Name, Is.EqualTo("Renamed balancing account"));
		Assert.That(_element.GroupId, Is.EqualTo(destination.Id));
		Assert.That(_element.CurrencyId, Is.EqualTo(currencyId));
		Assert.That(_element.DeleteRevision, Is.Null);
	}

	private void AssertUnchanged()
	{
		Assert.That(_element.GroupId, Is.EqualTo(_group.Id));
		Assert.That(_element.Group, Is.SameAs(_group));
		Assert.That(_element.Order, Is.EqualTo(1));
		Assert.That(_element.ModificationType, Is.EqualTo(ModificationType.None));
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
