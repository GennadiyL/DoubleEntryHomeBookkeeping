using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies report Delete through the public service contract.
/// Uses production composition with substituted persistence.
/// Exercises report catalog behavior independently of calculation.
/// Checks Json preservation where the operation changes catalog state.
/// Observes synchronization flags and commit boundaries.
/// Rejects invalid actions before repository writes.
/// Each case receives fresh entities and substitutes.
/// Database projection mechanics are tested separately with SQLite.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportsDeleteServiceTests : ReportsServiceTestsBase
{
	[Test]
	public async Task Delete_RetainsJsonAndNormalizesSiblingsInOneSave()
	{
		Report sibling = AddSibling("Other", 3);
		string json = Report.Json;
		await Service.Delete(Report.Id);
		Assert.That(Report.DeleteRevision, Is.EqualTo(0));
		Assert.That(Report.Json, Is.EqualTo(json));
		Assert.That(sibling.Order, Is.Zero);
		Assert.That(sibling.ModificationType.HasFlag(ModificationType.Order), Is.True);
		await Unit.Received(1).SaveChanges();
	}
}
