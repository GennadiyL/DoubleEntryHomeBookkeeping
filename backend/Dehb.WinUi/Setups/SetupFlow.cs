using System.Diagnostics;
using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Dehb.WinUi.Common;
using Dehb.WinUi.Dialogs;
using Dehb.WinUi.Hosting;
using Dehb.WinUi.UiSettingsTypes;
using Exchange.Models.Setups;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Security.Contracts.Authentication;
using Shared.Contracts;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.LocalSetups;
using Windows.Graphics;

namespace Dehb.WinUi.Setups;

/// <summary>
/// Hosts the Databases dialogs for startup and the open workspace.
/// Local creation uses the bundled currency catalog and needs no account.
/// A Master command starts with an explicit choice of account.
/// A linked Local can only request sign-in for its original Owner.
/// The Master list uses the matches returned by the setup service.
/// Attach and Enable show the registration notice before starting work.
/// The setup service owns registration, installation and recovery.
/// </summary>
internal sealed class SetupFlow
{
	private const string Notice = "More than 90 days without synchronization ends the registration. " +
		"Your Local data and unsent edits will stay on this device.";
	private readonly Window _owner;
	private readonly UiSession _session;
	private readonly UiSettings _settings;
	private BusinessHost Host => _session.Host;
	public LocalAvailability Availability { get; } = new();

	public SetupFlow(
		Window owner,
		UiSession session,
		UiSettings settings)
	{
		_owner = owner;
		_session = session;
		_settings = settings;
	}

	private EditorWindow Popup(string title, UiEditorPopupSettings size) => new(
		_owner,
		_session.Coordinator,
		"Databases." + title,
		title,
		new SizeInt32(size.Width, size.Height));

	public async Task ReadLocals(LocalInfo? current = null)
	{
		ILogService log = Host.SharedContext.LogService;
		Stopwatch elapsed = Stopwatch.StartNew();
		log.Warn($"On Enter {nameof(ReadLocals)}.");
		try
		{
			LocalDiscoveryInfo discovery = await Host.CallAsync<ILocalSetupService, LocalDiscoveryInfo>(s => s.GetLocals());
			Availability.Update(discovery, current);
		}
		catch (Exception error)
		{
			log.Error($"On Error {nameof(ReadLocals)}.", error);
			Availability.Update(null, current);
		}
		finally
		{
			if (log.IsWarnEnabled)
			{
				log.Warn($"On Exit {nameof(ReadLocals)}. ElapsedMs={elapsed.ElapsedMilliseconds}");
			}
		}
	}

