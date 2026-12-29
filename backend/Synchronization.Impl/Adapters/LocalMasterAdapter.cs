using Business.Models.Enums;
using Exchange.Models.Databases;
using Master.Contracts.Services;
using Master.Contracts.Services.Security;
using Microsoft.Extensions.DependencyInjection;
using Synchronization.Contracts.Adapters.Databases;
using Synchronization.Contracts.Adapters.Master;
using MasterDtos = Master.Contracts.Services.Synchronizations;

namespace Synchronization.Impl.Adapters;

/// <summary>
/// Routes Databases operations to the in-process Master services.
/// Each call uses a fresh server scope with an authenticated owner context.
/// The selected account must match that context on every protected call.
/// Master administration handles publication, registration and deletion.
/// Master synchronization checks the publication and the Local registration.
/// The adapter maps transfer contracts without changing batch identities.
/// Snapshot streams remain owned by the sender on upload and the recipient on download.
/// </summary>
internal sealed class LocalMasterAdapter : IMasterAdapter
{
	private readonly IServiceScopeFactory _scopes;

	public LocalMasterAdapter(IServiceScopeFactory scopes) => _scopes = scopes;

	public async Task<AuthorizationResult> CheckAuthorization(
		string ownerKey,
		string masterDatasetKey,
		string localDatasetKey,
		CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
		return MatchesOwner(scope.ServiceProvider, ownerKey) ? AuthorizationResult.Authorized : AuthorizationResult.LoginRequired;
	}

	public async Task<IReadOnlyList<MasterPublicInfo>> ListMasters(string ownerKey, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
		return await Resolve<IMasterAdministrationService>(scope.ServiceProvider, ownerKey).ListMasters(cancellationToken);
	}

	public async Task<string> CreateMaster(
		string ownerKey,
		CreateMasterParam param,
		CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
		return await Resolve<IMasterAdministrationService>(scope.ServiceProvider, ownerKey).CreateMaster(param, cancellationToken);
	}

	public async Task<long> RegisterLocal(
		string ownerKey,
		string masterDatasetKey,
		string localDatasetKey,
		CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
		return await Resolve<IMasterAdministrationService>(scope.ServiceProvider, ownerKey).RegisterLocal(
			masterDatasetKey,
			localDatasetKey,
			cancellationToken);
	}

	public async Task UnregisterLocal(
		string ownerKey,
		string masterDatasetKey,
		string localDatasetKey,
		CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
		await Resolve<IMasterAdministrationService>(scope.ServiceProvider, ownerKey).UnregisterLocal(
			masterDatasetKey,
			localDatasetKey,
			cancellationToken);
	}

	public async Task DeleteMaster(
		string ownerKey,
		string masterDatasetKey,
		CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
		await Resolve<IMasterAdministrationService>(scope.ServiceProvider, ownerKey).DeleteMaster(masterDatasetKey, cancellationToken);
	}

	public async Task<SynchronizeResponse> Synchronize(
		string ownerKey,
		SynchronizeRequest request,
		CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
		IMasterService service = Resolve<IMasterService>(scope.ServiceProvider, ownerKey);
		MasterDtos.SynchronizeRequest command = new() { Container = request.Container };
		MasterDtos.SynchronizeResponse result = await service.Synchronize(command, cancellationToken);
		return new SynchronizeResponse { Revision = result.Revision };
	}

	public async Task<DownloadResponse> Download(
		string ownerKey,
		DownloadRequest request,
		CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
		IMasterService service = Resolve<IMasterService>(scope.ServiceProvider, ownerKey);
		MasterDtos.DownloadRequest command = new()
		{
			MasterDatasetKey = request.MasterDatasetKey,
			LocalDatasetKey = request.LocalDatasetKey,
			MinimumRevision = request.MinimumRevision
		};
		MasterDtos.DownloadResponse result = await service.Download(command, cancellationToken);
		return new DownloadResponse { Revision = result.Revision, Content = result.Content };
	}

	public async Task<AcknowledgeResponse> Acknowledge(
		string ownerKey,
		AcknowledgeRequest request,
		CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
		IMasterService service = Resolve<IMasterService>(scope.ServiceProvider, ownerKey);
		MasterDtos.AcknowledgeRequest command = new()
		{
			MasterDatasetKey = request.MasterDatasetKey,
			LocalDatasetKey = request.LocalDatasetKey,
			InstalledRevision = request.InstalledRevision
		};
		MasterDtos.AcknowledgeResponse result = await service.Acknowledge(command, cancellationToken);
		return new AcknowledgeResponse { IsSuccess = result.IsSuccess };
	}

	private static bool MatchesOwner(IServiceProvider services, string ownerKey) =>
		!string.IsNullOrWhiteSpace(ownerKey) &&
		services.GetRequiredService<IMasterOwnerContext>().GetOwnerKey() == ownerKey;

	private static TService Resolve<TService>(IServiceProvider services, string ownerKey) where TService : class
	{
		if (!MatchesOwner(services, ownerKey))
		{
			throw new MasterOperationException(MasterFailure.MasterUnavailable, "The selected account is unavailable.");
		}
		return services.GetRequiredService<TService>();
	}
}
