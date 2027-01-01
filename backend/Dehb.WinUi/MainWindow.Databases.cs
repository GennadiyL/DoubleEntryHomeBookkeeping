using System.Diagnostics;
using Business.Models.Enums;
using Dehb.WinUi.Common;
using Dehb.WinUi.Setups;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Security.Contracts.Authentication;
using Shared.Contracts;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.LocalSetups;

namespace Dehb.WinUi;

public sealed partial class MainWindow
{
	private async Task OpenStartupLocal()
	{
		ILogService log = _sharedContext.LogService;
		Stopwatch elapsed = Stopwatch.StartNew();
		log.Warn($"On Enter {nameof(OpenStartupLocal)}.");
		_busy = true;
		try
		{
			LocalInfo? local = await _session!.Host.CallAsync<ILocalSetupService, LocalInfo?>(s => s.GetCurrentLocal());
			if (local is not null)
			{
				await OpenLocal(local.LocalDatasetKey);
			}
		}
		catch (Exception error) when (LocalAvailability.IsAccessFailure(error))
		{
			log.Error($"On Error {nameof(OpenStartupLocal)}.", error);
			_error.Text = "The last Local could not be opened. Check its file access or open another Local.";
		}
		catch (Exception error)
		{
			log.Error($"On Error {nameof(OpenStartupLocal)}.", error);
			_error.Text = error.Message;
		}
		finally
		{
			_busy = false;
			if (log.IsWarnEnabled)
			{
				log.Warn($"On Exit {nameof(OpenStartupLocal)}. ElapsedMs={elapsed.ElapsedMilliseconds}");
			}
		}
		if (ShouldSynchronize(SyncTrigger.OnStart))
		{
			await Synchronize(SyncTrigger.OnStart);
		}
		if (_current is null)
		{
			await ShowDatabases();
			return;
		}
		Show("Ledger");
	}

	private async Task OpenLocal(string key)
	{
		string? previous = _current?.LocalDatasetKey;
		await _session!.Host.CallAsync<ILocalSetupService>(s => s.OpenLocal(key));
		try
		{
			await RefreshLocal(key);
		}
		catch
		{
			if (previous is not null)
			{
				await _session.Host.CallAsync<ILocalSetupService>(s => s.OpenLocal(previous));
				await RefreshLocal(previous);
			}
			throw;
		}
	}

	private async Task RefreshLocal(string? expectedKey = null, bool forceReload = false)
	{
		LocalInfo? local = await _session!.Host.CallAsync<ILocalSetupService, LocalInfo?>(s => s.GetCurrentLocal());
		if (expectedKey is not null && local?.LocalDatasetKey != expectedKey)
		{
			throw new InvalidDataException("The selected Local is unavailable.");
		}
		if (!forceReload && _current == local)
		{
			return;
		}
		if (local is not null)
		{
			_session.ReloadSettings();
		}
		if (_current is not null && local?.LocalDatasetKey == _current.LocalDatasetKey && local.MasterDatasetKey != _current.MasterDatasetKey)
		{
			_latest.Remove(_current.LocalDatasetKey);
		}
		_current = local;
		Title = local is null ? "Double Entry Home Bookkeeping" : $"Double Entry Home Bookkeeping — {local.DisplayName}";
		_screens.Clear();
		_screen.Content = null;
		UpdateNavigation();
	}

	private void UpdateNavigation()
	{
		foreach (string name in _navigation.Keys)
		{
			if (name is not ("Databases" or "Settings" or "Help" or "Exit"))
			{
				_navigation[name].Button.IsEnabled = _current is not null;
			}
		}
	}

