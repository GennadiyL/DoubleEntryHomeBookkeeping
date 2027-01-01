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
using Shared.Contracts;
using Shared.Impl;
using Tests.Common.DiConfigurations;
using Business.Contracts.Base.Services;
using Business.Contracts.Services.Trees;

namespace ServiceTests.Business.Services.Elements;

/// <summary>
/// Verifies lookups through the public service and production DI.
/// A live entity returns detached editor values and a group label.
/// Missing or deleted records cannot be opened.
/// Invalid references must fail without modifying stored rows.
/// Repository lookups receive the caller's cancellation token.
/// Failures propagate without invoking SaveChanges.
/// </summary>
[TestFixture(typeof(CategoryGroup), typeof(Category), typeof(ICategoryService), typeof(ICategoryRepository), typeof(ICategoryGroupRepository), Category = "Local")]
[TestFixture(typeof(CorrespondentGroup), typeof(Correspondent), typeof(ICorrespondentService), typeof(ICorrespondentRepository), typeof(ICorrespondentGroupRepository), Category = "Local")]
[TestFixture(typeof(ProjectGroup), typeof(Project), typeof(IProjectService), typeof(IProjectRepository), typeof(IProjectGroupRepository), Category = "Local")]
public sealed class ElementsGetByIdServiceTests<TGroup, TElement, TService, TRepository, TGroupRepository>
	where TGroup : GroupEntity<TGroup, TElement>, new()
	where TElement : ElementEntity<TGroup, TElement>, new()
	where TService : class, IElementService<TGroup, TElement>, IUpdateEntityService<ElementParam>, IReadEntityService<ElementInfo>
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
	private TElement _element = null!;
	private IAccountRepository _accountRepository = null!;
	private List<Account> _accounts = null!;

	[SetUp]
	public void SetUp()
	{
		_repository = Substitute.For<TRepository>();
		_groupRepository = Substitute.For<TGroupRepository>();
		_unitOfWork = Substitute.For<ILocalUnitOfWork>();
		_accountRepository = Substitute.For<IAccountRepository>();
		_unitOfWork.AccountRepo.Returns(_accountRepository);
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
		_element = new TElement
		{
			Id = Guid.NewGuid(), GroupId = _group.Id, Group = _group,
			Name = "Existing", Description = "Original description", Order = 1,
			EditRevision = 1, ModificationType = ModificationType.None
		};
		_group.Elements.Add(_element);
		_repository.GetById(_element.Id, CancellationToken.None).Returns(_element);
		_accounts = [];
		_accountRepository.GetByCategoryId(_element.Id, Arg.Any<CancellationToken>()).Returns(_accounts);
		_accountRepository.GetByCorrespondentId(_element.Id, Arg.Any<CancellationToken>()).Returns(_accounts);
		_accountRepository.GetByProjectId(_element.Id, Arg.Any<CancellationToken>()).Returns(_accounts);
		_groupRepository.GetById(_group.Id, Arg.Any<CancellationToken>()).Returns(_group);
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	[TestCase(null)]
	[TestCase("")]
	[TestCase("Notes")]
	public async Task GetById_ReturnsDetachedValuesAndGroupLabel(string? description)
	{
		_element.Description = description;
		_element.IsFavorite = true;
		_element.ModificationType = ModificationType.Content | ModificationType.Order;
		_element.Group = null!;

		ElementInfo info = await _service.GetById(_element.Id);

		Assert.Multiple(() =>
		{
			Assert.That(info.Id, Is.EqualTo(_element.Id));
			Assert.That(info.GroupId, Is.EqualTo(_group.Id));
			Assert.That(info.GroupName, Is.EqualTo(_group.Name));
			Assert.That(info.Name, Is.EqualTo(_element.Name));
			Assert.That(info.Description, Is.EqualTo(description));
			Assert.That(info.IsFavorite, Is.True);
			Assert.That(info.Order, Is.EqualTo(_element.Order));
		});
		info.Name = "Changed DTO";
		Assert.That(_element.Name, Is.EqualTo("Existing"));
		Assert.That(_element.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void GetById_UnknownOrEmpty_ThrowsNotFound(bool empty)
	{
		Assert.ThrowsAsync<ElementNotFoundException>(async () =>
			await _service.GetById(empty ? Guid.Empty : Guid.NewGuid()));
		AssertNoWrites();
	}

	[TestCase(0L)]
	[TestCase(5L)]
	public void GetById_Deleted_ThrowsNotFound(long revision)
	{
		_element.DeleteRevision = revision;

		Assert.ThrowsAsync<ElementNotFoundException>(async () => await _service.GetById(_element.Id));

		Assert.That(_groupRepository.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void GetById_InvalidGroup_ThrowsNotFound(bool deleted)
	{
		if (deleted) { _group.DeleteRevision = 0; }
		else { _groupRepository.GetById(_group.Id, Arg.Any<CancellationToken>()).Returns((TGroup?)null); }

		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.GetById(_element.Id));

		AssertNoWrites();
	}

	[Test]
	public async Task GetById_ForwardsCancellationToBothLookups()
	{
		using CancellationTokenSource cancellation = new();
		CancellationToken token = cancellation.Token;
		_repository.GetById(_element.Id, token).Returns(_element);

		await _service.GetById(_element.Id, token);

		await _repository.Received(1).GetById(_element.Id, token);
		await _groupRepository.Received(1).GetById(_group.Id, token);
		AssertNoWrites();
	}

	[Test]
	public void GetById_CancelledLookup_PropagatesWithoutWrites()
	{
		using CancellationTokenSource cancellation = new();
		cancellation.Cancel();
		_repository.GetById(_element.Id, cancellation.Token).ThrowsAsync(new OperationCanceledException(cancellation.Token));

		Assert.ThrowsAsync<OperationCanceledException>(async () => await _service.GetById(_element.Id, cancellation.Token));

		AssertNoWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void GetById_LookupFailure_PropagatesWithoutWrites(bool group)
	{
		if (group) { _groupRepository.GetById(_group.Id).ThrowsAsync(new InvalidOperationException()); }
		else { _repository.GetById(_element.Id).ThrowsAsync(new InvalidOperationException()); }

		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.GetById(_element.Id));

		AssertNoWrites();
	}

	private void AssertNoWrites()
	{
		_repository.DidNotReceive().Add(Arg.Any<TElement>());
		_repository.DidNotReceive().Update(Arg.Any<TElement>());
		_accountRepository.DidNotReceive().Update(Arg.Any<Account>());
		Assert.That(_unitOfWork.ReceivedCalls().Any(call =>
			call.GetMethodInfo().Name == nameof(ILocalUnitOfWork.SaveChanges)), Is.False);
	}
}
