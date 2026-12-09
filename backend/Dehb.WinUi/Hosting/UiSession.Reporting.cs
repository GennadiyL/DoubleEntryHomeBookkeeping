using System.Globalization;
using Business.Contracts.Services;
using Business.Contracts.Services.Reports;
using Business.Contracts.Services.Trees;
using Business.Models.Enums;
using Dehb.WinUi.Catalogs;
using Dehb.WinUi.Common;
using Dehb.WinUi.Dialogs;
using Dehb.WinUi.Reporting;
using Dehb.WinUi.UiSettingsTypes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Reporting.Contracts.Services;
using Reporting.Contracts.Services.Calculation;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Services.Preparation;
using Reporting.Contracts.Services.Reports;
using Windows.Graphics;
using Windows.System;

namespace Dehb.WinUi.Hosting;

internal sealed partial class UiSession
{
	public async Task<Guid?> EditReport(Window owner, Guid? id, Guid? parent)
	{
		ReportInfo? saved = id.HasValue ? Host.Call<IReportService, ReportInfo>(service => service.GetById(id.Value)) : null;
		DateTime now = Host.SharedContext.DateTimeService.Now;
		DateOnly first = new(now.Year, now.Month, 1);
		ReportDefinitionInfo definition = saved is null ? new()
		{
			MetadataInfo = new()
			{
				Type = ReportType.Turnover,
				Grouping = ReportGrouping.Category,
				Period = ReportPeriod.Month,
				From = first,
				To = first.AddMonths(1).AddDays(-1),
				HideEmptyPeriods = false
			},
			Category = new(),
			Correspondent = new(),
			Project = new()
		} : Host.Call<IReportHandlingService, ReportDefinitionInfo>(service => service.ConvertToDefinition(saved.Json));
		UiEditorPopupSettings size = ((App)Application.Current).UiSettings.ReportEditor;
		using EditorWindow window = new(owner, Coordinator, "Reports.ElementEditor", saved is null ? "Add report" : "Edit report", new SizeInt32(size.Width, size.Height));
		window.Fields.Spacing = 8;
		TextBox name = new()
		{
			Text = saved?.Name ?? now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
		};
		TextBox description = new()
		{
			Text = saved?.Description ?? ""
		};
		TreeInfo tree = CatalogSource.For(Host, "Reports").Read();
		ReferenceField group = new(this, window, "Reports", true, false, saved?.GroupId ?? parent ?? tree.Groups.Single(item => item.IsRoot).Id, false, true);
		CheckBox favorite = new()
		{
			Content = "Favorite",
			IsChecked = saved?.IsFavorite ?? false
		};
		ComboBox type = ReportCombo(definition.MetadataInfo.Type);
		ComboBox grouping = ReportCombo(definition.MetadataInfo.Grouping);
		ComboBox period = ReportCombo(definition.MetadataInfo.Period);
		ReportDateField from = new(definition.MetadataInfo.From, window.Error, () => Host.SharedContext.DateTimeService.Today);
		ReportDateField to = new(definition.MetadataInfo.To, window.Error, () => Host.SharedContext.DateTimeService.Today);
		CheckBox hide = new()
		{
			Content = "Hide empty periods",
			IsChecked = definition.MetadataInfo.HideEmptyPeriods == true
		};
		ReportFilterField categories = new(this, window, "Categories", definition.Category, window.Error);
		ReportFilterField correspondents = new(this, window, "Correspondents", definition.Correspondent, window.Error);
		ReportFilterField projects = new(this, window, "Projects", definition.Project, window.Error);
		foreach ((string label, FrameworkElement control) in new (string, FrameworkElement)[]
		{
			("Name", name),
			("Description", description),
			("Group", group),
			("", favorite),
			("Type", type),
			("Grouping", grouping),
			("Period", period),
			("From", from),
			("To", to),
			("", hide),
			("Categories", categories),
			("Correspondents", correspondents),
			("Projects", projects)
		})
		{
			window.Fields.Children.Add(ReportField(label, control));
		}
		ReportDefinitionInfo Current() => new()
		{
			MetadataInfo = new()
			{
				Type = (ReportType)type.SelectedItem,
				Grouping = (ReportGrouping)grouping.SelectedItem,
				Period = (ReportPeriod)period.SelectedItem,
				From = from.Value,
				To = to.Value,
				HideEmptyPeriods = hide.IsChecked == true
			},
			Category = categories.Selection,
			Correspondent = correspondents.Selection,
			Project = projects.Selection
		};
		string Snapshot() => System.Text.Json.JsonSerializer.Serialize(new
		{
			name.Text,
			Description = description.Text,
			group.Id,
			Favorite = favorite.IsChecked,
			Definition = Current()
		});
		string initial = Snapshot();
		window.IsDirty = () => Snapshot() != initial;
		Guid? result = null;
		window.SaveButton(() =>
		{
			string json = Host.Call<IReportHandlingService, string>(service => service.ConvertFromDefinition(Current(), true));
			Guid groupId = group.Id ?? throw new InvalidOperationException("Choose a group.");
			if (string.IsNullOrWhiteSpace(name.Text))
			{
				throw new InvalidOperationException("Name is required.");
			}
			ReportParam changes = new()
			{
				Name = name.Text,
				Description = description.Text,
				GroupId = groupId,
				IsFavorite = favorite.IsChecked == true,
				Json = json
			};
			if (saved is null)
			{
				result = Host.Call<IReportService, Guid>(service => service.Add(changes));
			}
			else
			{
				if (saved.GroupId != groupId)
				{
					Host.Call<IReportService>(service => service.MoveToAnotherGroup(saved.Id, groupId));
					saved.GroupId = groupId;
					result = saved.Id;
				}
				Host.Call<IReportService>(service => service.Update(saved.Id, changes));
				result = saved.Id;
			}
		});
		void Validate()
		{
			bool invalid = from.Value > to.Value;
			window.Commands.Children.OfType<Button>().First().IsEnabled = !invalid;
			window.Error.Text = invalid ? "From must not be after To." : "";
			hide.Visibility = (ReportType)type.SelectedItem == ReportType.Turnover ? Visibility.Visible : Visibility.Collapsed;
		}
		from.Changed += Validate;
		to.Changed += Validate;
		type.SelectionChanged += (_, _) => Validate();
		Validate();
		await window.Show();
		return result;
	}