	private async Task RunDatabaseCommand(string command, Func<Task<string?>> action)
	{
		if (_busy || !ReferenceEquals(_session!.Coordinator.Top(this), this))
		{
			return;
		}
		ILogService log = _sharedContext.LogService;
		Stopwatch elapsed = Stopwatch.StartNew();
		if (log.IsWarnEnabled)
		{
			log.Warn($"On Enter {nameof(RunDatabaseCommand)}. Command={command}.");
		}
		_busy = true;
		_screen.IsEnabled = false;
		bool opened = false;
		try
		{
			if (await action() is string key)
			{
				await OpenLocal(key);
				opened = _current is not null;
			}
		}
		catch (OperationCanceledException error)
		{
			if (log.IsErrorEnabled)
			{
				log.Error($"On Error {nameof(RunDatabaseCommand)}. Command={command}. Cancelled.", error);
			}
			_error.Text = "Cancelled.";
		}
		catch (Exception error) when (LocalAvailability.IsAccessFailure(error))
		{
			if (log.IsErrorEnabled)
			{
				log.Error($"On Error {nameof(RunDatabaseCommand)}. Command={command}.", error);
			}
			_error.Text = "The operation could not finish. Check file access and try again.";
		}
		catch (Exception error)
		{
			if (log.IsErrorEnabled)
			{
				log.Error($"On Error {nameof(RunDatabaseCommand)}. Command={command}.", error);
			}
			_error.Text = error.Message;
		}
		finally
		{
			if (!opened)
			{
				try
				{
					await RefreshLocal();
				}
				catch (Exception error)
				{
					if (log.IsErrorEnabled)
					{
						log.Error($"On Error {nameof(RunDatabaseCommand)}. Command={command}. Refresh failed.", error);
					}
					_current = null;
					_error.Text = LocalAvailability.IsAccessFailure(error)
						? "The current Local could not be opened. Check its file access or open another Local."
						: error.Message;
				}
			}
			_screen.IsEnabled = true;
			_busy = false;
			if (log.IsWarnEnabled)
			{
				log.Warn($"On Exit {nameof(RunDatabaseCommand)}. Command={command}. ElapsedMs={elapsed.ElapsedMilliseconds}");
			}
		}
		if (opened)
		{
			Show("Ledger");
			return;
		}
		await ShowDatabases();
	}

	private Task RunDatabaseCommand(string command, Func<Task> action) => RunDatabaseCommand(command, async () =>
	{
		await action();
		return null;
	});

	private async Task ShowDatabases()
	{
		if (_busy || _session is null || !ReferenceEquals(_session.Coordinator.Top(this), this))
		{
			return;
		}
		ILogService log = _sharedContext.LogService;
		Stopwatch elapsed = Stopwatch.StartNew();
		log.Warn($"On Enter {nameof(ShowDatabases)}.");
		_busy = true;
		_screen.IsEnabled = false;
		UpdateNavigation();
		IReadOnlyList<AuthenticationAccountInfo> accounts = [];
		try
		{
			await _setup.ReadLocals(_current);
			if (_setup.Availability.Locals.Any(row => row.OwnerKey is not null))
			{
				accounts = await _session.Host.CallAsync<IAuthenticationAdapter, IReadOnlyList<AuthenticationAccountInfo>>(s => s.GetAccounts());
			}
		}
		catch (Exception error)
		{
			log.Error($"On Error {nameof(ShowDatabases)}.", error);
			_error.Text = error.Message;
		}
		finally
		{
			_screen.IsEnabled = true;
			_busy = false;
			if (log.IsWarnEnabled)
			{
				log.Warn($"On Exit {nameof(ShowDatabases)}. ElapsedMs={elapsed.ElapsedMilliseconds}");
			}
		}
		_screens["Databases"] = CreateDatabasesView(_setup.Availability, accounts);
		Show("Databases");
	}

