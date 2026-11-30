using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies full report updates through the public service contract.
/// Uses production composition with substituted persistence.
/// Checks that replacement Json is stored unchanged.
/// Preserves the existing edit revision.
/// Marks the report as content-edited.
/// Rejects attempts to move groups through Update.
/// Rejected group changes produce no repository writes.
/// Successful updates commit exactly once.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportsUpdateServiceTests : ReportsServiceTestsBase
{
	[Test]
	public async Task Update_PreservesRevisionAndMarksContent()
	{
		Param.Json = "new instructions";
		await Service.Update(Report.Id, Param);
		Assert.That(Report.Json, Is.EqualTo(Param.Json));
		Assert.That(Report.EditRevision, Is.EqualTo(7));
		Assert.That(Report.ModificationType.HasFlag(ModificationType.Content), Is.True);
		await Unit.Received(1).SaveChanges();
	}

	[Test]
	public void Update_RejectsGroupChangeWithoutWriting()
	{
		Param.GroupId = Guid.NewGuid();
		Assert.ThrowsAsync<InvalidElementException>(async () => await Service.Update(Report.Id, Param));
		AssertNoWrites();
	}
}
