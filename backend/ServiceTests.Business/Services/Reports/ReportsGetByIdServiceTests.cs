using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies full report editor reads through the public service contract.
/// Uses production composition with substituted persistence.
/// Returns complete opaque Json instructions.
/// Resolves the current containing group label.
/// Rejects soft-deleted reports with a not-found error.
/// Reads perform no repository mutations.
/// Reads do not commit or clean saved selections.
/// Each case uses fresh report and group state.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportsGetByIdServiceTests : ReportsServiceTestsBase
{
	[Test]
	public async Task GetById_ReturnsFullJsonWithoutWrites()
	{
		ReportInfo result = await Service.GetById(Report.Id);
		Assert.That(result.Json, Is.EqualTo(Report.Json));
		Assert.That(result.GroupName, Is.EqualTo(Group.Name));
		AssertNoWrites();
	}

	[Test]
	public void GetById_RejectsDeletedReport()
	{
		Report.DeleteRevision = 0;
		Assert.ThrowsAsync<ElementNotFoundException>(async () => await Service.GetById(Report.Id));
		AssertNoWrites();
	}
}
