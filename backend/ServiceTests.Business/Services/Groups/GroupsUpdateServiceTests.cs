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
public sealed class GroupsUpdateServiceTests<TGroup, TElement, TService, TRepository>
	where TGroup : GroupEntity<TGroup, TElement>, new()
	where TElement : class, IElementEntity<TGroup, TElement>, ICatalogEntity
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
	private GroupParam _param = null!;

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
		_repository.GetWithChildrenById(_parent.Id).Returns(_parent);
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
		_repository.GetById(_group.Id, CancellationToken.None).Returns(_group);
		_param = new GroupParam
		{
			ParentId = _parent.Id,
			Name = "Savings",
			Description = "Household savings",
			IsFavorite = true
		};
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	[Test]
	public async Task Update_ValidInput_ChangesEditableFieldsAndPreservesIdentityAndOrder()
	{
		Guid id = _group.Id;
		long? originalRevision = _group.EditRevision;
		await _service.Update(id, _param);

		_repository.Received(1).Update(Arg.Is<TGroup>(group =>
			group.Id == id && group.ParentId == _parent.Id &&
			ReferenceEquals(group.Parent, _parent) &&
			group.Name == _param.Name && group.Description == _param.Description &&
			group.IsFavorite && !group.IsDeleted() && group.Order == 7 &&
			group.EditRevision == originalRevision && group.ModificationType == ModificationType.Content));
		_repository.DidNotReceive().Add(Arg.Any<TGroup>());
		await _unitOfWork.Received(1).SaveChanges();
		await _repository.Received(1).GetById(id, CancellationToken.None);
		await _repository.Received(1).GetWithChildrenById(_parent.Id);
	}

	[Test]
	public async Task Update_UnchangedName_ExcludesCurrentGroupById()
	{
		_param.Name = _group.Name;
		_parent.Children = [new TGroup { Id = _group.Id, Name = _group.Name }];
		await _service.Update(_group.Id, _param);
		_repository.Received(1).Update(_group);
	}

	[TestCase(false)]
	[TestCase(true)]
	public void Update_DuplicateSibling_RejectsWithoutChangingGroup(bool isDeleted)
	{
		_parent.Children.Add(new TGroup { Id = Guid.NewGuid(), Name = _param.Name, DeleteRevision = isDeleted ? 0 : null });
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Update(_group.Id, _param));
		AssertNoChangesOrWrites();
	}

	[TestCase(null)]
	[TestCase("")]
	[TestCase("   ")]
	public void Update_InvalidName_RejectsBeforeLookup(string? name)
	{
		_param.Name = name!;
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Update(_group.Id, _param));
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoChangesOrWrites();
	}

	[Test]
	public void Update_NullInput_RejectsBeforeLookup()
	{
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Update(_group.Id, null!));
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoChangesOrWrites();
	}

	[Test]
	public void Update_EmptyId_RejectsBeforeLookup()
	{
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Update(Guid.Empty, _param));
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoChangesOrWrites();
	}

	[Test]
	public void Update_EmptyParentId_RejectsBeforeLookup()
	{
		_param.ParentId = Guid.Empty;
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Update(_group.Id, _param));
		Assert.That(_repository.ReceivedCalls(), Is.Empty);
		AssertNoChangesOrWrites();
	}

	[Test]
	public void Update_MissingGroup_RejectsWithoutSaving()
	{
		_repository.GetById(_group.Id, CancellationToken.None).Returns((TGroup?)null);
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.Update(_group.Id, _param));
		AssertNoChangesOrWrites();
	}

	[Test]
	public void Update_DeletedGroup_RejectsWithoutSaving()
	{
		_group.DeleteRevision = 0;
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.Update(_group.Id, _param));
		AssertNoChangesOrWrites();
	}

	[Test]
	public void Update_ChangedParent_RejectsWithoutSaving()
	{
		_param.ParentId = Guid.NewGuid();
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Update(_group.Id, _param));
		Assert.That(_group.ParentId, Is.EqualTo(_parent.Id));
		AssertNoChangesOrWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void Update_InvalidParent_RejectsWithoutSaving(bool isDeleted)
	{
		if (isDeleted)
		{
			_parent.DeleteRevision = 0;
		}
		else
		{
			_repository.GetWithChildrenById(_parent.Id).Returns((TGroup?)null);
		}
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Update(_group.Id, _param));
		AssertNoChangesOrWrites();
	}

	[TestCase("SAVINGS", "Savings")]
	[TestCase("Savings", "  Savings  ")]
	[TestCase(" savings ", "SAVINGS")]
	public void Update_NormalizedDuplicateSibling_RejectsWithoutChangingGroup(string existingName, string name)
	{
		_parent.Children.Add(new TGroup { Id = Guid.NewGuid(), Name = existingName });
		_param.Name = name;
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Update(_group.Id, _param));
		AssertNoChangesOrWrites();
	}

	[Test]
	public async Task Update_PaddedName_TrimsNameAndPreservesDescription()
	{
		_param.Name = "  Savings  ";
		_param.Description = "  Keep spacing  ";
		await _service.Update(_group.Id, _param);
		_repository.Received(1).Update(Arg.Is<TGroup>(group =>
			group.Name == "Savings" && group.Description == "  Keep spacing  "));
		Assert.That(_param.Name, Is.EqualTo("  Savings  "));
	}

	[Test]
	public async Task Update_ContentEdit_PreservesRevisionAndExistingFlags(
		[Values(null, 0L, 7L)] long? revision,
		[Values(ModificationType.None, ModificationType.Content, ModificationType.Order,
			ModificationType.Content | ModificationType.Order)] ModificationType flags)
	{
		_group.EditRevision = revision;
		_group.ModificationType = flags;
		await _service.Update(_group.Id, _param);
		_repository.Received(1).Update(Arg.Is<TGroup>(group =>
			group.EditRevision == revision && group.DeleteRevision == null &&
			group.ModificationType == (flags | ModificationType.Content) && group.Order == 7));
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task Update_ParentHasSameName_DoesNotTreatParentAsSibling()
	{
		_parent.Name = _param.Name;
		_parent.Children.Add(_parent);
		await _service.Update(_group.Id, _param);
		_repository.Received(1).Update(_group);
	}

	[TestCase(false)]
	[TestCase(true)]
	public void Update_Root_RejectsWithoutChangingGroup(bool selfParent)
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
		if (selfParent)
		{
			_group.ParentId = _group.Id;
			_group.Parent = _group;
		}
		_param.ParentId = _group.ParentId;
		_repository.GetById(_group.Id, CancellationToken.None).Returns(_group);
		Assert.ThrowsAsync<InvalidGroupException>(async () => await _service.Update(_group.Id, _param));
		AssertNoChangesOrWrites();
		Assert.That(_repository.ReceivedCalls().Any(call =>
			call.GetMethodInfo().Name == nameof(IGroupRepository<TGroup, TElement>.GetWithChildrenById)), Is.False);
	}

	[Test]
	public async Task Update_ClearsOptionalValues_PersistsNullAndFalse()
	{
		_group.IsFavorite = true;
		_param.IsFavorite = false;
		_param.Description = null;
		await _service.Update(_group.Id, _param);
		_repository.Received(1).Update(Arg.Is<TGroup>(group => !group.IsFavorite && group.Description == null));
	}

	[Test]
	public void Update_SaveFails_PropagatesFailure()
	{
		_unitOfWork.SaveChanges().ThrowsAsync(new InvalidOperationException("Save failed."));
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.Update(_group.Id, _param));
	}

	private void AssertNoChangesOrWrites()
	{
		_repository.DidNotReceive().Add(Arg.Any<TGroup>());
		_repository.DidNotReceive().Update(Arg.Any<TGroup>());
		Assert.That(_unitOfWork.ReceivedCalls().Any(call =>
			call.GetMethodInfo().Name == nameof(ILocalUnitOfWork.SaveChanges)), Is.False);
		Assert.Multiple(() =>
		{
			Assert.That(_group.Name, Is.EqualTo("Old name"));
			Assert.That(_group.Description, Is.EqualTo("Old description"));
			Assert.That(_group.IsFavorite, Is.False);
			Assert.That(_group.Order, Is.EqualTo(7));
			Assert.That(_group.EditRevision, Is.EqualTo(1));
			Assert.That(_group.ModificationType, Is.EqualTo(ModificationType.None));
		});
	}
}