	public async Task<string?> CreateLocal()
	{
		IReadOnlyList<CurrencyProfile> profiles = await Host.CallAsync<ICurrencyCatalogService, IReadOnlyList<CurrencyProfile>>(s => s.GetAll());
		using EditorWindow dialog = Popup("Create Local", _settings.SetupMasterCreate);
		TextBox name = new() { Header = "Local name" };
		ComboBox currency = new()
		{
			Header = "Base currency",
			ItemsSource = profiles.OrderBy(item => item.Code).ToList(),
			DisplayMemberPath = nameof(CurrencyProfile.Code),
			PlaceholderText = "Choose currency",
			HorizontalAlignment = HorizontalAlignment.Stretch,
			SelectedIndex = -1
		};
		ComboBox amount = Precision("Amount precision", 2);
		ComboBox rate = Precision("Rate precision", 4);
		Grid form = new() { ColumnSpacing = 16, RowSpacing = 10 };
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.ColumnDefinitions.Add(new ColumnDefinition());
		form.ColumnDefinitions.Add(new ColumnDefinition());
		Grid.SetColumn(currency, 1);
		Grid.SetRow(amount, 1);
		Grid.SetRow(rate, 1);
		Grid.SetColumn(rate, 1);
		form.Children.Add(name);
		form.Children.Add(currency);
		form.Children.Add(amount);
		form.Children.Add(rate);
		dialog.SetFieldContent(form);
		string? key = null;
		Button cancel = Ui.Button(
			"Cancel",
			dialog.Close,
			dialog.Error);
		Button create = new() { Content = "Create" };
		create.Click += async (_, _) =>
		{
			dialog.Error.Text = "";
			CreateLocalParam input = new()
			{
				DisplayName = name.Text,
				BaseCurrencyId = ((CurrencyProfile)currency.SelectedItem).Id,
				AmountPrecision = amount.SelectedIndex,
				RatePrecision = rate.SelectedIndex
			};
			dialog.CloseRequested = () => { };
			name.IsEnabled = currency.IsEnabled = amount.IsEnabled = rate.IsEnabled = cancel.IsEnabled = false;
			create.IsEnabled = false;
			ILogService log = Host.SharedContext.LogService;
			Stopwatch elapsed = Stopwatch.StartNew();
			log.Warn($"On Enter {nameof(CreateLocal)}.");
			try
			{
				key = await Host.CallAsync<ILocalSetupService, string>(s => s.CreateLocal(input));
			}
			catch (Exception error) when (LocalAvailability.IsAccessFailure(error))
			{
				log.Error($"On Error {nameof(CreateLocal)}.", error);
				await ReadLocals();
				dialog.Error.Text = Availability.CreateError();
				return;
			}
			catch (Exception error)
			{
				log.Error($"On Error {nameof(CreateLocal)}.", error);
				dialog.Error.Text = error.Message;
				return;
			}
			finally
			{
				dialog.CloseRequested = null;
				name.IsEnabled = currency.IsEnabled = amount.IsEnabled = rate.IsEnabled = cancel.IsEnabled = true;
				create.IsEnabled = true;
				if (log.IsWarnEnabled)
				{
					log.Warn($"On Exit {nameof(CreateLocal)}. ElapsedMs={elapsed.ElapsedMilliseconds}");
				}
			}
			dialog.Finish(true);
		};
		void Validate() => create.IsEnabled = !string.IsNullOrWhiteSpace(name.Text) && currency.SelectedItem is CurrencyProfile;
		name.TextChanged += (_, _) => Validate();
		currency.SelectionChanged += (_, _) => Validate();
		Validate();
		dialog.Commands.Children.Add(create);
		dialog.RightCommands.Children.Add(cancel);
		return await dialog.Show() ? key : null;
	}

	private static ComboBox Precision(string label, int value) => new()
	{
		Header = label,
		ItemsSource = new[] { 0, 1, 2, 3, 4 },
		SelectedIndex = value,
		HorizontalAlignment = HorizontalAlignment.Stretch
	};

	public Task<AuthenticationAccountInfo> SignIn(string? expectedOwnerKey) => Execute(
		"Signing in…",
		(_, token) => Host.CallAsync<IAuthenticationAdapter, AuthenticationAccountInfo>(s => s.SignIn(expectedOwnerKey, token)));

	private async Task<AuthenticationAccountInfo?> SelectAccount()
	{
		IReadOnlyList<AuthenticationAccountInfo> accounts = await Host.CallAsync<IAuthenticationAdapter, IReadOnlyList<AuthenticationAccountInfo>>(s => s.GetAccounts());
		using EditorWindow dialog = Popup("Choose an account", _settings.SetupMasterList);
		ListView list = new() { SelectionMode = ListViewSelectionMode.Single };
		Ui.StretchRows(list);
		foreach (AuthenticationAccountInfo account in accounts)
		{
			list.Items.Add(account.Username is null ? account.OwnerKey : $"{account.Username}   {account.OwnerKey}");
		}
		dialog.SetFieldContent(accounts.Count == 0 ? Ui.Text("Sign in to access your Masters.") : list);
		bool signIn = false;
		if (accounts.Count > 0)
		{
			Button select = Ui.Button(
				"Continue",
				() => dialog.Finish(true),
				dialog.Error);
			select.IsEnabled = false;
			list.SelectionChanged += (_, _) => select.IsEnabled = list.SelectedIndex >= 0;
			dialog.Commands.Children.Add(select);
		}
		dialog.Commands.Children.Add(Ui.Button(
			accounts.Count == 0 ? "Sign in" : "Sign in with another account",
			() =>
			{
				signIn = true;
				dialog.Finish(true);
			},
			dialog.Error));
		AddCancel(dialog);
		if (!await dialog.Show())
		{
			return null;
		}
		return signIn ? await SignIn(null) : accounts[list.SelectedIndex];
	}

