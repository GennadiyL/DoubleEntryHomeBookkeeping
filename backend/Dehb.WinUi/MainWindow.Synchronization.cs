using System.Diagnostics;
using Business.Models.Enums;
using Dehb.WinUi.Common;
using Dehb.WinUi.Dialogs;
using Dehb.WinUi.Synchronizations;
using Dehb.WinUi.UiSettingsTypes;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.Storage.Pickers;
using Shared.Contracts;
using Synchronization.Contracts.Services.Diagnostics;
using Synchronization.Contracts.Services.Synchronizations;
using Windows.Graphics;
using Windows.Networking.Connectivity;

namespace Dehb.WinUi;

public sealed partial class MainWindow
{
	private enum ExitDecision
	{
		Cancel,
		Retry,
		Exit
	}

	private readonly Dictionary<string, SynchronizationResult> _latest = new();

	private bool ShouldSynchronize(SyncTrigger trigger)
	{
		ILogService log = _sharedContext.LogService;
		Stopwatch elapsed = Stopwatch.StartNew();
		if (log.IsWarnEnabled)
		{
			log.Warn($"On Enter {nameof(ShouldSynchronize)}. Trigger={trigger}.");
		}
		try
		{
			if (_current?.OwnerKey is null || _session!.Host.ReadSyncTrigger() != trigger)
			{
				return false;
			}
			ConnectionProfile? profile = NetworkInformation.GetInternetConnectionProfile();
			return profile?.IsWlanConnectionProfile == true &&
				profile.GetNetworkConnectivityLevel() == NetworkConnectivityLevel.InternetAccess;
		}
		catch (Exception error)
		{
			log.Error($"On Error {nameof(ShouldSynchronize)}.", error);
			_error.Text = "Automatic synchronization unavailable. " + error.Message;
			return false;
		}
		finally
		{
			if (log.IsWarnEnabled)
			{
				log.Warn($"On Exit {nameof(ShouldSynchronize)}. ElapsedMs={elapsed.ElapsedMilliseconds}");
			}
		}
	}

	private async void OnClosing(AppWindow sender, AppWindowClosingEventArgs args)
	{
		if (_exitConfirmed)
		{
			return;
		}
		if (_busy || _session is not null && !ReferenceEquals(_session.Coordinator.Top(this), this))
		{
			args.Cancel = true;
			_cancelSynchronization?.Invoke();
			ActivateTop();
			return;
		}
		if (!ShouldSynchronize(SyncTrigger.OnExit))
		{
			return;
		}
		args.Cancel = true;
		ILogService log = _sharedContext.LogService;
		Stopwatch elapsed = Stopwatch.StartNew();
		log.Warn($"On Enter {nameof(OnClosing)}.");
		try
		{
			if (await Synchronize(SyncTrigger.OnExit))
			{
				_exitConfirmed = true;
			}
			else
			{
				await ShowDatabases();
			}
		}
		catch (Exception error)
		{
			log.Error($"On Error {nameof(OnClosing)}.", error);
			_error.Text = error.Message;
		}
		finally
		{
			if (log.IsWarnEnabled)
			{
				log.Warn($"On Exit {nameof(OnClosing)}. ElapsedMs={elapsed.ElapsedMilliseconds}");
			}
		}
		if (_exitConfirmed)
		{
			try
			{
				Close();
			}
			catch (Exception error)
			{
				log.Error($"On Error {nameof(Close)}.", error);
				_error.Text = error.Message;
			}
		}
	}

	private async Task SyncNow()
	{
		await Synchronize(SyncTrigger.ManualOnly);
		await ShowDatabases();
	}

	private async Task<bool> Synchronize(SyncTrigger trigger)
	{
		if (_busy || _session is null || !ReferenceEquals(_session.Coordinator.Top(this), this))
		{
			return false;
		}
		_busy = true;
		try
		{
			while (_current?.OwnerKey is not null)
			{
				string localKey = _current.LocalDatasetKey;
				SynchronizationResult latest = await RunSynchronization(_current.DisplayName, trigger);
				_latest[localKey] = latest;
				if (trigger != SyncTrigger.ManualOnly && !latest.NeedsAttention)
				{
					return true;
				}
				bool exiting = trigger == SyncTrigger.OnExit && !latest.Completed;
				ExitDecision decision = await ShowSynchronizationResult(latest, exiting);
				if (decision != ExitDecision.Retry)
				{
					return decision == ExitDecision.Exit;
				}
			}
			return false;
		}
		finally
		{
			_cancelSynchronization = null;
			_busy = false;
		}
	}

