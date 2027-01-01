using Administration.DataAccess.Contracts;
using Business.Models.Entities.Administration;
using Business.Models.Enums;
using Master.Contracts.Services.Security;
using Shared.Contracts;
using MasterEntity = Business.Models.Entities.Administration.Master;
using Business.Models.Constants;
using Business.Models.Entities.Config;
using NSubstitute;
using Shared.Contracts.Config;
using Business.Models.Entities.Synchronizations;
using DataAccess.Contracts;
using DataAccess.EntityFramework.SqLite;
using Master.Impl;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Impl;
using NUnit.Framework;

namespace UnitTests.EntityFramework.SqLite.Master;

/// <summary>
/// Owns isolated persistent and temporary roots for Master integration tests.
/// Seeds a real SQLite database using the production schema scripts.
/// Uses the production factory, storage processor and Master registrations.
/// Test setup can open persistent data explicitly without using a working copy.
/// Each service invocation receives a separate dependency scope.
/// Revision snapshots are standalone database files in the persistent dataset directory.
/// SQL helpers open short-lived connections so publication can replace the main file.
/// Disposal removes only the generated test root after providers have been disposed.
/// </summary>
internal sealed class MasterTestStore : IDisposable
{
	internal const string MasterKey = "00000000-0000-0000-0000-000000000004";
	internal const string OwnerKey = "51111111-1111-4111-8111-111111111111";
	internal const string OwnerLock = $"locks/{OwnerKey}.lock";
	internal static readonly DateTime Now = new(
		2026,
		10,
		22,
		12,
		0,
		0,
		DateTimeKind.Utc);

	public string Root { get; } = Directory.CreateTempSubdirectory("dehb-master-tests-").FullName;
	public string StorageRoot => Path.Combine(Root, "storage");
	public string TempRoot => Path.Combine(Root, "temp");
	public string DatasetDirectory => Path.Combine(StorageRoot, StorageValues.MasterDirectoryName(MasterKey));
	public string DatabasePath => Path.Combine(DatasetDirectory, StorageValues.MasterFileName);

	public async Task Initialize(long revision = 0)
	{
		Directory.CreateDirectory(DatasetDirectory);
		Directory.CreateDirectory(TempRoot);
		await using (SqliteConnection connection = new($"Data Source={DatabasePath};Pooling=False"))
		{
			await connection.OpenAsync();
			foreach (string name in new[] { "001-schema.sql", "002-initial-data.sql" })
			{
				await using SqliteCommand command = connection.CreateCommand();
				command.CommandText = await File.ReadAllTextAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "SqlAssets", name));
				await command.ExecuteNonQueryAsync();
			}
		}
		using ServiceProvider provider = CreateProvider();
		using IServiceScope scope = provider.CreateScope();
		IMasterUnitOfWork unit = OpenMaster(scope.ServiceProvider);
		SystemConfig config = (await unit.SystemConfigRepo.GetAll()).Single();
		config.OwnerKey = OwnerKey;
		config.MasterDatasetKey = MasterKey;
		config.CurrentRevision = revision;
		unit.SystemConfigRepo.Update(config);
		unit.LocalRegistrationRepo.Add(new LocalRegistration { Id = Guid.NewGuid(), LocalDatasetKey = "local", Registered = Now });
		await unit.SaveChanges();
	}

	public ServiceProvider CreateProvider(Action<IServiceCollection>? configure = null)
	{
		ServiceCollection services = new();
		IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
		{
			[StorageValues.LocalDirectoryConfigurationKey] = Root,
			["fileStorage:Root"] = StorageRoot
		}).Build();
		services.AddSingleton(configuration);
		services.AddSharedModule();
		IConfigurationService directories = Substitute.For<IConfigurationService>();
		directories.GetTempDirectory().Returns(TempRoot);
		services.AddSingleton(directories);
		services.AddEntityFrameworkSqLiteModule();
		services.AddMasterModule();
		AddActivePublication(services);
		IDateTimeService clock = Substitute.For<IDateTimeService>();
		clock.UtcNow.Returns(Now);
		services.AddSingleton(clock);
		configure?.Invoke(services);
		return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
	}

	internal static void AddActivePublication(IServiceCollection services)
	{
		IMasterOwnerContext caller = Substitute.For<IMasterOwnerContext>();
		caller.GetOwnerKey().Returns(OwnerKey);
		caller.Authenticate(OwnerKey, Arg.Any<CancellationToken>()).Returns(true);
		Owner owner = new() { Id = Guid.NewGuid(), OwnerKey = OwnerKey };
		MasterEntity master = new()
		{
			Id = Guid.Parse(MasterKey),
			OwnerId = owner.Id,
			OriginatorKey = "00000000-0000-0000-0000-000000000006",
			State = MasterState.Active
		};
		IAdministrationUnitOfWork admin = Substitute.For<IAdministrationUnitOfWork>();
		admin.OwnerRepo.GetByOwnerKey(OwnerKey, Arg.Any<CancellationToken>()).Returns(owner);
		admin.MasterRepo.GetById(
			owner.Id,
			master.Id,
			Arg.Any<CancellationToken>()).Returns(master);
		services.AddSingleton(caller);
		services.AddSingleton(admin);
		services.AddMasterAdministration();
	}

	public IMasterUnitOfWork OpenMaster(IServiceProvider provider) =>
		provider.GetRequiredService<IUnitOfWorkFactory>().CreateMaster(MasterKey, DatasetDirectory);

	public async Task Execute(string sql)
	{
		await using SqliteConnection connection = new($"Data Source={DatabasePath};Pooling=False");
		await connection.OpenAsync();
		await using SqliteCommand command = connection.CreateCommand();
		command.CommandText = sql;
		await command.ExecuteNonQueryAsync();
	}

	public async Task<long> Scalar(string sql)
	{
		await using SqliteConnection connection = new($"Data Source={DatabasePath};Pooling=False");
		await connection.OpenAsync();
		await using SqliteCommand command = connection.CreateCommand();
		command.CommandText = sql;
		return (long)(await command.ExecuteScalarAsync())!;
	}

	public void Snapshot(long revision) => File.Copy(DatabasePath, Path.Combine(DatasetDirectory, StorageValues.SnapshotFileName(revision)), true);

	public void Dispose() => Directory.Delete(Root, true);
}