	private static void AddCancel(EditorWindow dialog)
	{
		dialog.RightCommands.Children.Add(Ui.Button(
			"Cancel",
			dialog.Close,
			dialog.Error));
	}

	public async Task Enable(LocalInfo local)
	{
		AuthenticationAccountInfo? account = await SelectAccount();
		if (account is null || !await Ui.Confirm(_owner,
			$"Create a Master for {local.DisplayName} under {account.Username ?? account.OwnerKey}?\n\n{Notice}"))
		{
			return;
		}
		await Execute("Creating Master…", async (progress, token) =>
		{
			await Host.CallAsync<ILocalSetupService>(s => s.CreateMaster(
				local.LocalDatasetKey,
				account.OwnerKey,
				progress,
				token));
			return true;
		});
	}

	public async Task Disconnect(LocalInfo local)
	{
		if (await Ui.Confirm(_owner,
			$"Disconnect {local.DisplayName}? Unsent edits stay in this Local. Disconnect will not send them to Master."))
		{
			await Host.CallAsync<ILocalSetupService>(s => s.DisconnectLocal(local.LocalDatasetKey));
		}
	}

	public async Task<string?> BrowseMasters()
	{
		AuthenticationAccountInfo? account = await SelectAccount();
		if (account is null)
		{
			return null;
		}
		IReadOnlyList<MasterInfo> masters = await Execute("Loading Masters…", (_, token) =>
			Host.CallAsync<ILocalSetupService, IReadOnlyList<MasterInfo>>(s => s.GetMasters(account.OwnerKey, token)));
		using EditorWindow dialog = Popup("Masters for " + (account.Username ?? account.OwnerKey), _settings.SetupMasterList);
		ListView list = new() { SelectionMode = ListViewSelectionMode.Single };
		Ui.StretchRows(list);
		foreach (MasterInfo row in masters)
		{
			string label = $"{row.Master.State}   {row.Master.MasterDatasetKey}   {row.MatchingLocal?.DisplayName ?? "Not linked"}";
			TextBlock item = Ui.Text(label);
			item.TextWrapping = TextWrapping.NoWrap;
			item.TextTrimming = TextTrimming.CharacterEllipsis;
			ToolTipService.SetToolTip(item, label);
			list.Items.Add(item);
		}
		dialog.SetFieldContent(masters.Count == 0 ? Ui.Text("No Masters for this account.") : list);
		bool deleting = false;
		Button open = Ui.Button(
			"Attach",
			() => dialog.Finish(true),
			dialog.Error);
		Button delete = Ui.Button(
			"Delete Master",
			() =>
			{
				deleting = true;
				dialog.Finish(true);
			},
			dialog.Error);
		open.IsEnabled = delete.IsEnabled = false;
		open.MaxWidth = _settings.SetupMasterList.Width / 2;
		list.SelectionChanged += (_, _) =>
		{
			MasterInfo? selected = list.SelectedIndex >= 0 ? masters[list.SelectedIndex] : null;
			delete.IsEnabled = selected is not null;
			open.Content = selected?.MatchingLocal is LocalInfo match ? "Open " + match.DisplayName : "Attach";
			ToolTipService.SetToolTip(open, open.Content);
			open.IsEnabled = selected?.MatchingLocal is not null || selected?.Master.State == MasterPublicState.Active;
		};
		dialog.Commands.Children.Add(open);
		dialog.Commands.Children.Add(delete);
		AddCancel(dialog);
		if (!await dialog.Show())
		{
			return null;
		}
		MasterInfo master = masters[list.SelectedIndex];
		if (deleting)
		{
			await DeleteMaster(account, master.Master.MasterDatasetKey);
			return null;
		}
		return master.MatchingLocal?.LocalDatasetKey ?? await Attach(account.OwnerKey, master.Master.MasterDatasetKey);
	}

