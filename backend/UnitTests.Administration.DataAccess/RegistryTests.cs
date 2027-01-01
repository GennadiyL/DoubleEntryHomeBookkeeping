using DataAccess.Core.EntityFramework.Contracts;
using Administration.DataAccess.Contracts;
using Administration.DataAccess.Contracts.Repositories;
using Administration.DataAccess.EntityFramework;
using Business.Models.Entities.Administration;
using Business.Models.Enums;
using DataAccess.Core.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace UnitTests.Administration.DataAccess;

/// <summary>
/// Exercises the registry contract against a relational database.
/// One SQLite connection keeps the test database alive across scopes.
/// Each test starts with one owner and a staged Master.
/// Conditional writes use the same repositories as Azure SQL.
/// Separate scopes verify committed and rolled-back state.
/// Filtered indexes enforce publication uniqueness.
/// Provider-specific SQL generation is tested separately.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "NUnit TearDown disposes the connection after each test.")]
[TestFixture(Category = "Local")]
public sealed class RegistryTests
{
	private readonly DateTime _time = DateTime.UnixEpoch.AddTicks(1234567);
	private readonly Owner _owner = new() { Id = Guid.NewGuid(), OwnerKey = Guid.NewGuid().ToString("D") };
	private readonly string _origin = Guid.NewGuid().ToString("D");
	private SqliteConnection _connection = null!;
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private IAdministrationUnitOfWork _unit = null!;
	private Guid _id;
	private IMasterRepository Masters => _unit.MasterRepo;

	[SetUp]
	public async Task SetUp()
	{
		_connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
		await _connection.OpenAsync();
		ServiceCollection services = new();
		services.AddAdministrationEntityFrameworkModule(options => options.UseSqlite(_connection));
		_provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
		_scope = _provider.CreateAsyncScope();
		_unit = _scope.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>();
		await ((IEntityFrameworkUnitOfWork)_unit).Database.EnsureCreatedAsync();
		_unit.OwnerRepo.Add(_owner);
		_id = Stage();
		await _unit.SaveChanges();
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
		await _connection.DisposeAsync();
	}

	private Guid Stage()
	{
		MasterEntity master = new()
		{
			Id = Guid.NewGuid(),
			OwnerId = _owner.Id,
			OriginatorKey = _origin,
			State = MasterState.New,
			LastOriginatorEdit = _time
		};
		Masters.Add(master);
		return master.Id;
	}

	[Test]
	public async Task Disposal_ClosesTheContextAndRejectsCachedRepositoryAccess()
	{
		IMasterRepository repository = _unit.MasterRepo;
		await _unit.DisposeAsync();
		((IDisposable)_unit).Dispose();
		Assert.Throws<ObjectDisposedException>(() => _ = _unit.MasterRepo);
		Assert.ThrowsAsync<ObjectDisposedException>(() => repository.GetById(_owner.Id, _id));
	}

	[Test]
	public async Task Reads_AreDetachedAndOwnerScoped()
	{
		Owner? owner = await _unit.OwnerRepo.GetByOwnerKey(_owner.OwnerKey);
		Assert.That(owner, Is.EqualTo(_owner));
		Assert.That(owner, Is.Not.SameAs(_owner));
		Guid other = Guid.NewGuid();
		Assert.That(await Masters.GetById(other, _id), Is.Null);
		Assert.That(await Masters.GetByOwner(other, MasterState.New), Is.Empty);
		Assert.That(await Masters.GetByOriginator(
			_owner.Id,
			"other",
			MasterState.New), Is.Empty);
		Assert.That(await Masters.GetByOriginator(
			_owner.Id,
			_origin,
			MasterState.New), Has.Count.EqualTo(1));
		Assert.That(await Masters.Publish(
			other,
			_id,
			_time), Is.False);
		Assert.That(await Masters.Delete(other, _id), Is.False);
		Assert.That(await Masters.DeleteIfNew(other, _id), Is.False);
		Assert.That(await Masters.DeleteIfNew(_owner.Id, _id), Is.True);
		Assert.That(await Masters.DeleteIfNew(_owner.Id, _id), Is.False);
	}

