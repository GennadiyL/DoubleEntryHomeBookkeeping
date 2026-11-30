using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies report MoveToAnotherGroup through the public service contract.
/// Uses production composition with substituted persistence.
/// Exercises report catalog behavior independently of calculation.
/// Checks Json preservation where the operation changes catalog state.
/// Observes synchronization flags and commit boundaries.
/// Rejects invalid actions before repository writes.
/// Each case receives fresh entities and substitutes.
/// Database projection mechanics are tested separately with SQLite.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportsMoveToAnotherGroupServiceTests : ReportsServiceTestsBase
{
	[Test]
	public async Task MoveToAnotherGroup_PreservesJsonAndNormalizesBothGroups()
	{
		Report sibling = AddSibling("Other", 2);
		ReportGroup destination = new() { Id = Guid.NewGuid(), Name = "Destination" };
		GroupRepo.GetWithContentsById(destination.Id, Arg.Any<CancellationToken>()).Returns(destination);
		string json = Report.Json;
		await Service.MoveToAnotherGroup(Report.Id, destination.Id);
		Assert.That(Report.GroupId, Is.EqualTo(destination.Id));
		Assert.That(Report.Order, Is.Zero);
		Assert.That(sibling.Order, Is.Zero);
		Assert.That(Report.Json, Is.EqualTo(json));
		Assert.That(Report.ModificationType.HasFlag(ModificationType.Content | ModificationType.Order), Is.True);
		await Unit.Received(1).SaveChanges();
	}
}
