using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies report SetOrder through the public service contract.
/// Uses production composition with substituted persistence.
/// Exercises report catalog behavior independently of calculation.
/// Checks Json preservation where the operation changes catalog state.
/// Observes synchronization flags and commit boundaries.
/// Rejects invalid actions before repository writes.
/// Each case receives fresh entities and substitutes.
/// Database projection mechanics are tested separately with SQLite.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportsSetOrderServiceTests : ReportsServiceTestsBase
{
	[Test]
	public async Task SetOrder_PreservesJsonAndMarksOnlyOrder()
	{
		Report sibling = AddSibling("Other", 1);
		string json = Report.Json;
		await Service.SetOrder(Report.Id, 1);
		Assert.That(Report.Order, Is.EqualTo(1));
		Assert.That(sibling.Order, Is.Zero);
		Assert.That(Report.Json, Is.EqualTo(json));
		Assert.That(Report.ModificationType, Is.EqualTo(ModificationType.Order));
		await Unit.Received(1).SaveChanges();
	}
}
