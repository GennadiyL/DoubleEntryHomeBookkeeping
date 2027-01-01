using System.Data.Common;
using Synchronization.Contracts.Services.LocalSetups;

namespace Dehb.WinUi.Setups;

internal sealed class LocalAvailability
{
	private readonly Dictionary<string, string> _names = new();
	private LocalDiscoveryInfo? _discovery;

	public IReadOnlyList<LocalInfo> Locals => _discovery?.Locals ?? [];
	public bool CanVerifyLinksAndNames => _discovery is not null &&
		_discovery.Unavailable.All(file => file.Reason == LocalReadFailure.InvalidOrIncompatible);
	public string? Restriction => CanVerifyLinksAndNames ? null :
		"Create Local is disabled because the app cannot check for duplicate names. " +
		"Browse Masters is disabled because the app cannot check existing Master links.";

	public static bool IsAccessFailure(Exception error) =>
		error is DbException or IOException or UnauthorizedAccessException;

	public void Update(LocalDiscoveryInfo? discovery, LocalInfo? current = null)
	{
		_discovery = discovery;
		if (current is not null)
		{
			_names[current.LocalDatasetKey] = current.DisplayName;
		}
		foreach (LocalInfo local in Locals)
		{
			_names[local.LocalDatasetKey] = local.DisplayName;
		}
	}

	public string? Warning()
	{
		if (_discovery is null)
		{
			return "Cannot check the Databases folder. Check your access to the folder and select Retry.";
		}
		if (_discovery.Unavailable.Count == 0)
		{
			return null;
		}
		return string.Join(Environment.NewLine, _discovery.Unavailable.Select(Describe));
	}

	public string CreateError()
	{
		if (CanVerifyLinksAndNames)
		{
			return "Could not read or save a Local. Check access to the Databases folder and try again.";
		}
		string reason = _discovery is null ? "Cannot read the Databases folder." :
			Describe(_discovery.Unavailable.First(file => file.Reason != LocalReadFailure.InvalidOrIncompatible));
		return $"Cannot check whether this Local name is already in use. {reason} Select Create to try again.";
	}

	private string Describe(UnavailableLocalInfo file)
	{
		string label = _names.TryGetValue(file.LocalDatasetKey, out string? name)
			? $"{name} ({file.FileName})" : file.FileName;
		return file.Reason switch
		{
			LocalReadFailure.AccessDenied => $"Access denied to {label}. Check your permission to read the file.",
			LocalReadFailure.InvalidOrIncompatible => $"{label} is invalid or incompatible with this version of the app.",
			_ => $"Cannot read {label}. Close any app using this file and check your access to it."
		};
	}
}