	[Test]
	public async Task Contact_OnlyAdvancesAndProtectsAgainstStaleCleanup()
	{
		Assert.That(await Masters.Activate(
			_owner.Id,
			_id,
			_origin), Is.False);
		Assert.That(await Masters.Publish(
			_owner.Id,
			_id,
			_time), Is.True);
		Assert.That(await Masters.Publish(
			_owner.Id,
			_id,
			_time), Is.False);
		Assert.That(await Masters.DeleteIfNew(_owner.Id, _id), Is.False);
		DateTime later = _time.AddTicks(1);
		Assert.That(await Masters.RecordOriginatorContact(
			_owner.Id,
			_id,
			"other",
			later), Is.False);
		Assert.That(await Masters.RecordOriginatorContact(
			_owner.Id,
			_id,
			_origin,
			later), Is.True);
		Assert.That(await Masters.RecordOriginatorContact(
			_owner.Id,
			_id,
			_origin,
			_time), Is.False);
		Assert.That(await Masters.RecordOriginatorContact(
			_owner.Id,
			_id,
			_origin,
			later), Is.False);
		MasterEntity row = (await Masters.GetById(_owner.Id, _id))!;
		Assert.That(row.LastOriginatorEdit.Kind, Is.EqualTo(DateTimeKind.Utc));
		Assert.That(row.LastOriginatorContact!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
		Assert.That(row.LastOriginatorContact, Is.EqualTo(later));
		Assert.That(await Masters.MarkPurgedIfExpired(_owner.Id, _id), Is.False);
		Assert.That(await Masters.ExpireIfCreated(
			_owner.Id,
			_id,
			_time), Is.False);
		Assert.That(await Masters.ExpireIfCreated(
			_owner.Id,
			_id,
			later), Is.True);
		Assert.That((await Masters.GetById(_owner.Id, _id))!.State, Is.EqualTo(MasterState.Expired));
		Assert.That(await Masters.GetByOwner(_owner.Id, MasterState.Created), Is.Empty);
		Assert.That(await Masters.Delete(_owner.Id, _id), Is.False);
		Assert.That(await Masters.MarkPurgedIfExpired(Guid.NewGuid(), _id), Is.False);
		Assert.That(await Masters.MarkPurgedIfExpired(_owner.Id, _id), Is.True);
		Assert.That(await Masters.MarkPurgedIfExpired(_owner.Id, _id), Is.False);
		Assert.That(await Masters.GetByOwner(_owner.Id, MasterState.Expired), Is.Empty);
		MasterEntity purged = (await Masters.GetById(_owner.Id, _id))!;
		Assert.That(purged.State, Is.EqualTo(MasterState.Purged));
		Assert.That(purged.OriginatorKey, Is.EqualTo(_origin));
		Assert.That(await Masters.Delete(_owner.Id, _id), Is.False);
		Assert.That(await Masters.Activate(
			_owner.Id,
			_id,
			row.OriginatorKey), Is.False);
		Assert.That(await _unit.DeletedMasterRepo.Exists(_owner.Id, _id), Is.False);
	}

	[Test]
	public async Task Activation_ProtectsThePredecessorAndAllowsAnotherActiveMaster()
	{
		await Masters.Publish(
			_owner.Id,
			_id,
			_time);
		Guid next = Stage();
		await _unit.SaveChanges();
		Assert.That(await Masters.Activate(
			_owner.Id,
			_id,
			"other"), Is.False);
		Assert.That(await Masters.Activate(
			_owner.Id,
			_id,
			_origin), Is.True);
		Assert.That(await Masters.Activate(
			_owner.Id,
			_id,
			_origin), Is.False);
		Assert.That(await Masters.DeleteIfCreated(_owner.Id, _id), Is.False);
		Assert.That(await Masters.ExpireIfCreated(_owner.Id, _id, _time), Is.False);
		Assert.That(await Masters.MarkPurgedIfExpired(_owner.Id, _id), Is.False);
		Assert.That(await Masters.RecordOriginatorContact(_owner.Id, _id, _origin, _time.AddDays(1)), Is.False);
		Assert.That(await Masters.Publish(
			_owner.Id,
			next,
			_time), Is.True);
		Assert.That(await Masters.Activate(
			_owner.Id,
			next,
			_origin), Is.True);
		Assert.That(await Masters.GetByOwner(_owner.Id, MasterState.Active), Has.Count.EqualTo(2));
	}

	[Test]
	public async Task DuplicateStaging_RejectsTheSecondNewMaster()
	{
		Stage();
		Assert.ThrowsAsync<DbUpdateException>(() => _unit.SaveChanges());
		Assert.That(await Masters.GetByOwner(_owner.Id, MasterState.New), Has.Count.EqualTo(1));
	}

	[Test]
	public async Task CancelledPublication_LeavesTheStagedRowUnchanged()
	{
		using CancellationTokenSource cancellation = new();
		cancellation.Cancel();
		Assert.CatchAsync<OperationCanceledException>(() => Masters.Publish(
			_owner.Id,
			_id,
			_time,
			cancellation.Token));
		Assert.That((await Masters.GetById(_owner.Id, _id))!.State, Is.EqualTo(MasterState.New));
	}

	[Test]
	public async Task Replacement_RollbackRestoresBothStates()
	{
		await Masters.Publish(
			_owner.Id,
			_id,
			_time);
		Guid next = Stage();
		await _unit.SaveChanges();
		Assert.ThrowsAsync<SqliteException>(() => Masters.Publish(
			_owner.Id,
			next,
			_time));
		IUnitOfWorkTransaction transaction = await _unit.BeginTransaction();
		Assert.That(await Masters.DeleteIfCreated(_owner.Id, _id), Is.True);
		Assert.That(await Masters.Publish(
			_owner.Id,
			next,
			_time), Is.True);
		await _unit.RollbackTransaction(transaction);
		await using AsyncServiceScope scope = _provider.CreateAsyncScope();
		IMasterRepository read = scope.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>().MasterRepo;
		Assert.That((await read.GetById(_owner.Id, _id))!.State, Is.EqualTo(MasterState.Created));
		Assert.That((await read.GetById(_owner.Id, next))!.State, Is.EqualTo(MasterState.New));
	}

	[TestCase(true)]
	[TestCase(false)]
	public async Task ExplicitDeletion_PersistsEvidenceOnlyOnCommit(bool commit)
	{
		await Masters.Publish(_owner.Id, _id, _time);
		IUnitOfWorkTransaction transaction = await _unit.BeginTransaction();
		Assert.That(await Masters.Delete(_owner.Id, _id), Is.True);
		_unit.DeletedMasterRepo.Add(new DeletedMaster { Id = _id, OwnerId = _owner.Id });
		await _unit.SaveChanges();
		if (commit)
		{
			await _unit.CommitTransaction(transaction);
		}
		else
		{
			await _unit.RollbackTransaction(transaction);
		}
		await using AsyncServiceScope scope = _provider.CreateAsyncScope();
		IAdministrationUnitOfWork read = scope.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>();
		Assert.That(await read.DeletedMasterRepo.Exists(_owner.Id, _id), Is.EqualTo(commit));
		Assert.That(await read.DeletedMasterRepo.Exists(Guid.NewGuid(), _id), Is.False);
		Assert.That(await read.MasterRepo.GetById(_owner.Id, _id) is null, Is.EqualTo(commit));
	}
}
