using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies report GetById through the public service contract.
/// Uses production composition with substituted persistence.
/// Exercises report catalog behavior independently of calculation.
/// Checks Json preservation where the operation changes catalog state.
/// Observes synchronization flags and commit boundaries.
/// Rejects invalid actions before repository writes.
/// Each case receives fresh entities and substitutes.
/// Database projection mechanics are tested separately with SQLite.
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
