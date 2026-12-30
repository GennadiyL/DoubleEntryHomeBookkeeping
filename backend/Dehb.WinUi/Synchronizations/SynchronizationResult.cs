using System.Globalization;
using Synchronization.Contracts.Services.Diagnostics;
using Synchronization.Contracts.Services.Synchronizations;

namespace Dehb.WinUi.Synchronizations;

/// <summary>
/// Formats the latest synchronization attempt for the current Local.
/// Both the result popup and its text export use the same summary.
/// The installed revision comes from the reopened Local after the attempt.
/// Optional diagnostics add received changes and messages when available.
/// A disconnected Local retains its data and no longer offers a retry.
/// Routine automatic success does not interrupt work with a popup.
/// An incomplete attempt requires an explicit decision during exit.
/// </summary>
internal sealed class SynchronizationResult
{
	public required string LocalName { get; init; }
	public SynchronizeInfo? Result { get; init; }
	public string? Error { get; init; }
	public long? InstalledRevision { get; init; }
	public SyncReportInfo? Report { get; init; }
	public bool Completed => Result?.Outcome == SynchronizationOutcome.Complete && Error is null;
	public bool NeedsAttention => !Completed || Report?.Messages.Count > 0;

	public string Summary()
	{
		List<string> lines =
		[
			"Local   " + LocalName,
			"Outcome   " + (Result?.Outcome.ToString() ?? "Failed"),
			"Installed revision   " + (InstalledRevision?.ToString(CultureInfo.InvariantCulture) ?? "Unavailable")
		];
		if (Result?.Reason is { } reason)
		{
			lines.Add("Reason   " + reason);
		}
		if (Error is not null)
		{
			lines.Add(Error);
		}
		switch (Result?.Outcome)
		{
			case SynchronizationOutcome.Disconnected:
				lines.Add("This Local was disconnected. Your data and unsent edits are available offline.");
				break;
			case SynchronizationOutcome.AuthorizationRequired:
				lines.Add("Sign in with the original account in Databases, then choose Sync now.");
				break;
			case SynchronizationOutcome.Complete:
				break;
			default:
				lines.Add("Changes already applied to Master or installed locally are retained. Choose Sync now to retry.");
				break;
		}
		if (Report is not null)
		{
			foreach (SyncReportItemInfo item in Report.Items)
			{
				List<string> changes = [];
				if (item.Created > 0)
				{
					changes.Add($"{item.Created} added");
				}
				if (item.Updated > 0)
				{
					changes.Add($"{item.Updated} updated");
				}
				if (item.Deleted > 0)
				{
					changes.Add($"{item.Deleted} deleted");
				}
				if (changes.Count > 0)
				{
					lines.Add(item.EntityType + "   " + string.Join(", ", changes));
				}
			}
			lines.AddRange(Report.Messages);
		}
		return string.Join(Environment.NewLine + Environment.NewLine, lines);
	}
}
