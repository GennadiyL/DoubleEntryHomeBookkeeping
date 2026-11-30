using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Business.Services.Reports;

/// <summary>
/// Verifies unsupported report merging through the public service contract.
/// Uses production composition with substituted persistence.
/// Distinct report identities are rejected.
/// Equal identities are rejected as well.
/// Both cases throw NotSupportedException.
/// No report is added or updated.
/// The operation does not commit changes.
/// Group merging is tested separately with SQLite.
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
