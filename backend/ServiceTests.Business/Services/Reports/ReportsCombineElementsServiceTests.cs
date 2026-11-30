using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies report CombineElements through the public service contract.
/// Uses production composition with substituted persistence.
/// Exercises report catalog behavior independently of calculation.
/// Checks Json preservation where the operation changes catalog state.
/// Observes synchronization flags and commit boundaries.
/// Rejects invalid actions before repository writes.
/// Each case receives fresh entities and substitutes.
/// Database projection mechanics are tested separately with SQLite.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportsCombineElementsServiceTests : ReportsServiceTestsBase
{
	[TestCase(false)]
	[TestCase(true)]
	public void CombineElements_IsUnsupportedEvenForEqualIds(bool same)
	{
		Assert.ThrowsAsync<NotSupportedException>(async () =>
			await Service.CombineElements(Report.Id, same ? Report.Id : Guid.NewGuid()));
		AssertNoWrites();
	}
}
