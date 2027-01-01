using Business.Contracts.Services.Trees;
using Business.Models.Constants;
using Business.Models.Entities.Reporting;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;
using ServiceTests.Business.Services.Reports;

namespace ServiceTests.Business.Services.ReportGroups;

/// <summary>
/// Verifies the inherited tree contract on the report group service.
/// Rows come from the lightweight projection without the saved instructions.
/// The root group can contain reports directly.
/// Missing groups fail before a partial tree can be returned.
/// Browsing must never save changes.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportGroupsGetTreeServiceTests : ReportsServiceTestsBase
{
	[Test]
	public async Task GetTree_UsesLightweightProjection()
	{
		Group.Id = RootsIds.ReportGroupId;
		Group.ParentId = Group.Id;
		GroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<ReportGroup> { Group });
		Repo.GetLiveWithoutJson(Arg.Any<CancellationToken>()).Returns(new List<Report>
		{
			new() { Id = Report.Id, GroupId = Group.Id, Name = "Projected" }
		});
		TreeInfo result = await Groups.GetTree();
		Assert.That(result.Elements.Single().Name, Is.EqualTo("Projected"));
		await Repo.DidNotReceiveWithAnyArgs().GetAll();
		AssertNoWrites();
	}

	[Test]
	public void GetTree_RejectsMissingGroup()
	{
		GroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<ReportGroup>());
		Repo.GetLiveWithoutJson(Arg.Any<CancellationToken>()).Returns(new List<Report>
		{
			new() { Id = Report.Id, GroupId = Group.Id }
		});
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await Groups.GetTree());
		AssertNoWrites();
	}
}
