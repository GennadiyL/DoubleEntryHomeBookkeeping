using Business.Models.Enums;
using Business.Models.Constants;
using Business.Contracts.Services;
using Business.Contracts.Utils.Merging;
using Business.Impl;
using Business.Models.Entities;
using Business.Models.Entities.Reporting;
using Business.Models.Entities.Base;
using Business.Models.Entities.Interfaces;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using DataAccess.Contracts.Repositories.Base;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using Shared.Contracts;
using Shared.Impl;
using Tests.Common.DiConfigurations;
using Business.Contracts.Base.Services;
using Business.Contracts.Services.Trees;

namespace ServiceTests.Business.Services.Groups;

[TestFixture(typeof(AccountGroup), typeof(Account), typeof(IAccountGroupService), typeof(IAccountGroupRepository), Category = "Local")]
[TestFixture(typeof(CategoryGroup), typeof(Category), typeof(ICategoryGroupService), typeof(ICategoryGroupRepository), Category = "Local")]
[TestFixture(typeof(CorrespondentGroup), typeof(Correspondent), typeof(ICorrespondentGroupService), typeof(ICorrespondentGroupRepository), Category = "Local")]
[TestFixture(typeof(ProjectGroup), typeof(Project), typeof(IProjectGroupService), typeof(IProjectGroupRepository), Category = "Local")]
[TestFixture(typeof(TemplateGroup), typeof(Template), typeof(ITemplateGroupService), typeof(ITemplateGroupRepository), Category = "Local")]
[TestFixture(typeof(ReportGroup), typeof(Report), typeof(IReportGroupService), typeof(IReportGroupRepository), Category = "Local")]
public sealed class GroupsDeleteServiceTests<TGroup, TElement, TService, TRepository>
	where TGroup : GroupEntity<TGroup, TElement>, new()
	where TElement : ElementEntity<TGroup, TElement>, new()
	where TService : class, IGroupService<TGroup, TElement>, IUpdateEntityService<GroupParam>
	where TRepository : class, IGroupRepository<TGroup, TElement>
{
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private TService _service = null!;
	private TRepository _repository = null!;
	private ILocalUnitOfWork _unitOfWork = null!;
	private TGroup _parent = null!;
	private TGroup _group = null!;

	[SetUp]
	public void SetUp()
	{
		_repository = Substitute.For<TRepository>();
		_unitOfWork = Substitute.For<ILocalUnitOfWork>();
		switch (_repository)
		{
			case IAccountGroupRepository repository: _unitOfWork.AccountGroupRepo.Returns(repository); break;
			case ICategoryGroupRepository repository: _unitOfWork.CategoryGroupRepo.Returns(repository); break;
			case ICorrespondentGroupRepository repository: _unitOfWork.CorrespondentGroupRepo.Returns(repository); break;
			case IProjectGroupRepository repository: _unitOfWork.ProjectGroupRepo.Returns(repository); break;
			case ITemplateGroupRepository repository: _unitOfWork.TemplateGroupRepo.Returns(repository); break;
			case IReportGroupRepository repository: _unitOfWork.ReportGroupRepo.Returns(repository); break;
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
		_repository.GetWithContentsById(_group.Id).Returns(_group);
		_repository.GetWithChildrenById(_parent.Id).Returns(_parent);
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	[Test]
	public async Task Delete_EmptyGroup_SoftDeletesAndPreservesOtherFields()
	{
		Guid id = _group.Id;
		long? originalRevision = _group.EditRevision;
		_group.IsFavorite = true;

		await _service.Delete(id);

		_repository.Received(1).Update(Arg.Is<TGroup>(group =>
			group.Id == id && group.IsDeleted() && group.DeleteRevision == 0 &&
			group.EditRevision == originalRevision && group.ParentId == _parent.Id &&
			ReferenceEquals(group.Parent, _parent) && group.Order == 7 &&
			group.Name == "Old name" && group.Description == "Old description" && group.IsFavorite &&
			group.ModificationType == ModificationType.None));
		await _repository.Received(1).GetWithContentsById(id);
		await _unitOfWork.Received(1).SaveChanges();
		_repository.DidNotReceive().Add(Arg.Any<TGroup>());
	}

	[Test]
	public void Delete_EmptyId_RejectsBeforeLookup()
	{
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Delete(Guid.Empty));
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoWrites(false);
	}

	[Test]
	public void Delete_MissingGroup_RejectsWithoutSaving()
	{
		_repository.GetWithContentsById(_group.Id).Returns((TGroup?)null);
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.Delete(_group.Id));
		AssertNoWrites(false);
	}

	[TestCase(0L)]
	[TestCase(9L)]
	public void Delete_AlreadyDeleted_RejectsWithoutSaving(long revision)
	{
		_group.DeleteRevision = revision;
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.Delete(_group.Id));
		AssertNoWrites(true);
	}

	[TestCase(false)]
	[TestCase(true)]
	public void Delete_Root_RejectsEvenWhenEmpty(bool containsSelf)
	{
		_group.ParentId = _group.Id;
		_group.Parent = _group;
		if (containsSelf)
		{
			_group.Children.Add(_group);
		}
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Delete(_group.Id));
		AssertNoWrites(false);
	}

	[Test]
	public void Delete_ActiveChildGroup_RejectsWithoutCascading()
	{
		TGroup child = new() { Id = Guid.NewGuid(), ParentId = _group.Id };
		_group.Children.Add(child);
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Delete(_group.Id));
		Assert.That(child.IsDeleted(), Is.False);
		AssertNoWrites(false);
	}

	[Test]
	public void Delete_ActiveElement_RejectsWithoutCascading()
	{
		TElement element = new() { Id = Guid.NewGuid(), GroupId = _group.Id };
		_group.Elements.Add(element);
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Delete(_group.Id));
		Assert.That(element.IsDeleted(), Is.False);
		AssertNoWrites(false);
	}

	[Test]
	public async Task Delete_OnlyDeletedContents_AllowsDeletionWithoutChangingContents()
	{
		TGroup child = new() { Id = Guid.NewGuid(), DeleteRevision = 0 };
		TElement element = new() { Id = Guid.NewGuid(), DeleteRevision = 0 };
		_group.Children.Add(child);
		_group.Elements.Add(element);
		await _service.Delete(_group.Id);
		_repository.Received(1).Update(_group);
		Assert.That(child.ModificationType, Is.EqualTo(ModificationType.None));
		Assert.That(element.ModificationType, Is.EqualTo(ModificationType.None));
		await _unitOfWork.Received(1).SaveChanges();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void Delete_MixedContents_RejectsWhenAnyContentIsActive(bool activeElement)
	{
		_group.Children.Add(new TGroup { Id = Guid.NewGuid(), DeleteRevision = 0 });
		_group.Children.Add(new TGroup { Id = Guid.NewGuid(), DeleteRevision = activeElement ? 0 : null });
		_group.Elements.Add(new TElement { Id = Guid.NewGuid(), DeleteRevision = 0 });
		_group.Elements.Add(new TElement { Id = Guid.NewGuid(), DeleteRevision = activeElement ? null : 0 });
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Delete(_group.Id));
		AssertNoWrites(false);
	}

	[Test]
	public async Task Delete_NeverSubmittedGroup_SoftDeletesAndRetainsIdentity()
	{
		_group.EditRevision = null;
		await _service.Delete(_group.Id);
		_repository.Received(1).Update(_group);
		Assert.That(_group.DeleteRevision, Is.EqualTo(0));
		Assert.That(_group.EditRevision, Is.Null);
		Assert.That(_group.ModificationType, Is.EqualTo(ModificationType.None));
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task Delete_PreservesRevisionAndFlags(
		[Values(null, 0L, 7L)] long? revision,
		[Values(ModificationType.None, ModificationType.Content, ModificationType.Order,
			ModificationType.Content | ModificationType.Order)] ModificationType flags)
	{
		_group.EditRevision = revision;
		_group.ModificationType = flags;
		await _service.Delete(_group.Id);
		_repository.Received(1).Update(Arg.Is<TGroup>(group =>
			group.Id == _group.Id && group.EditRevision == revision && group.DeleteRevision == 0 &&
			group.ModificationType == (flags)));
		await _unitOfWork.Received(1).SaveChanges();
	}

	[TestCase(null)]
	[TestCase(0L)]
	[TestCase(7L)]
	public async Task Delete_NormalizesOnlyLiveSiblingsAndPreservesContentFlags(long? revision)
	{
		_group.EditRevision = revision;
		TGroup unchanged = new() { Id = Guid.NewGuid(), Order = 0, EditRevision = 3 };
		TGroup shifted = new()
		{
			Id = Guid.NewGuid(), Order = 8, EditRevision = 4,
			ModificationType = ModificationType.Content
		};
		TGroup deleted = new() { Id = Guid.NewGuid(), Order = 20, DeleteRevision = 0 };
		_parent.Order = 50;
		_parent.Children = [_parent, shifted, _group, deleted, unchanged];
		await _service.Delete(_group.Id);
		Assert.Multiple(() =>
		{
			Assert.That(shifted.Order, Is.EqualTo(1));
			Assert.That(shifted.EditRevision, Is.EqualTo(4));
			Assert.That(shifted.DeleteRevision, Is.Null);
			Assert.That(shifted.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
			Assert.That(unchanged.Order, Is.Zero);
			Assert.That(unchanged.ModificationType, Is.EqualTo(ModificationType.None));
			Assert.That(deleted.Order, Is.EqualTo(20));
			Assert.That(deleted.ModificationType, Is.EqualTo(ModificationType.None));
			Assert.That(_parent.Order, Is.EqualTo(50));
		});
		_repository.Received(1).Update(shifted);
		_repository.DidNotReceive().Update(unchanged);
		_repository.DidNotReceive().Update(deleted);
		_repository.DidNotReceive().Update(_parent);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task Delete_EqualSiblingOrders_UsesCanonicalGuidOrder()
	{
		TGroup first = new() { Id = Guid.Parse("00000001-0000-0000-0000-000000000000"), Order = 5 };
		TGroup second = new() { Id = Guid.Parse("80000000-0000-0000-0000-000000000000"), Order = 5 };
		_parent.Children = [second, _group, first];
		await _service.Delete(_group.Id);
		Assert.That(first.Order, Is.Zero);
		Assert.That(second.Order, Is.EqualTo(1));
		Assert.That(first.ModificationType, Is.EqualTo(ModificationType.Order));
		Assert.That(second.ModificationType, Is.EqualTo(ModificationType.Order));
	}

	[TestCase(false)]
	[TestCase(true)]
	public void Delete_InvalidParent_RejectsBeforeChanges(bool isDeleted)
	{
		if (isDeleted)
		{
			_parent.DeleteRevision = 0;
		}
		else
		{
			_repository.GetWithChildrenById(_parent.Id).Returns((TGroup?)null);
		}
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Delete(_group.Id));
		AssertNoWrites(false);
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task Delete_NewGroupWithDeletedContents_SoftDeletesWithoutCascading(bool elementReference)
	{
		_group.EditRevision = null;
		if (elementReference)
		{
			_group.Elements.Add(new TElement { Id = Guid.NewGuid(), DeleteRevision = 0 });
		}
		else
		{
			_group.Children.Add(new TGroup { Id = Guid.NewGuid(), DeleteRevision = 0 });
		}
		await _service.Delete(_group.Id);
		_repository.Received(1).Update(_group);
		Assert.That(_group.DeleteRevision, Is.EqualTo(0));
		Assert.That(_group.EditRevision, Is.Null);
		Assert.That(_group.Children.All(child => child.DeleteRevision == 0 && child.ModificationType == ModificationType.None), Is.True);
		Assert.That(_group.Elements.All(element => element.DeleteRevision == 0 && element.ModificationType == ModificationType.None), Is.True);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public void Delete_FixedRootId_RejectsEvenWithInvalidParent()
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
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Delete(_group.Id));
		AssertNoWrites(false);
	}

	[Test]
	public void Delete_LookupFails_PropagatesFailureWithoutWrites()
	{
		_repository.GetWithContentsById(_group.Id).ThrowsAsync(new InvalidOperationException("Read failed."));
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.Delete(_group.Id));
		AssertNoWrites(false);
	}

	[Test]
	public void Delete_SaveFails_PropagatesFailure()
	{
		_unitOfWork.SaveChanges().ThrowsAsync(new InvalidOperationException("Save failed."));
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.Delete(_group.Id));
	}

	private void AssertNoWrites(bool expectedDeleted)
	{
		_repository.DidNotReceive().Add(Arg.Any<TGroup>());
		_repository.DidNotReceive().Update(Arg.Any<TGroup>());
		Assert.That(_unitOfWork.ReceivedCalls().Any(call =>
			call.GetMethodInfo().Name == nameof(ILocalUnitOfWork.SaveChanges)), Is.False);
		Assert.That(_group.IsDeleted(), Is.EqualTo(expectedDeleted));
		Assert.That(_group.ModificationType, Is.EqualTo(ModificationType.None));
	}
}
