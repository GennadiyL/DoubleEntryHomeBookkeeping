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

[TestFixture(typeof(CategoryGroup), typeof(Category), typeof(ICategoryService), typeof(ICategoryRepository), typeof(ICategoryGroupRepository), Category = "Local")]
[TestFixture(typeof(CorrespondentGroup), typeof(Correspondent), typeof(ICorrespondentService), typeof(ICorrespondentRepository), typeof(ICorrespondentGroupRepository), Category = "Local")]
[TestFixture(typeof(ProjectGroup), typeof(Project), typeof(IProjectService), typeof(IProjectRepository), typeof(IProjectGroupRepository), Category = "Local")]
public sealed class ElementsDeleteServiceTests<TGroup, TElement, TService, TRepository, TGroupRepository>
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
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	[TestCase(ModificationType.None)]
	[TestCase(ModificationType.Content)]
	[TestCase(ModificationType.Order)]
	[TestCase(ModificationType.Content | ModificationType.Order)]
	public async Task Delete_ActiveElement_SoftDeletesAndPreservesFields(ModificationType flags)
	{
		_element.ModificationType = flags;
		await _service.Delete(_element.Id);
		Assert.Multiple(() =>
		{
			Assert.That(_element.IsDeleted(), Is.True);
			Assert.That(_element.DeleteRevision, Is.EqualTo(0));
			Assert.That(_element.ModificationType, Is.EqualTo(flags));
			Assert.That(_element.EditRevision, Is.EqualTo(1));
			Assert.That(_element.Name, Is.EqualTo("Existing"));
			Assert.That(_element.Description, Is.EqualTo("Original description"));
			Assert.That(_element.GroupId, Is.EqualTo(_group.Id));
			Assert.That(_element.Order, Is.EqualTo(1));
			Assert.That(_element.IsFavorite, Is.False);
		});
		_repository.Received(1).Update(_element);
		await _unitOfWork.Received(1).SaveChanges();
		_groupRepository.DidNotReceive().Update(Arg.Any<TGroup>());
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
			_repository.GetById(_element.Id, CancellationToken.None).Returns((TElement?)null);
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
		_repository.When(repository => repository.Update(Arg.Any<TElement>()))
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
	public void Delete_ReferencedByAccount_RejectsWithoutChanges(bool deleted)
	{
		_accounts.Add(new Account { Id = Guid.NewGuid(), DeleteRevision = deleted ? 0 : null });

		Assert.ThrowsAsync<InvalidElementException>(async () => await _service.Delete(_element.Id));

		Assert.That(_element.DeleteRevision, Is.Null);
		Assert.That(_element.ModificationType, Is.EqualTo(ModificationType.None));
		AssertNoWrites();
	}

	[TestCase(null)]
	[TestCase(0L)]
	[TestCase(7L)]
	public async Task Delete_PreservesRevisionAndFlags_NormalizesOnlyLiveSurvivors(long? revision)
	{
		_element.EditRevision = revision;
		_element.ModificationType = ModificationType.Order;
		TElement survivor = new() { Id = Guid.NewGuid(), Name = "Survivor", Order = 9,
			EditRevision = 5, ModificationType = ModificationType.Content };
		TElement deleted = new() { Id = Guid.NewGuid(), Order = 4, DeleteRevision = 0 };
		_group.Elements.Add(survivor);
		_group.Elements.Add(deleted);

		await _service.Delete(_element.Id);

		Assert.That(_element.EditRevision, Is.EqualTo(revision));
		Assert.That(_element.DeleteRevision, Is.Zero);
		Assert.That(_element.ModificationType, Is.EqualTo(ModificationType.Order));
		Assert.That(survivor.Order, Is.Zero);
		Assert.That(survivor.EditRevision, Is.EqualTo(5));
		Assert.That(survivor.ModificationType, Is.EqualTo(ModificationType.Content | ModificationType.Order));
		Assert.That(deleted.Order, Is.EqualTo(4));
		_repository.Received(1).Update(survivor);
		_repository.DidNotReceive().Update(deleted);
		await _unitOfWork.Received(1).SaveChanges();
	}

	[TestCase(false)]
	[TestCase(true)]
	public void Delete_InvalidContainingGroup_DoesNotDelete(bool deleted)
	{
		if (deleted) { _group.DeleteRevision = 0; }
		else { _groupRepository.GetWithContentsById(_group.Id).Returns((TGroup?)null); }

		Assert.ThrowsAsync<GroupNotFoundException>(async () => await _service.Delete(_element.Id));

		Assert.That(_element.DeleteRevision, Is.Null);
		AssertNoWrites();
	}

	[Test]
	public async Task Delete_TiedSurvivors_UsesCanonicalGuidOrder()
	{
		TElement first = new() { Id = Guid.Parse("00000001-0000-0000-0000-000000000000"), Order = 8 };
		TElement second = new() { Id = Guid.Parse("01000000-0000-0000-0000-000000000000"), Order = 8 };
		_group.Elements.Add(second);
		_group.Elements.Add(first);

		await _service.Delete(_element.Id);

		Assert.That(first.Order, Is.Zero);
		Assert.That(second.Order, Is.EqualTo(1));
	}

	[Test]
	public async Task Delete_ForwardsCancellationToReferenceLookupAndCommit()
	{
		using CancellationTokenSource cancellation = new();
		CancellationToken token = cancellation.Token;
		_repository.GetById(_element.Id, token).Returns(_element);
		_groupRepository.GetWithContentsById(_group.Id, token).Returns(_group);

		await _service.Delete(_element.Id, token);

		await _repository.Received(1).GetById(_element.Id, token);
		await _groupRepository.Received(1).GetWithContentsById(_group.Id, token);
		Assert.That(_accountRepository.ReceivedCalls().Single().GetArguments()[1], Is.EqualTo(token));
		await _unitOfWork.Received(1).SaveChanges(token);
	}

	[Test]
	public void Delete_ReferenceLookupFailure_DoesNotDelete()
	{
		_accountRepository.GetByCategoryId(_element.Id, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());
		_accountRepository.GetByCorrespondentId(_element.Id, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());
		_accountRepository.GetByProjectId(_element.Id, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

		Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.Delete(_element.Id));

		Assert.That(_element.DeleteRevision, Is.Null);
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
