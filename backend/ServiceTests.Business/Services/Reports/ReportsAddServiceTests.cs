using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies report Add through the public service contract.
/// Uses production composition with substituted persistence.
/// Exercises report catalog behavior independently of calculation.
/// Checks Json preservation where the operation changes catalog state.
/// Observes synchronization flags and commit boundaries.
/// Rejects invalid actions before repository writes.
/// Each case receives fresh entities and substitutes.
/// Database projection mechanics are tested separately with SQLite.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportsAddServiceTests : ReportsServiceTestsBase
{
	[Test]
	public async Task Add_PreservesJsonAllowsDuplicatesAndInitializesTracking()
	{
		Guid id = await Service.Add(Param);
		Repo.Received(1).Add(Arg.Is<Report>(item => item.Id == id && item.Name == "Existing" &&
			item.Json == Param.Json && item.Order == 1 && item.EditRevision == null &&
			item.DeleteRevision == null && item.ModificationType == ModificationType.None));
		await Unit.Received(1).SaveChanges();
	}

	[TestCase(null)]
	[TestCase("")]
	[TestCase("  ")]
	public void Add_RejectsMissingJson(string? json)
	{
		Param.Json = json!;
		Assert.ThrowsAsync<InvalidElementException>(async () => await Service.Add(Param));
		AssertNoWrites();
	}

	[Test]
	public void Add_RejectsDeletedGroup()
	{
		Group.DeleteRevision = 0;
		Assert.ThrowsAsync<InvalidElementException>(async () => await Service.Add(Param));
		AssertNoWrites();
	}
}
