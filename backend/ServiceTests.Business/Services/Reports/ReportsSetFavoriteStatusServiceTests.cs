using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies report SetFavoriteStatus through the public service contract.
/// Uses production composition with substituted persistence.
/// Exercises report catalog behavior independently of calculation.
/// Checks Json preservation where the operation changes catalog state.
/// Observes synchronization flags and commit boundaries.
/// Rejects invalid actions before repository writes.
/// Each case receives fresh entities and substitutes.
/// Database projection mechanics are tested separately with SQLite.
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
