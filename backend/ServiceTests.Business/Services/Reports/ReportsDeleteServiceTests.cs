using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies report soft deletion through the public service contract.
/// Uses production composition with substituted persistence.
/// Sets the report deletion marker.
/// Retains its saved Json instructions.
/// Normalizes surviving sibling order.
/// Marks changed sibling positions for synchronization.
/// The complete operation commits once.
/// Physical removal is outside this operation.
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
