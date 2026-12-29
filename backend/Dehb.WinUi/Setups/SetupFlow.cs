using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Business.Models.Exceptions;
using Dehb.WinUi.Common;
using Dehb.WinUi.Dialogs;
using Dehb.WinUi.Hosting;
using Dehb.WinUi.UiSettingsTypes;
using Dehb.WinUi.WindowManagement;
using Exchange.Models.Setups;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.Setups;
using Windows.Graphics;

namespace Dehb.WinUi.Setups;

/// <summary>
/// Routes one Windows launch through local inspection and manual Setup.
/// The session retains one registration identity while the user changes selections.
/// Master selection and creation each use a fresh modal window.
/// The progress window stays open until the service finishes handling cancellation.
/// Startup is checked again after failures, including failed acknowledgement.
/// An installed Local remains usable if acknowledgement fails.
/// No UI scope is reused by the normal workspace.
/// </summary>
internal sealed class SetupFlow
{
	private readonly Window _owner;
	private readonly BusinessHost _host;
	private readonly UiSettings _settings;
	private readonly string _localKey = Guid.NewGuid().ToString("D");
	private readonly PopupCoordinator _windows = new();

	public SetupFlow(
		Window owner,
		BusinessHost host,
		UiSettings settings)
	{
		_owner = owner;
		_host = host;
		_settings = settings;
	}

	public Window Active => _windows.Top(_owner);
	public string? PostInstallError { get; private set; }

	public async Task<bool> Run()
	{
		await using AsyncServiceScope scope = _host.CreateScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string? failure = null;
		while (true)
		{
			StartupState state;
			try
			{
				state = await Task.Run(() => setup.GetStartupState());
			}
			catch (IncompatibleSchemaException exception)
			{
				await Error(exception.Message + " Update the application to continue.", false);
				return false;
			}
			catch (Exception exception)
			{
				if (!await Error(exception.Message, true)) { return false; }
				continue;
			}
			if (state == StartupState.LocalAvailable)
			{
				PostInstallError = failure;
				return true;
			}

			IReadOnlyList<MasterInfo> masters;
			try
			{
				masters = await Task.Run(() => setup.GetMasters());
			}
			catch (Exception exception)
			{
				if (!await Error(exception.Message, true)) { return false; }
				continue;
			}
			string? selected = await SelectMaster(masters, state, failure);
			if (selected is null) { return false; }
			failure = null;
			try
			{
				CreateLocalParam? input = null;
				if (selected == string.Empty)
				{
					ICurrencyCatalogService catalog = scope.ServiceProvider.GetRequiredService<ICurrencyCatalogService>();
					input = await CreateSettings(await catalog.GetAll());
					if (input is null) { continue; }
				}
				await Execute(setup, selected, input);
				return true;
			}
			catch (OperationCanceledException) { }
			catch (IncompatibleSchemaException exception)
			{
				failure = exception.Message + " Please update the application.";
			}
			catch (Exception exception)
			{
				failure = exception.Message;
			}
		}
	}

	private EditorWindow Popup(string title, UiEditorPopupSettings size) =>
		new(_owner, _windows, "Setup", title, new SizeInt32(size.Width, size.Height));

	private async Task<bool> Error(string message, bool retry)
	{
		using EditorWindow dialog = Popup("Setup", _settings.SetupMasterList);
		dialog.SetFieldContent(new ScrollViewer { Content = Ui.Text(message) });
		if (retry)
		{
			dialog.Commands.Children.Add(Ui.DialogButton("Retry", () => dialog.Finish(true), dialog.Error));
		}
		dialog.RightCommands.Children.Add(Ui.DialogButton("Exit", () => dialog.Finish(false), dialog.Error));
		return await dialog.Show();
	}

