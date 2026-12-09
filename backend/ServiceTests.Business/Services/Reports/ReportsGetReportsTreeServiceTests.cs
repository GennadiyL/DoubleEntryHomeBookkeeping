using Business.Contracts.Services.Reports;
using Business.Contracts.Services.Trees;
using Business.Models.Constants;
using Business.Models.Entities.Reporting;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies report tree reads through production service composition.
/// Supplies partial reports through the repository projection method.
/// Checks direct root reports and lightweight result mapping.
/// Ensures missing live groups fail instead of silently losing reports.
/// Asserts that browsing does not call the full entity GetAll method.
/// Asserts that browsing does not commit changes.
/// The inherited generic tree uses the same projection path.
/// Actual column exclusion is covered by SQLite tests.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportsGetReportsTreeServiceTests : ReportsServiceTestsBase
{
	[TestCase(false)]
	[TestCase(true)]
	public async Task Tree_UsesProjectionForBothContracts(bool generic)
	{
		Group.Id = RootsIds.ReportGroupId;
		Group.ParentId = Group.Id;
		GroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<ReportGroup> { Group });
		Repo.GetLiveWithoutJson(Arg.Any<CancellationToken>()).Returns(new List<Report>
		{
			new() { Id = Report.Id, GroupId = Group.Id, Name = "Projected" }
		});
		if (generic)
		{
			TreeInfo result = await Groups.GetTree();
			Assert.That(result.Elements.Single().Name, Is.EqualTo("Projected"));
		}
		else
		{
			ReportTreeInfo result = await Groups.GetReportsTree();
			Assert.That(result.Elements.Single().Name, Is.EqualTo("Projected"));
		}
		await Repo.DidNotReceiveWithAnyArgs().GetAll();
		AssertNoWrites();
	}

	[Test]
	public void Tree_RejectsMissingGroup()
	{
		GroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<ReportGroup>());
		Repo.GetLiveWithoutJson(Arg.Any<CancellationToken>()).Returns(new List<Report>
		{
			new() { Id = Report.Id, GroupId = Group.Id }
		});
		Assert.ThrowsAsync<GroupNotFoundException>(async () => await Groups.GetReportsTree());
		AssertNoWrites();
	}
}
