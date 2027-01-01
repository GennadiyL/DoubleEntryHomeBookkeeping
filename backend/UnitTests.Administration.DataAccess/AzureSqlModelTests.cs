using DataAccess.Core.EntityFramework.Contracts;
using Administration.DataAccess.Contracts.Repositories;
using Administration.DataAccess.Contracts;
using Administration.DataAccess.EntityFramework.AzureSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace UnitTests.Administration.DataAccess;

/// <summary>
/// Validates Azure SQL registration and SQL Server mapping offline.
/// The connection string is used solely to select the provider.
/// Script generation uses EF Core metadata without opening a connection.
/// Key widths, timestamp precision and state storage match the registry.
/// Filtered indexes protect both pending lifecycle states.
/// Scope checks verify unit of work and repository lifetimes.
/// Live database execution is outside this fixture.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class AzureSqlModelTests
{
	[Test]
	public async Task AzureSql_RegistersScopedRegistryAndGeneratesPublicationSchema()
	{
		ServiceCollection services = new();
		services.AddAdministrationAzureSqlModule("Server=localhost;Database=Registry;Integrated Security=true");
		await using ServiceProvider provider = services.BuildServiceProvider(true);
		await using AsyncServiceScope scope = provider.CreateAsyncScope();
		IAdministrationUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>();
		Assert.That(unit.OwnerRepo, Is.SameAs(unit.OwnerRepo));
		Assert.That(unit.MasterRepo, Is.SameAs(unit.MasterRepo));
		Assert.That(unit.DeletedMasterRepo, Is.SameAs(unit.DeletedMasterRepo));
		Assert.That(scope.ServiceProvider.GetService<IOwnerRepository>(), Is.Null);
		Assert.That(scope.ServiceProvider.GetService<IMasterRepository>(), Is.Null);
		Assert.That(scope.ServiceProvider.GetService<IDeletedMasterRepository>(), Is.Null);
		using IServiceScope other = provider.CreateScope();
		Assert.That(other.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>(), Is.Not.SameAs(unit));
		string ddl = ((IEntityFrameworkUnitOfWork)unit).Database.GenerateCreateScript();
		Assert.That(ddl, Does.Contain("[OwnerKey] varchar(36) NOT NULL"));
		Assert.That(ddl, Does.Contain("[OriginatorKey] varchar(36) NOT NULL"));
		Assert.That(ddl, Does.Contain("[State] tinyint NOT NULL"));
		Assert.That(ddl, Does.Contain("[LastOriginatorEdit] datetime2(7) NOT NULL"));
		Assert.That(ddl, Does.Contain("[State] IN (2, 3, 4, 5)"));
		Assert.That(ddl, Does.Contain("[LastOriginatorContact] datetime2(7) NULL"));
		Assert.That(ddl, Does.Contain("WHERE [State] = 1"));
		Assert.That(ddl, Does.Contain("WHERE [State] = 2"));
		Assert.That(ddl, Does.Contain("FK_DeletedMaster_Owner"));
	}
}
