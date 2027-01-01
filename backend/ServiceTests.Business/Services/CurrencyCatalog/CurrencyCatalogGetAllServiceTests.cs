using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Business.Models.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Shared.Contracts;

namespace ServiceTests.Business.Services.CurrencyCatalog;

/// <summary>
/// Verifies the bundled catalog and its shared read cache.
/// Profiles must carry distinct codes and permanent identities.
/// Invalid files fail before publishing an incomplete catalog.
/// Callers cannot change the cached collection.
/// Cancelling a waiting scope leaves the original read intact.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class CurrencyCatalogGetAllServiceTests : CurrencyCatalogServiceTestsBase
{
	[Test]
	public async Task Catalog_ReturnsOneProfilePerCodeAndConsistentLookups()
	{
		ICurrencyCatalogService operation = Catalog;
		IReadOnlyList<CurrencyProfile> profiles = await operation.GetAll();
		Assert.That(profiles, Is.Not.Empty);
		Assert.That(profiles.Select(profile => profile.Code), Is.Unique);
		Assert.That(profiles.Select(profile => profile.Id), Is.Unique);
		Assert.That(profiles.All(profile => profile.Id != Guid.Empty), Is.True);
		Assert.That(profiles.All(profile => profile.Code.Length == 3
			&& profile.Code.All(character => character is >= 'A' and <= 'Z')
			&& profile.Code != "XXX" && !string.IsNullOrWhiteSpace(profile.EnglishName)), Is.True);
		CurrencyProfile usd = profiles.Single(profile => profile.Code == "USD");
		Assert.That(usd.EnglishName, Is.Not.Empty);
		Assert.That(usd.Symbol, Is.Not.Empty);
		Assert.That(await operation.GetById(usd.Id), Is.EqualTo(usd));
	}

	[Test]
	public async Task Catalog_UsesFileIdentitiesAndCachesWithoutExposingMutableList()
	{
		const string json = """
			[{"id":"82997328-25ab-44db-b17e-1a136e6b30c3","code":"ZZZ","symbol":"Z","englishName":"Custom currency"}]
			""";
		IFileService files = Substitute.For<IFileService>();
		files.ReadAllTextAsync(Arg.Any<string>()).Returns(json);
		using ServiceProvider provider = CreateProvider(files);
		using IServiceScope scope = provider.CreateScope();
		ICurrencyCatalogService operation = scope.ServiceProvider.GetRequiredService<ICurrencyCatalogService>();
		IReadOnlyList<CurrencyProfile> profiles = await operation.GetAll();
		Assert.Throws<NotSupportedException>(() => ((IList<CurrencyProfile>)profiles).Clear());
		Assert.That((await operation.GetById(profiles.Single().Id)).Id, Is.EqualTo(Guid.Parse("82997328-25ab-44db-b17e-1a136e6b30c3")));
		Assert.That(await operation.GetAll(), Has.Count.EqualTo(1));
		using IServiceScope other = provider.CreateScope();
		Assert.That(await other.ServiceProvider.GetRequiredService<ICurrencyCatalogService>().GetAll(), Is.SameAs(profiles));
		await files.Received(1).ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Assets", "currencies.json"));
	}

	[Test]
	public async Task ConcurrentScopes_CancelledWaitDoesNotCancelSharedRead()
	{
		TaskCompletionSource<string> read = new(TaskCreationOptions.RunContinuationsAsynchronously);
		IFileService files = Substitute.For<IFileService>();
		files.ReadAllTextAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(read.Task);
		using ServiceProvider provider = CreateProvider(files);
		using IServiceScope first = provider.CreateScope();
		using IServiceScope second = provider.CreateScope();
		using CancellationTokenSource cancellation = new();
		ICurrencyCatalogService catalog = second.ServiceProvider.GetRequiredService<ICurrencyCatalogService>();
		Task<IReadOnlyList<CurrencyProfile>> loading = first.ServiceProvider.GetRequiredService<ICurrencyCatalogService>().GetAll();
		Task<IReadOnlyList<CurrencyProfile>> waiting = catalog.GetAll();
		Task<IReadOnlyList<CurrencyProfile>> cancelled = catalog.GetAll(cancellation.Token);
		cancellation.Cancel();
		read.SetResult("""[{"id":"82997328-25ab-44db-b17e-1a136e6b30c3","code":"EUR","symbol":"€","englishName":"Euro"}]""");

		Assert.CatchAsync<OperationCanceledException>(() => cancelled);
		Assert.That(await waiting, Is.SameAs(await loading));
		await files.Received(1).ReadAllTextAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
	}

	[TestCase("null")]
	[TestCase("[]")]
	[TestCase("[null]")]
	[TestCase("invalid json")]
	[TestCase("[{\"code\":\"EUR\",\"symbol\":\"E\",\"englishName\":\"Euro\"}]")]
	[TestCase("[{\"id\":\"00000000-0000-0000-0000-000000000000\",\"code\":\"EUR\",\"symbol\":\"E\",\"englishName\":\"Euro\"}]")]
	public void Catalog_RejectsInvalidProfiles(string json)
	{
		IFileService files = Substitute.For<IFileService>();
		files.ReadAllTextAsync(Arg.Any<string>()).Returns(json);
		using ServiceProvider provider = CreateProvider(files);
		using IServiceScope scope = provider.CreateScope();
		ICurrencyCatalogService operation = scope.ServiceProvider.GetRequiredService<ICurrencyCatalogService>();
		Assert.ThrowsAsync<InvalidCurrencyException>(() => operation.GetAll());
	}

	[TestCase(true)]
	[TestCase(false)]
	public void Catalog_RejectsDuplicateIdentityOrCode(bool duplicateId)
	{
		Guid id = Guid.NewGuid();
		string json = System.Text.Json.JsonSerializer.Serialize(new[]
		{
			new CurrencyProfile { Id = id, Code = "EUR", Symbol = "E", EnglishName = "Euro" },
			new CurrencyProfile { Id = duplicateId ? id : Guid.NewGuid(), Code = duplicateId ? "USD" : "EUR", Symbol = "$", EnglishName = "Dollar" }
		}, System.Text.Json.JsonSerializerOptions.Web);
		IFileService files = Substitute.For<IFileService>();
		files.ReadAllTextAsync(Arg.Any<string>()).Returns(json);
		using ServiceProvider provider = CreateProvider(files);
		using IServiceScope scope = provider.CreateScope();
		ICurrencyCatalogService operation = scope.ServiceProvider.GetRequiredService<ICurrencyCatalogService>();
		Assert.ThrowsAsync<InvalidCurrencyException>(() => operation.GetAll());
	}

	[Test]
	public async Task GetAll_ReturnsOfflineDistinctProfiles()
	{
		Unit.ClearReceivedCalls();
		IReadOnlyList<CurrencyProfile> infos = await Catalog.GetAll();
		Assert.That(infos.Select(info => info.Code), Is.Unique);
		Assert.That(infos.Single(info => info.Code == "USD").EnglishName, Is.Not.Empty);
		Assert.That(infos.Single(info => info.Code == "EUR").Symbol, Is.Not.Empty);
		Assert.That(Unit.ReceivedCalls(), Is.Empty);
		AssertNoWrites();
	}
}
