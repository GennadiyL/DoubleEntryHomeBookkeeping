using Business.Contracts.Services;
using Business.Contracts.Services.Accounts;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.AccountGroups;

/// <summary>
/// Verifies account tree projection with group and currency labels.
/// Deleted accounts do not appear in the tree.
/// Every live account requires a valid group and a live currency.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class AccountGroupsGetAccountsTreeServiceTests : LedgerServiceTestsBase<IAccountGroupService>
{
	[SetUp]
	public void SetUpGroup()
	{
		AccountGroup group = new() { Id = RootsIds.AccountGroupId, ParentId = RootsIds.AccountGroupId, Name = "Accounts" };
		Cash.GroupId = group.Id;
		Bank.GroupId = group.Id;
		Unit.AccountGroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { group });
	}

	[Test]
	public async Task TreeResolvesGroupAndCurrencyForEachLiveAccount()
	{
		Bank.DeleteRevision = 0;
		AccountTreeInfo tree = await Service.GetAccountsTree();
		AccountElementInfo element = tree.Elements.Single();
		Assert.That(element.Id, Is.EqualTo(Cash.Id));
		Assert.That(element.GroupName, Is.EqualTo("Accounts"));
		Assert.That(element.CurrencyId, Is.EqualTo(Currency.Id));
		Assert.That(element.CurrencyName, Is.EqualTo(Currency.Name));
	}

	[Test]
	public void DeletedCurrencyPreventsBuildingTheTree()
	{
		Currency.DeleteRevision = 0;
		Assert.ThrowsAsync<ElementNotFoundException>(() => Service.GetAccountsTree());
	}

	[Test]
	public void MissingGroupPreventsBuildingTheTree()
	{
		Cash.GroupId = Guid.NewGuid();
		Assert.ThrowsAsync<GroupNotFoundException>(() => Service.GetAccountsTree());
	}
}
