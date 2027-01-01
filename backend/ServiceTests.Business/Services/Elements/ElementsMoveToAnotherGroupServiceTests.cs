using Business.Models.Enums;
using Business.Contracts.Services;
using Business.Contracts.Utils.Merging;
using Business.Impl;
using Business.Models.Entities;
using Business.Models.Entities.Base;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using DataAccess.Contracts.Repositories.Base;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using Shared.Impl;
using Tests.Common.DiConfigurations;
using Business.Contracts.Base.Services;

namespace ServiceTests.Business.Services.Elements;

[TestFixture(typeof(CategoryGroup), typeof(Category), typeof(ICategoryService), typeof(ICategoryRepository), typeof(ICategoryGroupRepository), Category = "Local")]
[TestFixture(typeof(CorrespondentGroup), typeof(Correspondent), typeof(ICorrespondentService), typeof(ICorrespondentRepository), typeof(ICorrespondentGroupRepository), Category = "Local")]
[TestFixture(typeof(ProjectGroup), typeof(Project), typeof(IProjectService), typeof(IProjectRepository), typeof(IProjectGroupRepository), Category = "Local")]
public sealed class ElementsMoveToAnotherGroupServiceTests<TGroup, TElement, TService, TRepository, TGroupRepository>
	where TGroup : GroupEntity<TGroup, TElement>, new()
	where TElement : ElementEntity<TGroup, TElement>, new()
	where TService : class, IElementService<TGroup, TElement>
	where TRepository : class, IElementRepository<TGroup, TElement>
	where TGroupRepository : class, IGroupRepository<TGroup, TElement>
{
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private TService _service = null!;
	private TRepository _repository = null!;
	private TGroupRepository _groupRepository = null!;
	private ILocalUnitOfWork _unitOfWork = null!;
	private TGroup _group = null!;
	private TGroup _destination = null!;
	private TElement _element = null!;

	[SetUp]
	public void SetUp()
	{
		_repository = Substitute.For<TRepository>();
		_groupRepository = Substitute.For<TGroupRepository>();
		_unitOfWork = Substitute.For<ILocalUnitOfWork>();
		switch (_repository)
		{
			case ICategoryRepository repository:
				_unitOfWork.CategoryRepo.Returns(repository);
				_unitOfWork.CategoryGroupRepo.Returns((ICategoryGroupRepository)_groupRepository);
				break;
			case ICorrespondentRepository repository:
				_unitOfWork.CorrespondentRepo.Returns(repository);
				_unitOfWork.CorrespondentGroupRepo.Returns((ICorrespondentGroupRepository)_groupRepository);
				break;
			case IProjectRepository repository:
				_unitOfWork.ProjectRepo.Returns(repository);
				_unitOfWork.ProjectGroupRepo.Returns((IProjectGroupRepository)_groupRepository);
				break;
		}
		IServiceCollection services = new ServiceCollection();
		services.AddSharedModule();
		services.AddBusinessModule();
		services.AddSharedMockModule();
		IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
		factory.CreateLocal().Returns(_unitOfWork);
		services.AddScoped<IUnitOfWorkFactory>(_ => factory);
		_provider = services.BuildServiceProvider(true);
		_scope = _provider.CreateAsyncScope();
		_service = _scope.ServiceProvider.GetRequiredService<TService>();
		_destination = new TGroup { Id = Guid.NewGuid(), Name = "Destination" };
		_groupRepository.GetWithContentsById(_destination.Id).Returns(_destination);
		_group = new TGroup { Id = Guid.NewGuid(), Name = "Group" };
		_groupRepository.GetWithContentsById(_group.Id).Returns(_group);
		_element = new TElement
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
		_destination.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = "Other", Order = 3 });
		_destination.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = "Deleted", Order = 7, DeleteRevision = 0 });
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
		_groupRepository.DidNotReceive().Update(Arg.Any<TGroup>());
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
		_destination.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = _element.Name, DeleteRevision = deleted ? 0 : null });
		await _service.MoveToAnotherGroup(_element.Id, _destination.Id);
		Assert.That(_element.GroupId, Is.EqualTo(_destination.Id));
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task MoveToAnotherGroup_DifferentCase_AllowsDuplicate()
	{
		_destination.Name = _element.Name;
		_destination.Children.Add(new TGroup { Id = Guid.NewGuid(), Name = _element.Name });
		_destination.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = _element.Name.ToUpperInvariant() });
		await _service.MoveToAnotherGroup(_element.Id, _destination.Id);
		Assert.That(_element.GroupId, Is.EqualTo(_destination.Id));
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
			_repository.GetById(_element.Id, CancellationToken.None).Returns((TElement?)null);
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
			_groupRepository.GetWithContentsById(_destination.Id).Returns((TGroup?)null);
		}
		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.MoveToAnotherGroup(_element.Id, _destination.Id));
		AssertUnchanged();
	}

	[Test]
	public async Task MoveToAnotherGroup_LargeDestinationOrder_NormalizesBeforeAppend()
	{
		_destination.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = "Last", Order = int.MaxValue });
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
		_repository.When(repository => repository.Update(Arg.Any<TElement>())).Do(_ => throw new InvalidOperationException());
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
	public async Task Move_NormalizesBothCollectionsAndPreservesContentFlags()
	{
		TElement sourceSibling = new() { Id = Guid.NewGuid(), Order = 8, ModificationType = ModificationType.Content };
		_group.Elements.Add(sourceSibling);
		TElement targetSibling = new() { Id = Guid.NewGuid(), Name = "Other", Order = 9, ModificationType = ModificationType.Content };
		TElement deleted = new() { Id = Guid.NewGuid(), Name = "Deleted", Order = 4, DeleteRevision = 0 };
		TGroup destination = new() { Id = Guid.NewGuid(), Elements = [targetSibling, deleted] };
		_groupRepository.GetWithContentsById(destination.Id).Returns(destination);

		await _service.MoveToAnotherGroup(_element.Id, destination.Id);

		Assert.That(sourceSibling.Order, Is.Zero);
		Assert.That(targetSibling.Order, Is.Zero);
		Assert.That(_element.Order, Is.EqualTo(1));
		Assert.That(_element.EditRevision, Is.EqualTo(1));
		Assert.That(_element.GroupId, Is.EqualTo(destination.Id));
		foreach (TElement item in new[] { sourceSibling, targetSibling, _element })
		{
			Assert.That(item.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
			_repository.Received(1).Update(item);
		}
		Assert.That(deleted.Order, Is.EqualTo(4));
		_repository.DidNotReceive().Update(deleted);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public void Move_MissingSourceGroup_DoesNotModifyDestination()
	{
		TElement sibling = new() { Id = Guid.NewGuid(), Name = "Other", Order = 8 };
		TGroup destination = new() { Id = Guid.NewGuid(), Elements = [sibling] };
		_groupRepository.GetWithContentsById(destination.Id).Returns(destination);
		_groupRepository.GetWithContentsById(_group.Id).Returns((TGroup?)null);

		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.MoveToAnotherGroup(_element.Id, destination.Id));

		Assert.That(sibling.Order, Is.EqualTo(8));
		Assert.That(_element.GroupId, Is.EqualTo(_group.Id));
		AssertNoWrites();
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
		_repository.DidNotReceive().Add(Arg.Any<TElement>());
		_repository.DidNotReceive().Update(Arg.Any<TElement>());
		_groupRepository.DidNotReceive().Update(Arg.Any<TGroup>());
		AssertNoSave();
	}

	private void AssertNoSave() =>
		Assert.That(_unitOfWork.ReceivedCalls().Any(call =>
			call.GetMethodInfo().Name == nameof(ILocalUnitOfWork.SaveChanges)), Is.False);
}