	private static ComboBox ReportCombo<T>(T selected) where T : struct, Enum => new()
	{
		ItemsSource = Enum.GetValues<T>().Where(value => Convert.ToInt32(value, CultureInfo.InvariantCulture) != 0).ToArray(),
		SelectedItem = selected,
		HorizontalAlignment = HorizontalAlignment.Stretch
	};

	private static Grid ReportField(string label, FrameworkElement control)
	{
		Grid row = new()
		{
			ColumnSpacing = 8
		};
		row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
		row.ColumnDefinitions.Add(new ColumnDefinition());
		TextBlock heading = new()
		{
			Text = label,
			VerticalAlignment = VerticalAlignment.Center
		};
		Microsoft.UI.Xaml.Automation.AutomationProperties.SetLabeledBy(control, heading);
		row.Children.Add(heading);
		Grid.SetColumn(control, 1);
		row.Children.Add(control);
		return row;
	}

	public async Task RunReport(Window owner, Guid id)
	{
		ReportInfo saved = Host.Call<IReportService, ReportInfo>(service => service.GetById(id));
		ReportDefinitionInfo definition = Host.Call<IReportHandlingService, ReportDefinitionInfo>(service => service.ConvertToDefinition(saved.Json));
		UiEditorPopupSettings size = ((App)Application.Current).UiSettings.ReportRunner;
		ReportRunInput? command = null;
		using (EditorWindow runner = new(owner, Coordinator, "Reports.Runner", "Run report", new SizeInt32(size.Width, size.Height)))
		{
			((Grid)runner.Content).RowSpacing = 6;
			runner.Error.MaxLines = 2;
			runner.Error.TextTrimming = TextTrimming.CharacterEllipsis;
			runner.Error.RegisterPropertyChangedCallback(TextBlock.TextProperty, (_, _) => ToolTipService.SetToolTip(runner.Error, runner.Error.Text));
			ReportDateField from = new(definition.MetadataInfo.From, runner.Error, () => Host.SharedContext.DateTimeService.Today);
			ReportDateField to = new(definition.MetadataInfo.To, runner.Error, () => Host.SharedContext.DateTimeService.Today);
			runner.Fields.Spacing = 8;
			runner.Fields.Children.Add(ReportField("From", from));
			runner.Fields.Children.Add(ReportField("To", to));
			ReportPreparationInfo? prepared = null;
			CancellationTokenSource? preparation = null;
			bool cancelRequested = false;
			Button run = new()
			{
				Content = "Run",
				Width = 110,
				Height = ((App)Application.Current).UiSettings.Appearance.ButtonHeight
			};
			void Validate()
			{
				prepared = null;
				run.Content = "Run";
				run.IsEnabled = from.Value <= to.Value || !from.Value.HasValue || !to.Value.HasValue;
				runner.Error.Text = run.IsEnabled ? "" : "From must not be after To.";
			}
			from.Changed += Validate;
			to.Changed += Validate;
			runner.CloseRequested = () =>
			{
				if (preparation is null)
				{
					runner.Finish(false);
				}
				else
				{
					cancelRequested = true;
					preparation.Cancel();
				}
			};
			run.Click += async (_, _) =>
			{
				ReportRunInput input = new()
				{
					ReportId = id,
					From = from.Value,
					To = to.Value
				};
				from.IsEnabled = to.IsEnabled = run.IsEnabled = false;
				preparation = new CancellationTokenSource();
				try
				{
					if (prepared is null)
					{
						prepared = await Host.CallAsync<IReportHandlingService, ReportPreparationInfo>(service => service.Prepare(input, preparation.Token));
						if (cancelRequested)
						{
							return;
						}
						if (prepared.RequiresConfirmation)
						{
							runner.Error.Text = string.Join(Environment.NewLine, prepared.Warnings.Prepend($"More than 60 periods ({prepared.EstimatedPeriods})."));
							run.Content = "Run anyway";
							return;
						}
					}
					if (!cancelRequested)
					{
						command = input;
						runner.Finish(true);
					}
				}
				catch (OperationCanceledException) when (cancelRequested)
				{
				}
				catch (Exception exception)
				{
					prepared = null;
					runner.Error.Text = exception.Message;
					run.Content = "Run";
				}
				finally
				{
					preparation.Dispose();
					preparation = null;
					if (cancelRequested)
					{
						runner.Finish(false);
					}
					else
					{
						from.IsEnabled = to.IsEnabled = run.IsEnabled = true;
					}
				}
			};
			runner.RightCommands.Children.Add(Ui.DialogButton("Cancel", runner.Close, runner.Error));
			runner.RightCommands.Children.Add(run);
			runner.AddShortcut(run, VirtualKey.Enter, VirtualKeyModifiers.None, "Run / Run anyway (Enter)", () =>
			{
				new ButtonAutomationPeer(run).Invoke();
			});
			Validate();
			await runner.Show();
		}
		if (command is null)
		{
			return;
		}
		string warning = "";
		ReportCalculationInfo calculation;
		using (EditorWindow progress = new(owner, Coordinator, "Reports.Calculating", "Calculating", new SizeInt32(size.Width, size.Height)))
		{
			progress.CloseRequested = () =>
			{
			};
			progress.Fields.Children.Add(new ProgressRing
			{
				IsActive = true,
				Width = 40,
				Height = 40
			});
			progress.Fields.Children.Add(Ui.Text("Calculating…"));
			Task<bool> closed = progress.Show();
			try
			{
				if (definition.MetadataInfo.From != command.From || definition.MetadataInfo.To != command.To)
				{
					try
					{
						definition.MetadataInfo.From = command.From;
						definition.MetadataInfo.To = command.To;
						string json = await Host.CallAsync<IReportHandlingService, string>(service => service.ConvertFromDefinition(definition, false));
						await Host.CallAsync<IReportService, bool>(async service =>
						{
							await service.Update(id, new ReportParam
							{
								GroupId = saved.GroupId,
								Name = saved.Name,
								Description = saved.Description,
								IsFavorite = saved.IsFavorite,
								Json = json
							});
							return true;
						});
					}
					catch (Exception)
					{
						warning = "Report dates could not be saved";
					}
				}
				calculation = await Host.CallAsync<IReportHandlingService, ReportCalculationInfo>(service => service.Calculate(command));
			}
			catch (Exception exception)
			{
				throw new InvalidOperationException(string.Join(Environment.NewLine, new[] { warning, exception.Message }.Where(text => text.Length != 0)), exception);
			}
			finally
			{
				progress.Finish(false);
				await closed;
			}
		}
		await ReportResultView.Show(this, owner, calculation, warning);
	}
}
