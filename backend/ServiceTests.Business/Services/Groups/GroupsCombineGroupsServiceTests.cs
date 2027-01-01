using Business.Models.Enums;
using Business.Models.Constants;
using Business.Contracts.Services;
using Business.Contracts.Utils.Merging;
using Business.Impl;
using Business.Models.Entities;
using Business.Models.Entities.Reporting;
using Business.Models.Entities.Base;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using DataAccess.Contracts.Repositories.Base;
using DataAccess.Core.Behaviors;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using Shared.Impl;
using Tests.Common.DiConfigurations;
using Business.Contracts.Base.Services;

namespace ServiceTests.Business.Services.Groups;

[TestFixture(typeof(AccountGroup), typeof(Account), typeof(IAccountGroupService), typeof(IAccountGroupRepository), Category = "Local")]
[TestFixture(typeof(CategoryGroup), typeof(Category), typeof(ICategoryGroupService), typeof(ICategoryGroupRepository), Category = "Local")]
[TestFixture(typeof(CorrespondentGroup), typeof(Correspondent), typeof(ICorrespondentGroupService), typeof(ICorrespondentGroupRepository), Category = "Local")]
[TestFixture(typeof(ProjectGroup), typeof(Project), typeof(IProjectGroupService), typeof(IProjectGroupRepository), Category = "Local")]
[TestFixture(typeof(TemplateGroup), typeof(Template), typeof(ITemplateGroupService), typeof(ITemplateGroupRepository), Category = "Local")]
[TestFixture(typeof(ReportGroup), typeof(Report), typeof(IReportGroupService), typeof(IReportGroupRepository), Category = "Local")]
public sealed class GroupsCombineGroupsServiceTests<TGroup, TElement, TService, TRepository>
	where TGroup : GroupEntity<TGroup, TElement>, new()
	where TElement : ElementEntity<TGroup, TElement>, new()
	where TService : class, IGroupService<TGroup, TElement>
	where TRepository : class, IGroupRepository<TGroup, TElement>
{
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private TService _service = null!;
	private TRepository _repository = null!;
	private IRepository<TElement> _elementRepository = null!;
	private ILocalUnitOfWork _unitOfWork = null!;
	private TGroup _parent = null!;
	private TGroup _group = null!;
	private TGroup _destination = null!;

	[SetUp]
	public void SetUp()
	{
		_repository = Substitute.For<TRepository>();
		_unitOfWork = Substitute.For<ILocalUnitOfWork>();
		switch (_repository)
		{
			case IAccountGroupRepository repository:
				_unitOfWork.AccountGroupRepo.Returns(repository);
				IAccountRepository accountRepository = Substitute.For<IAccountRepository>();
				_unitOfWork.AccountRepo.Returns(accountRepository);
				_elementRepository = (IRepository<TElement>)accountRepository;
				break;
			case ICategoryGroupRepository repository:
				_unitOfWork.CategoryGroupRepo.Returns(repository);
				ICategoryRepository categoryRepository = Substitute.For<ICategoryRepository>();
				_unitOfWork.CategoryRepo.Returns(categoryRepository);
				_elementRepository = (IRepository<TElement>)categoryRepository;
				break;
			case ICorrespondentGroupRepository repository:
				_unitOfWork.CorrespondentGroupRepo.Returns(repository);
				ICorrespondentRepository correspondentRepository = Substitute.For<ICorrespondentRepository>();
				_unitOfWork.CorrespondentRepo.Returns(correspondentRepository);
				_elementRepository = (IRepository<TElement>)correspondentRepository;
				break;
			case IProjectGroupRepository repository:
				_unitOfWork.ProjectGroupRepo.Returns(repository);
				IProjectRepository projectRepository = Substitute.For<IProjectRepository>();
				_unitOfWork.ProjectRepo.Returns(projectRepository);
				_elementRepository = (IRepository<TElement>)projectRepository;
				break;
			case ITemplateGroupRepository repository:
				_unitOfWork.TemplateGroupRepo.Returns(repository);
				ITemplateRepository templateRepository = Substitute.For<ITemplateRepository>();
				_unitOfWork.TemplateRepo.Returns(templateRepository);
				_elementRepository = (IRepository<TElement>)templateRepository;
				break;
			case IReportGroupRepository repository:
				_unitOfWork.ReportGroupRepo.Returns(repository);
				IReportRepository reportRepository = Substitute.For<IReportRepository>();
				_unitOfWork.ReportRepo.Returns(reportRepository);
				_elementRepository = (IRepository<TElement>)reportRepository;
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
		_parent = new TGroup { Id = Guid.NewGuid(), Name = "Parent" };
		_group = new TGroup
		{
			Id = Guid.NewGuid(),
			ParentId = _parent.Id,
			Parent = _parent,
			Name = "Old name",
			Description = "Old description",
			Order = 7,
			EditRevision = 1,
			ModificationType = ModificationType.None
		};
		_parent.Children.Add(_group);
		_parent.ParentId = _parent.Id;
		_parent.Parent = _parent;
		_destination = new TGroup { Id = Guid.NewGuid(), ParentId = _parent.Id, Name = "Destination" };
		_repository.GetById(_group.Id, CancellationToken.None).Returns(_group);
		_repository.GetById(_parent.Id, CancellationToken.None).Returns(_parent);
		_repository.GetWithContentsById(_destination.Id).Returns(_destination);
		_repository.GetWithContentsById(_group.Id).Returns(_group);
		_repository.GetWithContentsById(_parent.Id).Returns(_parent);
		_repository.GetWithChildrenById(_parent.Id).Returns(_parent);
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	[Test]
	public async Task Combine_MovesAllContentsAndSoftDeletesSourceInOneSave()
	{
		TGroup child = new() { Id = Guid.NewGuid(), ParentId = _group.Id, Parent = _group,
			Name = "Child", Description = "Keep", IsFavorite = true, EditRevision = _group.EditRevision };
		TGroup grandchild = new() { Id = Guid.NewGuid(), ParentId = child.Id };
		child.Children.Add(grandchild);
		TElement element = new() { Id = Guid.NewGuid(), GroupId = _group.Id, Group = _group,
			Name = "Element", Description = "Keep element", IsFavorite = true, EditRevision = _group.EditRevision };
		_group.Children.Add(child);
		_group.Elements.Add(element);
		long? originalRevision = _group.EditRevision;

		await _service.CombineGroups(_destination.Id, _group.Id);

		Assert.Multiple(() =>
		{
			Assert.That(child.ParentId, Is.EqualTo(_destination.Id));
			Assert.That(child.Parent, Is.SameAs(_destination));
			Assert.That(element.GroupId, Is.EqualTo(_destination.Id));
			Assert.That(element.Group, Is.SameAs(_destination));
			Assert.That(child.Name, Is.EqualTo("Child"));
			Assert.That(element.Name, Is.EqualTo("Element"));
			Assert.That(child.Order, Is.Zero);
			Assert.That(element.Order, Is.Zero);
			Assert.That(child.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
			Assert.That(element.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
			Assert.That(child.EditRevision, Is.EqualTo(originalRevision));
			Assert.That(element.EditRevision, Is.EqualTo(originalRevision));
			Assert.That(child.Description, Is.EqualTo("Keep"));
			Assert.That(element.Description, Is.EqualTo("Keep element"));
			Assert.That(child.IsFavorite && element.IsFavorite, Is.True);
			Assert.That(child.Children.Single(), Is.SameAs(grandchild));
			Assert.That(grandchild.ParentId, Is.EqualTo(child.Id));
			Assert.That(_group.Children, Is.Empty);
			Assert.That(_group.Elements, Is.Empty);
			Assert.That(_group.IsDeleted(), Is.True);
			Assert.That(_group.DeleteRevision, Is.EqualTo(0));
			Assert.That(_group.EditRevision, Is.EqualTo(originalRevision));
			Assert.That(_group.ParentId, Is.EqualTo(_parent.Id));
			Assert.That(_destination.Children, Does.Contain(child));
			Assert.That(_destination.Elements, Does.Contain(element));
		});
		_repository.Received(1).Update(child);
		_repository.Received(1).Update(_group);
		_repository.DidNotReceive().Update(grandchild);
		_elementRepository.Received(1).Update(element);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task Combine_Conflicts_AppendSuffixUntilUniqueIncludingDeletedNames(bool deleted)
	{
		_destination.Children.Add(new TGroup { Id = Guid.NewGuid(), Name = "Same", DeleteRevision = deleted ? 0 : null });
		_destination.Children.Add(new TGroup { Id = Guid.NewGuid(), Name = "Same_1", DeleteRevision = deleted ? 0 : null });
		_destination.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = "Same", DeleteRevision = deleted ? 0 : null });
		_destination.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = "Same_1", DeleteRevision = deleted ? 0 : null });
		TGroup child = new() { Id = Guid.NewGuid(), Name = "Same" };
		TElement element = new() { Id = Guid.NewGuid(), Name = "Same" };
		_group.Children.Add(child);
		_group.Elements.Add(element);
		await _service.CombineGroups(_destination.Id, _group.Id);
		Assert.That(child.Name, Is.EqualTo("Same_1_1"));
		Assert.That(element.Name, Is.EqualTo("Same"));
	}

	[Test]
	public async Task Combine_ConflictsBetweenIncomingItems_ProducesUniqueNames()
	{
		TGroup first = new() { Id = Guid.NewGuid(), Name = "Name", Order = 1 };
		TGroup second = new() { Id = Guid.NewGuid(), Name = "Name_1", Order = 2 };
		TElement firstElement = new() { Id = Guid.NewGuid(), Name = "Name", Order = 1 };
		TElement secondElement = new() { Id = Guid.NewGuid(), Name = "Name_1", Order = 2 };
		_destination.Children.Add(new TGroup { Id = Guid.NewGuid(), Name = "Name" });
		_destination.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = "Name" });
		_group.Children = [first, second];
		_group.Elements = [firstElement, secondElement];
		await _service.CombineGroups(_destination.Id, _group.Id);
		Assert.That(first.Name, Is.EqualTo("Name_1"));
		Assert.That(second.Name, Is.EqualTo("Name_1_1"));
		Assert.That(firstElement.Name, Is.EqualTo("Name"));
		Assert.That(secondElement.Name, Is.EqualTo("Name_1"));
	}

	[Test]
	public async Task Combine_GroupNamesAreCaseInsensitiveAndElementDuplicatesAllowed()
	{
		_destination.Children.Add(new TGroup { Id = Guid.NewGuid(), Name = "ITEM" });
		_destination.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = "Item" });
		TGroup child = new() { Id = Guid.NewGuid(), Name = "Item" };
		TElement element = new() { Id = Guid.NewGuid(), Name = "ITEM" };
		_group.Children.Add(child);
		_group.Elements.Add(element);
		await _service.CombineGroups(_destination.Id, _group.Id);
		Assert.That(child.Name, Is.EqualTo("Item_1"));
		Assert.That(element.Name, Is.EqualTo("ITEM"));
	}

	[Test]
	public async Task Combine_DeletedContents_AreMovedWithoutRestoringThem()
	{
		TGroup child = new() { Id = Guid.NewGuid(), Name = "Deleted child", DeleteRevision = 0 };
		TElement element = new() { Id = Guid.NewGuid(), Name = "Deleted element", DeleteRevision = 0 };
		_group.Children.Add(child);
		_group.Elements.Add(element);
		await _service.CombineGroups(_destination.Id, _group.Id);
		Assert.That(child.ParentId, Is.EqualTo(_destination.Id));
		Assert.That(element.GroupId, Is.EqualTo(_destination.Id));
		Assert.That(child.IsDeleted() && element.IsDeleted(), Is.True);
	}

	[Test]
	public async Task Combine_AppendsContentsAndNormalizesDestinationItems()
	{
		TGroup existing = new() { Id = Guid.NewGuid(), Name = "Existing", Order = 8 };
		TElement existingElement = new() { Id = Guid.NewGuid(), Name = "Existing", Order = 12 };
		_destination.Children.Add(existing);
		_destination.Elements.Add(existingElement);
		TGroup first = new() { Id = Guid.NewGuid(), Name = "First", Order = 2 };
		TGroup last = new() { Id = Guid.NewGuid(), Name = "Last", Order = 9 };
		TElement firstElement = new() { Id = Guid.NewGuid(), Name = "First", Order = 2 };
		TElement lastElement = new() { Id = Guid.NewGuid(), Name = "Last", Order = 9 };
		_group.Children = [last, first];
		_group.Elements = [lastElement, firstElement];
		await _service.CombineGroups(_destination.Id, _group.Id);
		Assert.That(first.Order, Is.EqualTo(1));
		Assert.That(last.Order, Is.EqualTo(2));
		Assert.That(firstElement.Order, Is.EqualTo(1));
		Assert.That(lastElement.Order, Is.EqualTo(2));
		Assert.That(existing.Order, Is.Zero);
		Assert.That(existingElement.Order, Is.Zero);
		_repository.Received(1).Update(existing);
		_elementRepository.Received(1).Update(existingElement);
	}

	[Test]
	public async Task Combine_EmptySource_StillDeletesSource()
	{
		await _service.CombineGroups(_destination.Id, _group.Id);
		Assert.That(_group.IsDeleted(), Is.True);
		_repository.Received(1).Update(_group);
		_elementRepository.DidNotReceive().Update(Arg.Any<TElement>());
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task Combine_IntoParentRoot_AllowsAndExcludesRootSelfReference()
	{
		_parent.Children.Add(_parent);
		_parent.Order = int.MaxValue;
		TGroup child = new() { Id = Guid.NewGuid(), Name = _parent.Name };
		_group.Children.Add(child);
		await _service.CombineGroups(_parent.Id, _group.Id);
		Assert.That(child.ParentId, Is.EqualTo(_parent.Id));
		Assert.That(child.Name, Is.EqualTo(_parent.Name));
		Assert.That(_group.IsDeleted(), Is.True);
	}

	[TestCase(true)]
	[TestCase(false)]
	public void Combine_EmptyIdentifier_RejectsBeforeLookup(bool emptySource)
	{
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.CombineGroups(
			emptySource ? _destination.Id : Guid.Empty, emptySource ? Guid.Empty : _group.Id));
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[Test]
	public async Task Combine_SameGroup_ReturnsBeforeLookup()
	{
		await _service.CombineGroups(_group.Id, _group.Id);
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[TestCase(true, true)]
	[TestCase(true, false)]
	[TestCase(false, true)]
	[TestCase(false, false)]
	public void Combine_MissingOrDeletedGroup_Rejects(bool source, bool deleted)
	{
		TGroup target = source ? _group : _destination;
		if (deleted) { target.DeleteRevision = 0; }
		else { _repository.GetWithContentsById(target.Id).Returns((TGroup?)null); }
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.CombineGroups(_destination.Id, _group.Id));
		AssertNoWrites();
	}

	[Test]
	public void Combine_RootSource_Rejects()
	{
		_group.ParentId = _group.Id;
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.CombineGroups(_destination.Id, _group.Id));
		AssertNoWrites();
	}

	[TestCase(1)]
	[TestCase(4)]
	public void Combine_IntoDescendant_RejectsCycle(int depth)
	{
		TGroup ancestor = _destination;
		for (int i = 1; i < depth; i++)
		{
			TGroup next = new() { Id = Guid.NewGuid() };
			ancestor.ParentId = next.Id;
			_repository.GetById(next.Id, CancellationToken.None).Returns(next);
			ancestor = next;
		}
		ancestor.ParentId = _group.Id;
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.CombineGroups(_destination.Id, _group.Id));
		AssertNoWrites();
	}

	[Test]
	public void Combine_ExistingDestinationCycle_RejectsWithoutLooping()
	{
		TGroup ancestor = new() { Id = Guid.NewGuid(), ParentId = _destination.Id };
		_destination.ParentId = ancestor.Id;
		_repository.GetById(ancestor.Id, CancellationToken.None).Returns(ancestor);
		_repository.GetById(_destination.Id, CancellationToken.None).Returns(_destination);
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.CombineGroups(_destination.Id, _group.Id));
		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void Combine_MissingOrDeletedAncestor_Rejects(bool deleted)
	{
		if (deleted) { _parent.DeleteRevision = 0; }
		else { _repository.GetById(_parent.Id, CancellationToken.None).Returns((TGroup?)null); }
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.CombineGroups(_destination.Id, _group.Id));
		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task Combine_ExtremeOrder_NormalizesWithoutOverflow(bool elements)
	{
		TGroup child = new() { Id = Guid.NewGuid(), Name = "Child", ParentId = _group.Id };
		TElement element = new() { Id = Guid.NewGuid(), Name = "Element", GroupId = _group.Id };
		_group.Children.Add(child);
		_group.Elements.Add(element);
		if (elements) { _destination.Elements.Add(new TElement { Id = Guid.NewGuid(), Order = int.MaxValue }); }
		else { _destination.Children.Add(new TGroup { Id = Guid.NewGuid(), Order = int.MaxValue }); }
		await _service.CombineGroups(_destination.Id, _group.Id);
		Assert.That(child.Order, Is.EqualTo(elements ? 0 : 1));
		Assert.That(element.Order, Is.EqualTo(elements ? 1 : 0));
		Assert.That(_group.IsDeleted(), Is.True);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public void Combine_ElementUpdateFails_DoesNotSaveOrDeleteSource()
	{
		_group.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = "Element" });
		_elementRepository.When(repository => repository.Update(Arg.Any<TElement>()))
			.Do(_ => throw new InvalidOperationException("Update failed."));
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.CombineGroups(_destination.Id, _group.Id));
		Assert.That(_group.IsDeleted(), Is.False);
		AssertNoSave();
	}

	[Test]
	public void Combine_SaveFails_PropagatesFailure()
	{
		_unitOfWork.SaveChanges().ThrowsAsync(new InvalidOperationException("Save failed."));
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.CombineGroups(_destination.Id, _group.Id));
	}

	[Test]
	public async Task Combine_PreservesRevisionsAndNormalizesSourceSiblings(
		[Values(null, 0L, 7L)] long? revision,
		[Values(ModificationType.None, ModificationType.Order)] ModificationType flags)
	{
		_group.EditRevision = revision;
		_group.ModificationType = flags;
		TGroup sibling = new() { Id = Guid.NewGuid(), Name = "Sibling", Order = 8,
			EditRevision = 9, ModificationType = ModificationType.Content };
		TGroup deleted = new() { Id = Guid.NewGuid(), Order = 20, DeleteRevision = 0 };
		_parent.Children.Add(sibling);
		_parent.Children.Add(deleted);
		TGroup child = new() { Id = Guid.NewGuid(), Name = "Child", EditRevision = revision, ModificationType = flags };
		TElement element = new() { Id = Guid.NewGuid(), Name = "Element", EditRevision = revision, ModificationType = flags };
		_group.Children.Add(child);
		_group.Elements.Add(element);
		await _service.CombineGroups(_destination.Id, _group.Id);
		Assert.Multiple(() =>
		{
			Assert.That(_group.EditRevision, Is.EqualTo(revision));
			Assert.That(_group.DeleteRevision, Is.EqualTo(0));
			Assert.That(_group.ModificationType, Is.EqualTo(flags));
			Assert.That(child.EditRevision, Is.EqualTo(revision));
			Assert.That(element.EditRevision, Is.EqualTo(revision));
			Assert.That(child.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
			Assert.That(element.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
			Assert.That(sibling.Order, Is.Zero);
			Assert.That(sibling.EditRevision, Is.EqualTo(9));
			Assert.That(sibling.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
			Assert.That(deleted.Order, Is.EqualTo(20));
		});
		_repository.Received(1).Update(sibling);
		_repository.DidNotReceive().Update(deleted);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task Combine_IntoParent_ExcludesDeletedSourceFromOrder()
	{
		TGroup existing = new() { Id = Guid.NewGuid(), Name = "Existing", Order = 10 };
		TGroup child = new() { Id = Guid.NewGuid(), Name = "Child", Order = 3 };
		_parent.Children.Add(existing);
		_group.Children.Add(child);
		await _service.CombineGroups(_parent.Id, _group.Id);
		Assert.That(existing.Order, Is.Zero);
		Assert.That(child.Order, Is.EqualTo(1));
		_repository.Received(1).Update(existing);
		_repository.Received(1).Update(child);
		_repository.Received(1).Update(_group);
	}

	[Test]
	public void Combine_FixedRootId_RejectsEvenWithInvalidParent()
	{
		_group.Id = _group switch
		{
			AccountGroup => RootsIds.AccountGroupId,
			CategoryGroup => RootsIds.CategoryGroupId,
			CorrespondentGroup => RootsIds.CorrespondentGroupId,
			ProjectGroup => RootsIds.ProjectGroupId,
			TemplateGroup => RootsIds.TemplateGroupId,
			ReportGroup => RootsIds.ReportGroupId,
			_ => throw new InvalidOperationException()
		};
		_repository.GetWithContentsById(_group.Id).Returns(_group);
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.CombineGroups(_destination.Id, _group.Id));
		AssertNoWrites();
	}

	[Test]
	public async Task Combine_EqualEmptyIds_ReturnsWithoutLookup()
	{
		await _service.CombineGroups(Guid.Empty, Guid.Empty);
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	private void AssertNoWrites()
	{
		_repository.DidNotReceive().Update(Arg.Any<TGroup>());
		_elementRepository.DidNotReceive().Update(Arg.Any<TElement>());
		AssertNoSave();
	}

	private void AssertNoSave() =>
		Assert.That(_unitOfWork.ReceivedCalls().Any(call =>
			call.GetMethodInfo().Name == nameof(ILocalUnitOfWork.SaveChanges)), Is.False);
}