	private async Task<SynchronizationResult> RunSynchronization(string name, SyncTrigger trigger)
	{
		using SynchronizationViewModel model = new();
		UiSettings settings = ((App)Application.Current).UiSettings;
		using SynchronizationPopup popup = new(
			this,
			_session!.Coordinator,
			model,
			settings.SynchronizationProgressPopup);
		_cancelSynchronization = () => model.CancelCommand.Execute(null);
		Task<bool> closed = popup.Show();
		SynchronizeInfo? result = null;
		string? failure = null;
		long? installedRevision = null;
		SyncReportInfo? report = null;
		ILogService log = _sharedContext.LogService;
		Stopwatch elapsed = Stopwatch.StartNew();
		if (log.IsWarnEnabled)
		{
			log.Warn($"On Enter {nameof(RunSynchronization)}. Trigger={trigger}.");
		}
		try
		{
			IProgress<SynchronizationStage> progress = new Progress<SynchronizationStage>(model.Report);
			result = await _session.Host.Synchronize(progress, model.Token);
		}
		catch (Exception error)
		{
			log.Error($"On Error {nameof(RunSynchronization)}.", error);
			failure = error.Message;
		}
		finally
		{
			model.Complete();
			_cancelSynchronization = null;
			try
			{
				await RefreshLocal(forceReload: true);
				if (_current is null)
				{
					failure = (failure + " Local unavailable.").Trim();
				}
				else
				{
					installedRevision = _session.Host.ReadInstalledRevision();
				}
				report = await _session.Host.ReadLatestReport();
			}
			catch (Exception error)
			{
				log.Error($"On Error {nameof(RunSynchronization)}. Refresh failed.", error);
				failure = (failure + " " + error.Message).Trim();
			}
			popup.Finish();
			await closed;
			if (log.IsWarnEnabled)
			{
				log.Warn($"On Exit {nameof(RunSynchronization)}. ElapsedMs={elapsed.ElapsedMilliseconds}");
			}
		}
		return new SynchronizationResult
		{
			LocalName = name,
			Result = result,
			Error = failure,
			InstalledRevision = installedRevision,
			Report = report
		};
	}

	private async Task ShowLatestResult()
	{
		if (_current is not null && _latest.TryGetValue(_current.LocalDatasetKey, out SynchronizationResult? latest))
		{
			await ShowSynchronizationResult(latest, false);
		}
	}

	private async Task<ExitDecision> ShowSynchronizationResult(SynchronizationResult result, bool exiting)
	{
		UiEditorPopupSettings size = ((App)Application.Current).UiSettings.SynchronizationResultPopup;
		using EditorWindow dialog = new(
			this,
			_session!.Coordinator,
			"Synchronization.Result",
			"Synchronization result",
			new SizeInt32(size.Width, size.Height));
		TextBlock text = Ui.Text(result.Summary());
		text.IsTextSelectionEnabled = true;
		text.Margin = new Thickness(0, 0, 24, 0);
		dialog.SetFieldContent(new ScrollViewer { Content = text, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
		ExitDecision decision = exiting ? ExitDecision.Cancel : ExitDecision.Exit;
		void Finish(ExitDecision selection)
		{
			decision = selection;
			dialog.Finish(true);
		}
		dialog.Commands.Children.Add(Ui.AsyncButton(
			"Save to file",
			async () =>
			{
				FileSavePicker picker = new(dialog.AppWindow.Id)
				{
					SuggestedFileName = "Synchronization.txt",
					DefaultFileExtension = ".txt"
				};
				picker.FileTypeChoices.Add("Text", new List<string> { ".txt" });
				PickFileResult? file = await picker.PickSaveFileAsync();
				if (file is not null)
				{
					_sharedContext.FileService.WriteAllText(file.Path, text.Text);
				}
			},
			dialog.Error));
		if (exiting)
		{
			Button retry = Ui.Button(
				"Retry",
				() => Finish(ExitDecision.Retry),
				dialog.Error);
			retry.IsEnabled = _current?.OwnerKey is not null;
			dialog.Commands.Children.Add(retry);
			dialog.Commands.Children.Add(Ui.Button(
				"Exit",
				() => Finish(ExitDecision.Exit),
				dialog.Error));
		}
		dialog.RightCommands.Children.Add(Ui.Button(
			exiting ? "Cancel exit" : "Close",
			dialog.Close,
			dialog.Error));
		await dialog.Show();
		return decision;
	}
}
