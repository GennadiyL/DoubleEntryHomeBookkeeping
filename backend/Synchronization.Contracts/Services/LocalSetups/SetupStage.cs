namespace Synchronization.Contracts.Services.LocalSetups;

/// <summary>
/// Identifies the current activity of a Create or Connect call.
/// Create starts with Master creation and Connect starts with registration.
/// Download selects a published revision for the registered Local.
/// Preparation validates the candidate before installation.
/// Cancellation stops being available when installation starts.
/// Acknowledgement follows successful installation of the selected revision.
/// Progress notifications do not determine the outcome of the call.
/// </summary>
public enum SetupStage
{
	CreatingMaster = 1,
	RegisteringLocal = 2,
	Downloading = 3,
	PreparingLocal = 4,
	InstallingLocal = 5,
	Acknowledging = 6
}
