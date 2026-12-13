using Business.Impl;
using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Business.Models.Exceptions;
using NUnit.Framework;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shared.Contracts;
using Shared.Impl;

namespace UnitTests.Business.Services.Currencies;

/// <summary>
/// Verifies bundled currency lookup independently of persistence.
/// Checks unique permanent identities and common ISO currency availability.
/// Resolves the same profiles through list and individual lookups.
/// Checks catalog reuse across scopes and immutable results.
/// Rejects empty and unknown identities.
/// Detects inconsistent profiles before returning the list.
/// Uses the deployed JSON asset and validates custom catalog content.
/// The operation does not depend on database configuration.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class CurrencyCatalogServiceTests
{
	[Test]
	public async Task Catalog_ReturnsOneProfilePerCodeAndConsistentLookups()
	{
		using ServiceProvider provider = CreateProvider();
		using IServiceScope scope = provider.CreateScope();
		ICurrencyCatalogService operation = scope.ServiceProvider.GetRequiredService<ICurrencyCatalogService>();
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
	public void Lookup_RejectsInvalidIdentities()
	{
		using ServiceProvider provider = CreateProvider();
		using IServiceScope scope = provider.CreateScope();
		ICurrencyCatalogService operation = scope.ServiceProvider.GetRequiredService<ICurrencyCatalogService>();
		Assert.ThrowsAsync<ArgumentException>(() => operation.GetById(Guid.Empty));
		Assert.ThrowsAsync<CurrencyNotFoundException>(() => operation.GetById(Guid.NewGuid()));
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

	[Test]
	public async Task GetById_CancelledReadAllowsAnotherLoad()
	{
		using CancellationTokenSource cancellation = new();
		IFileService files = Substitute.For<IFileService>();
		files.ReadAllTextAsync(Arg.Any<string>(), cancellation.Token).Returns(_ =>
		{
			cancellation.Cancel();
			return Task.FromCanceled<string>(cancellation.Token);
		});
		files.ReadAllTextAsync(Arg.Any<string>()).Returns(
			"""[{"id":"82997328-25ab-44db-b17e-1a136e6b30c3","code":"EUR","symbol":"€","englishName":"Euro"}]""");
		using ServiceProvider provider = CreateProvider(files);
		using IServiceScope scope = provider.CreateScope();
		ICurrencyCatalogService catalog = scope.ServiceProvider.GetRequiredService<ICurrencyCatalogService>();
		Guid id = Guid.Parse("82997328-25ab-44db-b17e-1a136e6b30c3");

		Assert.CatchAsync<OperationCanceledException>(() => catalog.GetById(id, cancellation.Token));
		Assert.That((await catalog.GetById(id)).Code, Is.EqualTo("EUR"));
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

	private static ServiceProvider CreateProvider(IFileService? files = null)
	{
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddCurrencyCatalog();
		if (files is not null) { services.AddSingleton(files); }
		return services.BuildServiceProvider(true);
	}
}
