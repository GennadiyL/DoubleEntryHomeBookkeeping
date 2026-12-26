using Business.Contracts.Services;
using Business.Contracts.Services.Reports;
using Business.Impl;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Shared.Impl;
using Tests.Common.DiConfigurations;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Supplies report services through production dependency injection.
/// Substitutes the unit of work and report repositories.
/// Initializes a live report and its containing group.
/// Retains an opaque Json value to detect accidental rewriting.
/// Each test receives isolated catalog state.
/// Service calls enter through public contracts.
/// Tests observe writes and commit boundaries through substitutes.
/// Provider and scope lifetimes end after each test.
/// </summary>
public abstract class ReportsServiceTestsBase
{
	protected IReportService Service { get; private set; } = null!;
	protected IReportGroupService Groups { get; private set; } = null!;
	protected ILocalUnitOfWork Unit { get; private set; } = null!;
	protected IReportRepository Repo { get; private set; } = null!;
	protected IReportGroupRepository GroupRepo { get; private set; } = null!;
	protected ReportGroup Group { get; private set; } = null!;
	protected Report Report { get; private set; } = null!;
	protected ReportParam Param { get; private set; } = null!;
	private ServiceProvider _provider = null!;
	private IServiceScope _scope = null!;

	[SetUp]
	public void SetUp()
	{
		Unit = Substitute.For<ILocalUnitOfWork>();
		Repo = Substitute.For<IReportRepository>();
		GroupRepo = Substitute.For<IReportGroupRepository>();
		Unit.ReportRepo.Returns(Repo);
		Unit.ReportGroupRepo.Returns(GroupRepo);
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddBusinessModule();
		services.AddSharedMockModule();
		IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
		factory.CreateLocal().Returns(Unit);
		services.AddScoped<IUnitOfWorkFactory>(_ => factory);
		_provider = services.BuildServiceProvider(true);
		_scope = _provider.CreateScope();
		Service = _scope.ServiceProvider.GetRequiredService<IReportService>();
		Groups = _scope.ServiceProvider.GetRequiredService<IReportGroupService>();
		Group = new ReportGroup { Id = Guid.NewGuid(), Name = "Group" };
		GroupRepo.GetById(Group.Id, Arg.Any<CancellationToken>()).Returns(Group);
		GroupRepo.GetWithContentsById(Group.Id, Arg.Any<CancellationToken>()).Returns(Group);
		Report = AddSibling("Existing", 0);
		Report.EditRevision = 7;
		Report.Json = "  opaque instructions  ";
		Param = new ReportParam { GroupId = Group.Id, Name = " Existing ", Json = Report.Json };
	}

	protected Report AddSibling(string name, int order)
	{
		Report item = new() { Id = Guid.NewGuid(), GroupId = Group.Id, Group = Group, Name = name, Order = order };
		Group.Elements.Add(item);
		Repo.GetById(item.Id, Arg.Any<CancellationToken>()).Returns(item);
		return item;
	}

	protected void AssertNoWrites()
	{
		Repo.DidNotReceiveWithAnyArgs().Add(default!);
		Repo.DidNotReceiveWithAnyArgs().Update(default!);
		Unit.DidNotReceiveWithAnyArgs().SaveChanges();
	}

	[TearDown]
	public async Task TearDown()
	{
		await ((IAsyncDisposable)_scope).DisposeAsync();
		await _provider.DisposeAsync();
	}
}
