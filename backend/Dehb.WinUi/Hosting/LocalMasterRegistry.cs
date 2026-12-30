using Administration.DataAccess.Contracts;
using DataAccess.Core.EntityFramework.Contracts;
using Microsoft.Extensions.Configuration;
using Shared.Contracts;

namespace Dehb.WinUi.Hosting;

/// <summary>
/// Initializes the in-process SQLite registry when Master is first used.
/// Offline startup and Local operations do not require access to the server directory.
/// Concurrent first calls share one initialization within the Windows host.
/// Only successful creation marks the registry ready.
/// Failed or cancelled initialization can be retried by a later call.
/// The caller owns the scoped unit of work and shared services.
/// The initializer retains no credentials or Owner identity.
/// </summary>
internal sealed partial class LocalMasterRegistry : IDisposable
{
	private readonly SemaphoreSlim _gate = new(1, 1);
	private readonly string _root;
	private volatile bool _ready;

	public LocalMasterRegistry(IConfiguration configuration) => _root = configuration["fileStorage:Root"]!;

	public async Task EnsureCreated(
		ISharedContext shared,
		IAdministrationUnitOfWork unit,
		CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (_ready)
		{
			return;
		}
		await _gate.WaitAsync(cancellationToken);
		try
		{
			if (!_ready)
			{
				shared.DirectoryService.CreateDirectory(_root);
				await ((IEntityFrameworkUnitOfWork)unit).Database.EnsureCreatedAsync(cancellationToken);
				_ready = true;
			}
		}
		finally
		{
			_gate.Release();
		}
	}

	public void Dispose() => _gate.Dispose();
}
