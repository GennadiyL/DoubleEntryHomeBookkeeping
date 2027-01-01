using Business.Contracts.Base.Services;
using Business.Contracts.Services;
using Business.Contracts.Services.Trees;
using Business.Contracts.Utils.Merging;
using Business.Impl;
using Business.Models.Entities;
using Business.Models.Enums;
using Business.Models.Entities.Base;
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

namespace ServiceTests.Business.Services.Elements;

[TestFixture(typeof(CategoryGroup), typeof(Category), typeof(ICategoryService), typeof(ICategoryRepository), typeof(ICategoryGroupRepository), Category = "Local")]
[TestFixture(typeof(CorrespondentGroup), typeof(Correspondent), typeof(ICorrespondentService), typeof(ICorrespondentRepository), typeof(ICorrespondentGroupRepository), Category = "Local")]
[TestFixture(typeof(ProjectGroup), typeof(Project), typeof(IProjectService), typeof(IProjectRepository), typeof(IProjectGroupRepository), Category = "Local")]
public sealed class ElementsAddServiceTests<TGroup, TElement, TService, TRepository, TGroupRepository>
	where TGroup : GroupEntity<TGroup, TElement>, new()
	where TElement : ElementEntity<TGroup, TElement>, new()
	where TService : class, IElementService<TGroup, TElement>, IUpdateEntityService<ElementParam>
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
	private ElementParam _param = null!;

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
		_group = new TGroup { Id = Guid.NewGuid(), Name = "Group" };
		_groupRepository.GetWithContentsById(_group.Id).Returns(_group);
		_param = new ElementParam
		{
			GroupId = _group.Id,
			Name = "New element",
			Description = "Description",
			IsFavorite = true
		};
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		if (_provider is not null)
		{
			await _provider.DisposeAsync();
		}
	}

	[Test]
	public async Task Add_ValidInput_PersistsFieldsAndReturnsGeneratedId()
	{
		Guid id = await _service.Add(_param);
				Assert.That(id, Is.Not.EqualTo(Guid.Empty));
		_repository.Received(1).Add(Arg.Is<TElement>(element =>
			element.Id == id && element.GroupId == _group.Id && ReferenceEquals(element.Group, _group) &&
			element.Name == _param.Name && element.Description == _param.Description &&
			element.IsFavorite && !element.IsDeleted() && element.Order == 0 &&
			element.EditRevision == null && element.DeleteRevision == null && element.ModificationType == ModificationType.None));
		await _groupRepository.Received(1).GetWithContentsById(_group.Id);
		await _unitOfWork.Received(1).SaveChanges();
		_groupRepository.DidNotReceive().Update(Arg.Any<TGroup>());
	}

	[Test]
	public async Task Add_OptionalValues_PersistsNullAndFalse()
	{
		_param.Description = null;
		_param.IsFavorite = false;
		await _service.Add(_param);
		_repository.Received(1).Add(Arg.Is<TElement>(element =>
			element.Description == null && !element.IsFavorite));
	}

	[Test]
	public async Task Add_ExistingElements_AppendsAfterLiveMaximum()
	{
		TElement first = new() { Id = Guid.NewGuid(), Name = "First", Order = 2 };
		TElement deleted = new() { Id = Guid.NewGuid(), Name = "Deleted", Order = 9, DeleteRevision = 0 };
		_group.Elements = [first, deleted];
		await _service.Add(_param);
		_repository.Received(1).Add(Arg.Is<TElement>(element => element.Order == 3));
		Assert.That(first.Order, Is.EqualTo(2));
		Assert.That(deleted.Order, Is.EqualTo(9));
		_repository.DidNotReceive().Update(Arg.Any<TElement>());
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task Add_DuplicateElementName_AllowsIncludingDeleted(bool deleted)
	{
		_group.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = _param.Name, DeleteRevision = deleted ? 0 : null });
		await _service.Add(_param);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task Add_GroupAndChildWithSameName_DoesNotConflict()
	{
		_group.Name = _param.Name;
		_group.Children.Add(new TGroup { Id = Guid.NewGuid(), Name = _param.Name, Order = 100 });
		await _service.Add(_param);
		_repository.Received(1).Add(Arg.Is<TElement>(element => element.Name == _param.Name && element.Order == 0));
	}

	[Test]
	public async Task Add_DifferentCase_AllowsDuplicate()
	{
		_group.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = _param.Name.ToUpperInvariant() });
		await _service.Add(_param);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task Add_ToRoot_AllowsSelfParentGroup()
	{
		_group.ParentId = _group.Id;
		_group.Parent = _group;
		_group.Children.Add(_group);
		await _service.Add(_param);
		_repository.Received(1).Add(Arg.Is<TElement>(element => element.GroupId == _group.Id));
	}

	[TestCase(null)]
	[TestCase("")]
	[TestCase("   ")]
	public void Add_InvalidName_RejectsBeforeLookup(string? name)
	{
		_param.Name = name!;
		InvalidElementException? exception = Assert.ThrowsAsync<InvalidElementException>(async () => await _service.Add(_param));
		Assert.That(exception!.Message, Is.EqualTo("An element name is required."));
		Assert.That(_groupRepository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[Test]
	public void Add_NullInput_RejectsBeforeLookup()
	{
		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.Add(null!));
		Assert.That(_groupRepository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[Test]
	public void Add_EmptyGroupId_RejectsBeforeLookup()
	{
		_param.GroupId = Guid.Empty;
		InvalidElementException? exception = Assert.ThrowsAsync<InvalidElementException>(async () => await _service.Add(_param));
		Assert.That(exception!.Message, Is.EqualTo("A group identifier is required."));
		Assert.That(_groupRepository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[Test]
	public void Add_MissingGroup_RejectsWithoutSaving()
	{
		_groupRepository.GetWithContentsById(_group.Id).Returns((TGroup?)null);
		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.Add(_param));
		AssertNoWrites();
	}

	[Test]
	public void Add_DeletedGroup_RejectsWithoutSaving()
	{
		_group.DeleteRevision = 0;
		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.Add(_param));
		AssertNoWrites();
	}

	[Test]
	public void Add_OrderOverflow_RejectsWithoutSaving()
	{
		_group.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = "Last", Order = int.MaxValue });
		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.Add(_param));
		AssertNoWrites();
	}

	[Test]
	public void Add_LookupFails_PropagatesWithoutWrites()
	{
		_groupRepository.GetWithContentsById(_group.Id).ThrowsAsync(new InvalidOperationException("Read failed."));
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.Add(_param));
		AssertNoWrites();
	}

	[Test]
	public void Add_RepositoryFails_DoesNotSave()
	{
		_repository.When(repository => repository.Add(Arg.Any<TElement>()))
			.Do(_ => throw new InvalidOperationException("Add failed."));
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.Add(_param));
		AssertNoSave();
	}

	[Test]
	public void Add_SaveFails_PropagatesFailure()
	{
		_unitOfWork.SaveChanges().ThrowsAsync(new InvalidOperationException("Save failed."));
		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.Add(_param));
	}

	[Test]
	public async Task Add_TrimsNameAndPreservesDescription()
	{
		ElementParam input = new() { GroupId = _group.Id, Name = "  Trimmed  ", Description = "  Notes  " };
		await _service.Add(input);
		_repository.Received(1).Add(Arg.Is<TElement>(item => item.Name == "Trimmed" &&
			item.Description == "  Notes  " && item.EditRevision == null &&
			item.DeleteRevision == null && item.ModificationType == ModificationType.None));
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task Add_TrimmedCaseInsensitiveCollision_Allows()
	{
		_group.Elements.Add(new TElement { Id = Guid.NewGuid(), Name = "  COLLISION  ", DeleteRevision = 0 });
		ElementParam input = new() { GroupId = _group.Id, Name = " collision " };
		await _service.Add(input);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[Test]
	public async Task Add_ForwardsCancellationToLookupAndCommit()
	{
		using CancellationTokenSource cancellation = new();
		CancellationToken token = cancellation.Token;
		_groupRepository.GetWithContentsById(_group.Id, token).Returns(_group);

		await _service.Add(new ElementParam { GroupId = _group.Id, Name = "New" }, token);

		await _groupRepository.Received(1).GetWithContentsById(_group.Id, token);
		await _unitOfWork.Received(1).SaveChanges(token);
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