	private ScrollViewer CreateDatabasesView(LocalAvailability availability, IReadOnlyList<AuthenticationAccountInfo> accounts)
	{
		string Account(LocalInfo row) => row.AccountLabel ??
			accounts.FirstOrDefault(account => account.OwnerKey == row.OwnerKey)?.Username ?? row.OwnerKey ?? "Standalone";

		StackPanel panel = new() { Spacing = 14 };
		panel.Children.Add(Heading("Databases"));
		if (availability.Warning() is string warning)
		{
			StackPanel details = new() { Spacing = 8 };
			if (availability.Restriction is string restriction)
			{
				details.Children.Add(Ui.Text(restriction));
			}
			TextBlock files = Ui.Text(warning);
			files.IsTextSelectionEnabled = true;
			details.Children.Add(files);
			details.Children.Add(Ui.AsyncButton("Retry", ShowDatabases, _error));
			panel.Children.Add(new InfoBar
			{
				Title = "Local databases unavailable",
				Severity = InfoBarSeverity.Warning,
				IsClosable = false,
				IsOpen = true,
				Content = details
			});
		}
		LocalInfo? current = availability.Locals.FirstOrDefault(row => row.LocalDatasetKey == _current?.LocalDatasetKey);
		if (current is LocalInfo local)
		{
			panel.Children.Add(Ui.Text($"Current Local   {local.DisplayName}     ·     {Account(local)}"));
			if (local.OwnerKey is string owner)
			{
				panel.Children.Add(Ui.Text($"Master   {local.MasterDatasetKey}     ·     Installed revision   {_session!.Host.ReadInstalledRevision()}"));
				Button latest = Ui.AsyncButton(
					"Latest result",
					ShowLatestResult,
					_error);
				latest.IsEnabled = _latest.ContainsKey(local.LocalDatasetKey);
				panel.Children.Add(Ui.Row(
					Ui.AsyncButton("Sync now", SyncNow, _error),
					latest,
					Ui.AsyncButton(
						"Sign in",
						() => RunDatabaseCommand(nameof(SetupFlow.SignIn), () => _setup.SignIn(owner)),
						_error),
					Ui.AsyncButton(
						"Disconnect",
						() => RunDatabaseCommand(nameof(SetupFlow.Disconnect), () => _setup.Disconnect(local)),
						_error)));
			}
			else
			{
				panel.Children.Add(Ui.AsyncButton(
					"Enable synchronization",
					() => RunDatabaseCommand(nameof(SetupFlow.Enable), () => _setup.Enable(local)),
					_error));
			}
		}
		panel.Children.Add(Heading(current is null ? "Open a Local" : "Other Locals"));
		ListView list = new() { SelectionMode = ListViewSelectionMode.Single, MaxHeight = Ui.RowHeight * 10 };
		Ui.StretchRows(list);
		foreach (LocalInfo row in availability.Locals.Where(row => row.LocalDatasetKey != current?.LocalDatasetKey))
		{
			Grid item = LocalRow(row.DisplayName, Account(row));
			item.Tag = row.LocalDatasetKey;
			list.Items.Add(item);
		}
		if (list.Items.Count > 0)
		{
			panel.Children.Add(LocalRow("Local name", "Account"));
			panel.Children.Add(list);
		}
		else if (availability.CanVerifyLinksAndNames)
		{
			panel.Children.Add(Ui.Text(current is null
				? "Create a Local offline or select a Master to attach."
				: "No other Locals are available."));
		}
		Button open = Ui.AsyncButton(
			"Open",
			() => RunDatabaseCommand(nameof(OpenLocal), () => Task.FromResult(((Grid)list.SelectedItem).Tag as string)),
			_error);
		open.IsEnabled = false;
		list.SelectionChanged += (_, _) => open.IsEnabled = list.SelectedIndex >= 0;
		Button create = Ui.AsyncButton(
			"Create Local",
			() => RunDatabaseCommand(nameof(SetupFlow.CreateLocal), _setup.CreateLocal),
			_error);
		Button browse = Ui.AsyncButton(
			"Browse Masters",
			() => RunDatabaseCommand(nameof(SetupFlow.BrowseMasters), _setup.BrowseMasters),
			_error);
		create.IsEnabled = browse.IsEnabled = availability.CanVerifyLinksAndNames;
		panel.Children.Add(Ui.Row(open, create, browse));
		return new ScrollViewer { Content = panel, IsTabStop = false };
	}

	private static TextBlock Heading(string title) => new() { Text = title, FontWeight = FontWeights.SemiBold };

	private static Grid LocalRow(string name, string account)
	{
		Grid row = new() { ColumnSpacing = 16 };
		foreach (string value in new[] { name, account })
		{
			TextBlock text = new() { Text = value, TextTrimming = TextTrimming.CharacterEllipsis };
			ToolTipService.SetToolTip(text, value);
			Grid.SetColumn(text, row.ColumnDefinitions.Count);
			row.ColumnDefinitions.Add(new ColumnDefinition());
			row.Children.Add(text);
		}
		return row;
	}
}
