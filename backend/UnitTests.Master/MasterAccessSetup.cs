using Administration.DataAccess.Contracts;
using Business.Models.Entities.Administration;
using Business.Models.Enums;
using DataAccess.Contracts.Commands;
using Master.Contracts.Services.Security;
using Master.Impl.Operations.MasterRegistry;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shared.Contracts.Storage;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace UnitTests.Master;

/// <summary>
/// Supplies the authenticated publication used by the Master access tests.
/// The registry operation runs against substituted administration repositories.
/// A Created publication allows its originator to submit or acknowledge the initial data.
/// Tests control the lease and isolate the transaction and publication operations.
/// Access belongs to the owner while database reads and writes have no object lease.
/// Each provider receives independent state and the production registration lookup.
/// </summary>
internal static class MasterAccessSetup
{
	internal const string OwnerKey = "51111111-1111-4111-8111-111111111111";
	internal const string MasterKey = "52222222-2222-4222-8222-222222222222";
	internal const string LocalKey = "53333333-3333-4333-8333-333333333333";
	internal const string OwnerLock = $"locks/{OwnerKey}.lock";

	internal static void AddOwnerRegistry(this IServiceCollection services)
	{
		IMasterOwnerContext caller = Substitute.For<IMasterOwnerContext>();
		caller.GetOwnerKey().Returns(OwnerKey);
		Owner owner = new() { Id = Guid.NewGuid(), OwnerKey = OwnerKey };
		MasterEntity publication = new()
		{
			Id = Guid.Parse(MasterKey),
			OwnerId = owner.Id,
			OriginatorKey = LocalKey,
			State = MasterState.Created
		};
		IAdministrationUnitOfWork admin = Substitute.For<IAdministrationUnitOfWork>();
		admin.OwnerRepo.GetByOwnerKey(OwnerKey, Arg.Any<CancellationToken>()).Returns(owner);
		admin.MasterRepo.GetById(
			owner.Id,
			publication.Id,
			Arg.Any<CancellationToken>()).Returns(publication);
		admin.MasterRepo.Activate(
			owner.Id,
			publication.Id,
			LocalKey,
			Arg.Any<CancellationToken>()).Returns(true);
		services.AddSingleton(caller);
		services.AddSingleton(admin);
		services.AddSingleton(Substitute.For<IStorageProcessorFactory>());
		services.AddSingleton(Substitute.For<IPurgeDeletedCommand>());
		services.AddScoped<IMasterRegistryOperation, MasterRegistryOperation>();
	}
}
