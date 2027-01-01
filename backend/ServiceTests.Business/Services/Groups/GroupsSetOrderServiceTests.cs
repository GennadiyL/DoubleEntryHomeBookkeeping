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
public sealed class GroupsSetOrderServiceTests<TGroup, TElement, TService, TRepository>
	where TGroup : GroupEntity<TGroup, TElement>, new()
	where TElement : ElementEntity<TGroup, TElement>, new()
	where TService : class, IGroupService<TGroup, TElement>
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
		_parent.Children =
		[
			new TGroup { Id = Guid.NewGuid(), ParentId = _parent.Id, Order = 0 },
			new TGroup { Id = _group.Id, ParentId = _parent.Id, Order = 1 },
			new TGroup { Id = Guid.NewGuid(), ParentId = _parent.Id, Order = 2 }
		];
		_repository.GetById(_group.Id, CancellationToken.None).Returns(_group);
		_repository.GetWithChildrenById(_parent.Id).Returns(_parent);
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	[TestCase(0, 0)]
	[TestCase(0, 1)]
	[TestCase(0, 2)]
	[TestCase(1, 0)]
	[TestCase(1, 1)]
	[TestCase(1, 2)]
	[TestCase(2, 0)]
	[TestCase(2, 1)]
	[TestCase(2, 2)]
	public async Task SetOrder_ValidPosition_MovesTargetAndPersistsOnlyChangedSiblings(int from, int to)
	{
		List<TGroup> siblings = [.. _parent.Children];
		TGroup target = siblings[from];
		_repository.GetById(target.Id, CancellationToken.None).Returns(target);
		List<Guid> expected = [.. siblings.Select(child => child.Id)];
		expected.RemoveAt(from);
		expected.Insert(to, target.Id);
		Dictionary<Guid, int> originalOrders = siblings.ToDictionary(child => child.Id, child => child.Order);
		long before = 1;
		foreach (TGroup sibling in siblings)
		{
			sibling.Name = "Keep name";
			sibling.Description = "Keep description";
			sibling.IsFavorite = true;
			sibling.EditRevision = before;
			sibling.ModificationType = ModificationType.None;
		}

		await _service.SetOrder(target.Id, to);

		Assert.That(siblings.OrderBy(child => child.Order).Select(child => child.Id), Is.EqualTo(expected));
		Assert.That(siblings.OrderBy(child => child.Order).Select(child => child.Order), Is.EqualTo((int[])[0, 1, 2]));
		foreach (TGroup sibling in siblings)
		{
			if (sibling.Order == originalOrders[sibling.Id])
			{
				_repository.DidNotReceive().Update(Arg.Is<TGroup>(value => value.Id == sibling.Id));
				Assert.That(sibling.ModificationType, Is.EqualTo(ModificationType.None));
			}
			else
			{
				_repository.Received(1).Update(sibling);
				Assert.That(sibling.ModificationType, Is.EqualTo(ModificationType.Order));
			}
			Assert.Multiple(() =>
			{
				Assert.That(sibling.EditRevision, Is.EqualTo(before));
				Assert.That(sibling.ParentId, Is.EqualTo(_parent.Id));
				Assert.That(sibling.Name, Is.EqualTo("Keep name"));
				Assert.That(sibling.Description, Is.EqualTo("Keep description"));
				Assert.That(sibling.IsFavorite, Is.True);
				Assert.That(sibling.IsDeleted(), Is.False);
			});
		}
		await _unitOfWork.Received(from == to ? 0 : 1).SaveChanges();
		_repository.DidNotReceive().Add(Arg.Any<TGroup>());
	}

	[Test]
	public async Task SetOrder_SeparateTargetInstance_UpdatesTheLoadedSibling()
	{
		await _service.SetOrder(_group.Id, 0);
		TGroup target = _parent.Children.Single(child => child.Id == _group.Id);
		Assert.That(target.Order, Is.Zero);
		_repository.Received(1).Update(target);
		Assert.That(_group.Order, Is.EqualTo(7));
	}

	[Test]
	public async Task SetOrder_GappedOrders_NormalizesAndUsesRequestedPosition()
	{
		List<TGroup> siblings = [.. _parent.Children];
		siblings[0].Order = 10;
		siblings[1].Order = 30;
		siblings[2].Order = 90;
		await _service.SetOrder(_group.Id, 2);
		Assert.That(siblings.Select(child => child.Order), Is.EqualTo((int[])[0, 2, 1]));
		foreach (TGroup sibling in siblings)
		{
			_repository.Received(1).Update(sibling);
		}
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task SetOrder_DuplicateAndExtremeOrders_ProducesContiguousPositions()
	{
		List<TGroup> siblings = [.. _parent.Children];
		siblings[0].Order = 0;
		siblings[1].Order = 0;
		siblings[2].Order = int.MaxValue;
		await _service.SetOrder(_group.Id, 2);
		Assert.That(siblings.Single(child => child.Id == _group.Id).Order, Is.EqualTo(2));
		Assert.That(siblings.Select(child => child.Order).Order(), Is.EqualTo((int[])[0, 1, 2]));
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task SetOrder_DeletedSiblingAndSelfParentRoot_AreExcluded()
	{
		TGroup deleted = new() { Id = Guid.NewGuid(), Order = 2, DeleteRevision = 0 };
		_parent.Children.Add(deleted);
		_parent.ParentId = _parent.Id;
		_parent.Children.Add(_parent);
		await _service.SetOrder(_group.Id, 2);
		Assert.That(_parent.Order, Is.Zero);
		Assert.That(deleted.Order, Is.EqualTo(2));
		Assert.That(deleted.ModificationType, Is.EqualTo(ModificationType.None));
		_repository.DidNotReceive().Update(_parent);
		_repository.DidNotReceive().Update(deleted);
	}

	[Test]
	public async Task SetOrder_OnlyChildAtPositionZero_DoesNotSave()
	{
		TGroup target = _parent.Children.Single(child => child.Id == _group.Id);
		target.Order = 0;
		_parent.Children = [target];
		await _service.SetOrder(_group.Id, 0);
		AssertNoWrites();
	}

	[TestCase(-1)]
	[TestCase(int.MinValue)]
	public void SetOrder_NegativePosition_RejectsBeforeLookup(int order)
	{
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.SetOrder(_group.Id, order));
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[Test]
	public void SetOrder_EmptyId_RejectsBeforeLookup()
	{
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.SetOrder(Guid.Empty, 1));
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[TestCase(3)]
	[TestCase(int.MaxValue)]
	public void SetOrder_PositionExceedsActiveCount_RejectsWithoutChanges(int order)
	{
		_parent.Children.Add(new TGroup { Id = Guid.NewGuid(), DeleteRevision = 0 });
		_parent.Children.Add(_parent);
		int[] before = [.. _parent.Children.Select(child => child.Order)];
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.SetOrder(_group.Id, order));
		Assert.That(_parent.Children.Select(child => child.Order), Is.EqualTo(before));
		AssertNoWrites();
	}

	[Test]
	public void SetOrder_MissingGroup_RejectsWithoutSaving()
	{
		_repository.GetById(_group.Id, CancellationToken.None).Returns((TGroup?)null);
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.SetOrder(_group.Id, 0));
		AssertNoWrites();
	}

	[TestCase(0L)]
	[TestCase(9L)]
	public void SetOrder_DeletedGroup_RejectsWithoutSaving(long revision)
	{
		_group.DeleteRevision = revision;
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.SetOrder(_group.Id, 0));
		AssertNoWrites();
	}

	[Test]
	public void SetOrder_Root_RejectsWithoutSaving()
	{
		_group.ParentId = _group.Id;
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.SetOrder(_group.Id, 0));
		AssertNoWrites();
	}

	[Test]
	public void SetOrder_MissingParent_RejectsWithoutSaving()
	{
		_repository.GetWithChildrenById(_parent.Id).Returns((TGroup?)null);
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.SetOrder(_group.Id, 0));
		AssertNoWrites();
	}

	[Test]
	public void SetOrder_DeletedParent_RejectsWithoutSaving()
	{
		_parent.DeleteRevision = 0;
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.SetOrder(_group.Id, 0));
		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void SetOrder_TargetAbsentFromActiveSiblings_RejectsWithoutSaving(bool deleted)
	{
		TGroup target = _parent.Children.Single(child => child.Id == _group.Id);
		if (deleted)
		{
			target.DeleteRevision = 0;
		}
		else
		{
			_parent.Children.Remove(target);
		}
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.SetOrder(_group.Id, 0));
		AssertNoWrites();
	}

	[Test]
	public async Task SetOrder_PreservesExistingFlagsAndRevision(
		[Values(null, 0L, 7L)] long? revision,
		[Values(ModificationType.None, ModificationType.Content, ModificationType.Order,
			ModificationType.Content | ModificationType.Order)] ModificationType flags)
	{
		TGroup target = _parent.Children.Single(child => child.Id == _group.Id);
		target.EditRevision = revision;
		target.ModificationType = flags;
		await _service.SetOrder(_group.Id, 0);
		Assert.That(target.EditRevision, Is.EqualTo(revision));
		Assert.That(target.DeleteRevision, Is.Null);
		Assert.That(target.ModificationType, Is.EqualTo(flags | ModificationType.Order));
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task SetOrder_EqualOrders_UsesCanonicalGuidTieBreak()
	{
		TGroup first = new() { Id = Guid.Parse("00000001-0000-0000-0000-000000000000"), Order = 5 };
		TGroup second = new() { Id = Guid.Parse("80000000-0000-0000-0000-000000000000"), Order = 5 };
		TGroup target = _parent.Children.Single(child => child.Id == _group.Id);
		target.Order = 10;
		_parent.Children = [second, target, first];
		await _service.SetOrder(_group.Id, 2);
		Assert.That(first.Order, Is.Zero);
		Assert.That(second.Order, Is.EqualTo(1));
		Assert.That(target.Order, Is.EqualTo(2));
	}

	[Test]
	public void SetOrder_FixedRootId_RejectsEvenWithInvalidParent()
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
		_repository.GetById(_group.Id, CancellationToken.None).Returns(_group);
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.SetOrder(_group.Id, 0));
		AssertNoWrites();
	}

	[Test]
	public void SetOrder_ParentLookupFails_PropagatesFailureWithoutWrites()
	{
		_repository.GetWithChildrenById(_parent.Id).ThrowsAsync(new InvalidOperationException("Read failed."));
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.SetOrder(_group.Id, 0));
		AssertNoWrites();
	}

	[Test]
	public void SetOrder_SaveFails_PropagatesFailure()
	{
		_unitOfWork.SaveChanges().ThrowsAsync(new InvalidOperationException("Save failed."));
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.SetOrder(_group.Id, 0));
	}

	private void AssertNoWrites()
	{
		_repository.DidNotReceive().Add(Arg.Any<TGroup>());
		_repository.DidNotReceive().Update(Arg.Any<TGroup>());
		Assert.That(_unitOfWork.ReceivedCalls().Any(call =>
			call.GetMethodInfo().Name == nameof(ILocalUnitOfWork.SaveChanges)), Is.False);
	}
}
