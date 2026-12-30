using Administration.DataAccess.Contracts;
using Master.Contracts.Services.Security;
using Security.Contracts.Authentication;
using Shared.Contracts;
using Synchronization.Contracts.Adapters.Master;
using Synchronization.Contracts.Services.Synchronizations;

namespace Dehb.WinUi.Hosting;

/// <summary>
/// Authenticates one in-process Master call with the selected Windows account.
/// The account must pass silent token acquisition for the requested tenant profile.
/// Interactive sign-in remains an explicit command in the Windows UI.
/// Only the current server scope receives the verified Owner key.
/// No access token is stored in the workspace or forwarded to local storage.
/// The test registry is initialized on demand so offline Local work can start independently.
/// A new scope performs the same checks for background registration removal.
/// </summary>
internal sealed class LocalMasterOwnerContext : IMasterOwnerContext
{
	private readonly IAccessTokenProvider _tokens;
	private readonly LocalMasterRegistry _registry;
	private readonly ISharedContext _shared;
	private readonly IAdministrationUnitOfWork _unit;
	private string? _ownerKey;

	public LocalMasterOwnerContext(
		IAccessTokenProvider tokens,
		LocalMasterRegistry registry,
		ISharedContext shared,
		IAdministrationUnitOfWork unit)
	{
		_tokens = tokens;
		_registry = registry;
		_shared = shared;
		_unit = unit;
	}

	public string GetOwnerKey() => _ownerKey ?? throw new InvalidOperationException("No authenticated Master account.");

	public async Task<bool> Authenticate(string expectedOwnerKey, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (_ownerKey is not null)
		{
			return _ownerKey == expectedOwnerKey;
		}
		if (string.IsNullOrWhiteSpace(expectedOwnerKey))
		{
			return false;
		}
		try
		{
			await _tokens.AcquireAccessToken(expectedOwnerKey, cancellationToken);
		}
		catch (OwnerMismatchException)
		{
			return false;
		}
		catch (AuthenticationRequiredException error)
		{
			throw new MasterRequestException(
				SynchronizationStopReason.TokenMissing,
				"Sign in with the selected account to continue.",
				error);
		}

		await _registry.EnsureCreated(
			_shared,
			_unit,
			cancellationToken);
		_ownerKey = expectedOwnerKey;
		return true;
	}
}
