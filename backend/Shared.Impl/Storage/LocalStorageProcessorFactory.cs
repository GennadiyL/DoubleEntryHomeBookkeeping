using Microsoft.Extensions.Configuration;
using Shared.Contracts;
using Shared.Contracts.Storage;

namespace Shared.Impl.Storage;

/// <summary>
/// Creates Local processors using the host's fileStorage configuration.
/// Reads the root for each creation and resolves relative paths against the application directory.
/// Each processor keeps its own resolved root for its lifetime.
/// The factory retains dependencies only and does not cache processors or perform file access.
/// Missing configuration is reported when a processor is requested.
/// </summary>
internal sealed class LocalStorageProcessorFactory : IStorageProcessorFactory
{
	private readonly ISharedContext _sharedContext;
	private readonly IConfiguration _configuration;

	public LocalStorageProcessorFactory(ISharedContext sharedContext, IConfiguration configuration)
	{
		_sharedContext = sharedContext;
		_configuration = configuration;
	}

	public IStorageProcessor CreateProcessor()
	{
		string? root = _configuration["fileStorage:Root"];
		if (string.IsNullOrWhiteSpace(root))
		{
			throw new InvalidOperationException("Configure fileStorage:Root before creating a Local storage processor.");
		}

		string fullRoot = Path.GetFullPath(root, AppContext.BaseDirectory);
		return new LocalStorageProcessor(_sharedContext, fullRoot);
	}
}
