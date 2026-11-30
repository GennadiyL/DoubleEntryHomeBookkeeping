using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies report favorites through the public service contract.
/// Uses production composition with substituted persistence.
/// An unchanged favorite value performs no writes.
/// A changed favorite value updates the report.
/// The complete Json value remains unchanged.
/// The changed action commits once.
/// Both calls operate on the same isolated report.
/// No definition conversion participates in this catalog action.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportsSetFavoriteStatusServiceTests : ReportsServiceTestsBase
{
	[Test]
	public async Task SetFavoriteStatus_PreservesJsonAndSkipsUnchangedValue()
	{
		string json = Report.Json;
		await Service.SetFavoriteStatus(Report.Id, false);
		AssertNoWrites();
		await Service.SetFavoriteStatus(Report.Id, true);
		Assert.That(Report.Json, Is.EqualTo(json));
		Assert.That(Report.IsFavorite, Is.True);
		await Unit.Received(1).SaveChanges();
	}
}
