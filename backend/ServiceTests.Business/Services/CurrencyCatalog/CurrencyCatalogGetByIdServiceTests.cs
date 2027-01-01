using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Business.Models.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Shared.Contracts;

namespace ServiceTests.Business.Services.CurrencyCatalog;

/// <summary>
/// Checks lookup by permanent currency identity.
/// Empty and unknown identifiers have different failure modes.
/// A cancelled read must allow another attempt.
/// A successful lookup does not write to the Local.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class CurrencyCatalogGetByIdServiceTests : CurrencyCatalogServiceTestsBase
{
	[Test]
	public void Lookup_RejectsInvalidIdentities()
	{
		ICurrencyCatalogService operation = Catalog;
		Assert.ThrowsAsync<ArgumentException>(() => operation.GetById(Guid.Empty));
		Assert.ThrowsAsync<CurrencyNotFoundException>(() => operation.GetById(Guid.NewGuid()));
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

	[Test]
	public async Task GetById_ResolvesPermanentIdentity()
	{
		Assert.That((await Catalog.GetById(CatalogId("EUR"))).Code, Is.EqualTo("EUR"));
		AssertNoWrites();
	}
}
