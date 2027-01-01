using Business.Models.Entities;
using Business.Models.Entities.Config;
using NSubstitute;
using NUnit.Framework;
using Synchronization.Contracts.Services.Databases;

namespace ServiceTests.Synchronization.Services.LocalSetup;

/// <summary>
/// Verifies creation of a standalone Local.
/// The selected base currency receives its initial rate.
/// Display names must be unique after normalization.
/// Precision limits apply before the Candidate is opened.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class LocalSetupCreateLocalServiceTests : LocalSetupServiceTestsBase
{
	[Test]
	public async Task CreatesStandaloneLocalWithCurrencyAndInitialRate()
	{
		string key = await Service.CreateLocal(new CreateLocalParam
		{
			DisplayName = "  Personal ",
			BaseCurrencyId = Current.BaseCurrencyId
		});
		Assert.That(Guid.Parse(key), Is.Not.EqualTo(Guid.Empty));
		Candidate.LocalConfigRepo.Received(1).Add(Arg.Is<LocalConfig>(row =>
			row.LocalDatasetKey == key && row.DisplayName == "Personal" && row.LastLocalEdit != default));
		Candidate.SystemConfigRepo.Received(1).Add(Arg.Is<SystemConfig>(row =>
			row.OwnerKey == null && row.MasterDatasetKey == null && row.BaseCurrencyId == Current.BaseCurrencyId));
		Candidate.CurrencyRepo.Received(1).Add(Arg.Is<Currency>(row => row.Id == Current.BaseCurrencyId && row.Code == "USD"));
		Candidate.CurrencyRateRepo.Received(1).Add(Arg.Is<CurrencyRate>(row => row.CurrencyId == Current.BaseCurrencyId && row.Rate == 1m));
		await Install.Received(1).InstallNewLocal(key, Arg.Any<CancellationToken>());
	}

	[Test]
	public void DuplicateDisplayNameCannotInstallAnotherLocal()
	{
		Assert.ThrowsAsync<InvalidOperationException>(() => Service.CreateLocal(new CreateLocalParam
		{
			DisplayName = " HOME ",
			BaseCurrencyId = Current.BaseCurrencyId
		}));
		Factory.DidNotReceiveWithAnyArgs().CreateCandidate(default);
	}

	[TestCase(-1, 4)]
	[TestCase(2, 5)]
	public void InvalidPrecisionFailsBeforeCreatingCandidate(int amount, int rate)
	{
		Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Service.CreateLocal(new CreateLocalParam
		{
			DisplayName = "Personal",
			BaseCurrencyId = Current.BaseCurrencyId,
			AmountPrecision = amount,
			RatePrecision = rate
		}));
		Factory.DidNotReceiveWithAnyArgs().CreateCandidate(default);
	}
}
