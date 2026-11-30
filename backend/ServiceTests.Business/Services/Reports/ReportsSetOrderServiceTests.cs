using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies report ordering through the public service contract.
/// Uses production composition with substituted persistence.
/// Moves the selected report to another sibling position.
/// Normalizes the displaced sibling position.
/// Preserves the complete Json value.
/// Marks ordering without marking content.
/// All changed positions commit together once.
/// Each case uses isolated sibling state.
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