	private async Task DeleteMaster(AuthenticationAccountInfo account, string masterKey)
	{
		if (!await Ui.Confirm(_owner,
			$"Delete Master {masterKey} for {account.Username ?? account.OwnerKey}? " +
			"All linked Locals will lose access. Their data and unsent edits stay on their devices."))
		{
			return;
		}
		await Execute("Deleting Master…", async (_, token) =>
		{
			await Host.CallAsync<ILocalSetupService>(s => s.DeleteMaster(
				account.OwnerKey,
				masterKey,
				token));
			return true;
		});
	}

	private async Task<string?> Attach(string ownerKey, string masterKey)
	{
		using EditorWindow dialog = Popup("Attach Master", _settings.SetupMasterCreate);
		TextBox name = new() { Header = "Local name" };
		dialog.Fields.Children.Add(name);
		dialog.Fields.Children.Add(Ui.Text(Notice));
		Button attach = Ui.Button(
			"Attach",
			() => dialog.Finish(true),
			dialog.Error);
		attach.IsEnabled = false;
		name.TextChanged += (_, _) => attach.IsEnabled = !string.IsNullOrWhiteSpace(name.Text);
		dialog.Commands.Children.Add(attach);
		AddCancel(dialog);
		if (!await dialog.Show())
		{
			return null;
		}
		string localName = name.Text;
		return await Execute("Attaching Master…", (progress, token) =>
			Host.CallAsync<ILocalSetupService, string>(s => s.ConnectLocal(
				ownerKey,
				masterKey,
				localName,
				progress,
				token)));
	}

	private async Task<T> Execute<T>(string message, Func<IProgress<SetupStage>, CancellationToken, Task<T>> operation)
	{
		using EditorWindow dialog = Popup("Setup", _settings.SynchronizationProgressPopup);
		using CancellationTokenSource cancellation = new();
		TextBlock label = Ui.Text(message);
		dialog.Fields.Children.Add(label);
		dialog.Fields.Children.Add(new ProgressBar { IsIndeterminate = true });
		Button cancel = Ui.DialogButton("Cancel", cancellation.Cancel, dialog.Error);
		dialog.Commands.Children.Add(cancel);
		dialog.CloseRequested = () => { if (cancel.IsEnabled) { cancellation.Cancel(); } };
		using CancellationTokenRegistration registration = cancellation.Token.Register(() =>
		{
			if (!cancel.IsEnabled) { return; }
			cancel.IsEnabled = false;
			label.Text = "Cancelling…";
		});
		bool finished = false;
		IProgress<SetupStage> progress = new Progress<SetupStage>(stage =>
		{
			if (finished || cancellation.IsCancellationRequested) { return; }
			if (stage is SetupStage.InstallingLocal or SetupStage.Acknowledging) { cancel.IsEnabled = false; }
			label.Text = stage switch
			{
				SetupStage.CreatingMaster => "Creating Master…",
				SetupStage.RegisteringLocal => "Registering this installation…",
				SetupStage.Downloading => "Downloading database…",
				SetupStage.PreparingLocal => "Preparing Local database…",
				SetupStage.InstallingLocal => "Installing Local database…",
				SetupStage.Acknowledging => "Confirming installation…",
				_ => message
			};
		});
		Task<bool> closed = dialog.Show();
		try
		{
			return await operation(progress, cancellation.Token);
		}
		finally
		{
			finished = true;
			dialog.Finish(true);
			await closed;
		}
	}
}