	private async Task<string?> SelectMaster(IReadOnlyList<MasterInfo> masters, StartupState state, string? failure)
	{
		using EditorWindow dialog = Popup("Select a Master", _settings.SetupMasterList);
		Grid content = new() { RowSpacing = 10 };
		content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		content.RowDefinitions.Add(new RowDefinition());
		content.Children.Add(Ui.Text(state == StartupState.LocalCorrupted
			? "The Local database is corrupted and cannot be opened. Select a Master or create a new one."
			: masters.Count == 0 ? "No Masters are available. Create a new Master to begin." : "Select a Master or create a new one."));
		ListView list = new() { ItemsSource = masters.Select(master => master.Id).ToArray(), SelectionMode = ListViewSelectionMode.Single };
		Grid.SetRow(list, 1);
		content.Children.Add(list);
		dialog.SetFieldContent(content);
		dialog.Error.Text = failure ?? "";
		dialog.Error.MaxHeight = 85;
		string selection = string.Empty;
		Button connect = Ui.DialogButton("Connect", () =>
		{
			if (list.SelectedIndex < 0) { return; }
			selection = masters[list.SelectedIndex].Id;
			dialog.Finish(true);
		}, dialog.Error);
		connect.IsEnabled = false;
		list.SelectionChanged += (_, _) => connect.IsEnabled = list.SelectedIndex >= 0;
		dialog.Commands.Children.Add(Ui.DialogButton("Create", () => dialog.Finish(true), dialog.Error));
		dialog.Commands.Children.Add(connect);
		dialog.RightCommands.Children.Add(Ui.DialogButton("Exit", () => dialog.Finish(false), dialog.Error));
		return await dialog.Show() ? selection : null;
	}

	private async Task<CreateLocalParam?> CreateSettings(IReadOnlyList<CurrencyProfile> profiles)
	{
		using EditorWindow dialog = Popup("Create Master", _settings.SetupMasterCreate);
		ComboBox currency = new()
		{
			ItemsSource = profiles.OrderBy(item => item.Code).ToList(),
			DisplayMemberPath = nameof(CurrencyProfile.Code), PlaceholderText = "Choose currency",
			HorizontalAlignment = HorizontalAlignment.Stretch, SelectedIndex = -1
		};
		ComboBox amount = Precision(2);
		ComboBox rate = Precision(4);
		dialog.Fields.Children.Add(Ui.EditorField("Base currency", currency));
		Grid precision = new() { ColumnSpacing = 16 };
		precision.ColumnDefinitions.Add(new ColumnDefinition());
		precision.ColumnDefinitions.Add(new ColumnDefinition());
		precision.Children.Add(Ui.EditorField("Amount precision", amount));
		StackPanel rates = Ui.EditorField("Rate precision", rate);
		Grid.SetColumn(rates, 1);
		precision.Children.Add(rates);
		dialog.Fields.Children.Add(precision);
		Button create = Ui.DialogButton("Create", () => dialog.Finish(true), dialog.Error);
		create.IsEnabled = false;
		currency.SelectionChanged += (_, _) => create.IsEnabled = currency.SelectedItem is CurrencyProfile;
		dialog.Commands.Children.Add(create);
		dialog.RightCommands.Children.Add(Ui.DialogButton("Back", () => dialog.Finish(false), dialog.Error));
		if (!await dialog.Show()) { return null; }
		return new CreateLocalParam
		{
			LocalDatasetKey = _localKey, BaseCurrencyId = ((CurrencyProfile)currency.SelectedItem).Id,
			AmountPrecision = amount.SelectedIndex, RatePrecision = rate.SelectedIndex
		};
	}

	private static ComboBox Precision(int value) => new()
	{
		ItemsSource = new[] { 0, 1, 2, 3, 4 }, SelectedIndex = value, HorizontalAlignment = HorizontalAlignment.Stretch
	};

	private async Task Execute(ILocalSetupService service, string masterId, CreateLocalParam? input)
	{
		using EditorWindow dialog = Popup("Setup", _settings.SynchronizationProgressPopup);
		using CancellationTokenSource cancellation = new();
		TextBlock label = Ui.Text("Starting setup…");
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
				_ => "Starting setup…"
			};
		});
		Task<bool> closed = dialog.Show();
		try
		{
			await Task.Run(() => input is null
				? service.Connect(masterId, _localKey, progress, cancellation.Token)
				: service.Create(input, progress, cancellation.Token));
		}
		finally
		{
			finished = true;
			dialog.Finish(true);
			await closed;
		}
	}
}
