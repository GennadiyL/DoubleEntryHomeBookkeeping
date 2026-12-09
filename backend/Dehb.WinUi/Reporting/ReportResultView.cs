using System.Globalization;
using Business.Models.Enums;
using Dehb.WinUi.Common;
using Dehb.WinUi.Dialogs;
using Dehb.WinUi.Hosting;
using Dehb.WinUi.UiSettingsTypes;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.Windows.Storage.Pickers;
using Reporting.Contracts.Services;
using Reporting.Contracts.Services.Calculation;
using Reporting.Contracts.Services.Definition;
using Windows.Foundation;
using Windows.Graphics;

namespace Dehb.WinUi.Reporting;

/// <summary>
/// Displays a captured calculation in a resizable modal result window.
/// Fixed headers follow horizontal content scrolling without frozen columns.
/// Metadata and variable-height tables use section-level virtualization.
/// Footer messages never change the configured region heights.
/// All numeric values use the captured precision without recalculation.
/// Export uses the same result and exclusively creates a permanent CSV file.
/// Existing files receive a collision suffix and partial failures remain on disk.
/// Every opening uses the configured geometry without saving manual resizing.
/// </summary>
internal sealed class ReportResultView
{
	private readonly ReportCalculationInfo _result;
	private readonly UiReportResultSettings _settings;
	private readonly bool _range;
	private readonly double _tableWidth;
	private readonly Brush _border;
	private readonly double _extent;

	private ReportResultView(ReportCalculationInfo result)
	{
		_result = result;
		_settings = ((App)Application.Current).UiSettings.ReportResult;
		_range = result.MetadataInfo.Type == ReportType.Turnover && result.MetadataInfo.Period != ReportPeriod.Day;
		_tableWidth = (_range ? 2 : 1) * _settings.Columns["date"] + (result.Currencies.Count + 1) * _settings.Columns["amount"];
		_border = new SolidColorBrush(Ui.ParseColor(_settings.BorderColor));
		_extent = _tableWidth;
		foreach (string title in result.Tables.Select(table => table.Label).Append("Rates"))
		{
			TextBlock text = Text(title, true, false);
			text.Measure(new Size(double.PositiveInfinity, _settings.RowHeight));
			_extent = Math.Max(_extent, text.DesiredSize.Width + 12);
		}
	}

	public static Task Show(UiSession session, Window owner, ReportCalculationInfo result, string warning) => new ReportResultView(result).ShowWindow(session, owner, warning);

	private TextBlock Text(string value, bool bold, bool number) => new()
	{
		Text = value,
		FontFamily = new FontFamily("Arial"),
		FontSize = _settings.FontSize,
		FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
		TextWrapping = TextWrapping.NoWrap,
		TextAlignment = number ? TextAlignment.Right : TextAlignment.Left,
		VerticalAlignment = VerticalAlignment.Center,
		TextTrimming = TextTrimming.CharacterEllipsis
	};

	private Grid Row(IReadOnlyList<string> values, bool bold = false, double? height = null, bool metadata = false, bool rates = false, bool first = false)
	{
		Grid row = new()
		{
			Height = height ?? _settings.RowHeight,
			HorizontalAlignment = HorizontalAlignment.Left
		};
		int dates = rates ? 1 : _range ? 2 : 1;
		for (int index = 0; index < values.Count; index++)
		{
			double width = metadata ? index == 0 ? _settings.Columns["date"] : _tableWidth - _settings.Columns["date"]
				: index < dates ? _settings.Columns["date"] : _settings.Columns["amount"];
			row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width) });
			TextBlock text = Text(values[index], bold, !metadata && index >= dates);
			ToolTipService.SetToolTip(text, values[index]);
			Border cell = new()
			{
				Child = text,
				Padding = new Thickness(5, 0, 5, 0),
				BorderBrush = _border,
				BorderThickness = metadata ? new Thickness(0) : new Thickness(index == 0 ? 1 : 0, first ? 1 : 0, 1, 1)
			};
			cell.SizeChanged += (_, args) => cell.Clip = new RectangleGeometry { Rect = new Rect(0, 0, args.NewSize.Width, args.NewSize.Height) };
			Grid.SetColumn(cell, index);
			row.Children.Add(cell);
		}
		return row;
	}

	private List<string> Headers()
	{
		List<string> headers = _range ? ["Start", "End"] : ["Date"];
		headers.AddRange(_result.Currencies.Select(currency => currency.Code));
		headers.Add("All (Base)");
		return headers;
	}

	private Border Title(string title)
	{
		Border row = new()
		{
			Height = _settings.RowHeight,
			Child = Text(title, true, false),
			Padding = new Thickness(5, 0, 5, 0)
		};
		row.SizeChanged += (_, args) => row.Clip = new RectangleGeometry { Rect = new Rect(0, 0, args.NewSize.Width, args.NewSize.Height) };
		return row;
	}

	private static string Date(DateOnly? date) => date?.ToString("d", CultureInfo.CurrentCulture) ?? "—";

	private List<string[]> Metadata()
	{
		ReportMetadataInfo metadata = _result.MetadataInfo;
		List<string[]> rows =
		[
			["Name", _result.Name],
			["Range", $"from {Date(metadata.From)} to {Date(metadata.To)}"],
			["Type", metadata.Type.ToString()],
			["Period", metadata.Period.ToString()],
			["Grouping", metadata.Grouping.ToString()]
		];
		if (metadata.Type == ReportType.Turnover)
		{
			rows.Add(["Empty rows", metadata.HideEmptyPeriods == true ? "hidden" : "visible"]);
		}
		return rows;
	}

	private StackPanel Table(ReportTableInfo table)
	{
		StackPanel panel = new()
		{
			HorizontalAlignment = HorizontalAlignment.Left
		};
		panel.Children.Add(Title(table.Label));
		bool first = true;
		foreach (ReportRowInfo row in table.Rows)
		{
			string label = row.Type switch
			{
				ReportRowType.OpeningBalance => "Open.Bal.",
				ReportRowType.TotalTurnover => "Total",
				ReportRowType.ClosingBalance => "Clos.Bal.",
				_ => Date(row.End)
			};
			List<string> cells = _range ? [row.Type == ReportRowType.Period ? Date(row.Start) : "", label] : [label];
			Dictionary<Guid, decimal> amounts = row.Amounts.ToDictionary(amount => amount.CurrencyId, amount => amount.Amount);
			cells.AddRange(_result.Currencies.Select(currency => Amount(amounts[currency.CurrencyId], _result.SettingsInfo.AmountPrecision)));
			cells.Add(row.BaseAmount.HasValue ? Amount(row.BaseAmount.Value, _result.SettingsInfo.AmountPrecision) : "");
			panel.Children.Add(Row(cells, row.Type != ReportRowType.Period, null, false, false, first));
			first = false;
		}
		return panel;
	}

	private static string Amount(decimal value, int precision) => value.ToString("N" + precision, CultureInfo.CurrentCulture);

	private StackPanel Rates(List<ReportCurrencyInfo> currencies)
	{
		StackPanel panel = new()
		{
			HorizontalAlignment = HorizontalAlignment.Left
		};
		panel.Children.Add(Title("Rates"));
		panel.Children.Add(Row(currencies.Select(currency => currency.Code).Prepend("Date").ToArray(), true, null, false, true, true));
		foreach (ReportRateRowInfo row in _result.Rates)
		{
			Dictionary<Guid, decimal> rates = row.Rates.ToDictionary(rate => rate.CurrencyId, rate => rate.Rate);
			panel.Children.Add(Row(currencies.Select(currency => Amount(rates[currency.CurrencyId], _result.SettingsInfo.RatePrecision)).Prepend(Date(row.Date)).ToArray(), false, null, false, true));
		}
		return panel;
	}

	private async Task ShowWindow(UiSession session, Window owner, string warning)
	{
		using EditorWindow window = new(owner, session.Coordinator, "Reports.Result", _result.Name, new SizeInt32(_settings.Width, _settings.Height), true);
		Grid layout = new()
		{
			Background = new SolidColorBrush(Ui.ParseColor(_settings.ContentBackgroundColor))
		};
		layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(_settings.HeaderHeight) });
		layout.RowDefinitions.Add(new RowDefinition());
		layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(_settings.FooterHeight) });
		Brush fixedBackground = new SolidColorBrush(Ui.ParseColor(_settings.MetadataBackgroundColor));
		Grid headerContent = new()
		{
			Width = _extent,
			Margin = new Thickness(8, 0, 0, 0),
			HorizontalAlignment = HorizontalAlignment.Left
		};
		headerContent.Children.Add(Row(Headers(), true, _settings.HeaderHeight, false, false, true));
		TranslateTransform headerOffset = new();
		headerContent.RenderTransform = headerOffset;
		Grid header = new()
		{
			Background = fixedBackground,
			IsHitTestVisible = false
		};
		header.Children.Add(headerContent);
		header.SizeChanged += (_, args) => header.Clip = new RectangleGeometry { Rect = new Rect(0, 0, args.NewSize.Width, args.NewSize.Height) };
		layout.Children.Add(header);
		List<ReportSectionInfo> sections = new();
		List<string[]> metadata = Metadata();
		sections.Add(new()
		{
			Height = metadata.Count * _settings.RowHeight,
			Build = () =>
			{
				StackPanel panel = new();
				foreach (string[] row in metadata)
				{
					panel.Children.Add(Row(row, false, null, true));
				}
				return panel;
			}
		});
		foreach (ReportTableInfo table in _result.Tables)
		{
			sections.Add(new()
			{
				Height = (1 + table.Rows.Count) * _settings.RowHeight,
				Build = () => Table(table)
			});
		}
		List<ReportCurrencyInfo> foreign = _result.Currencies.Where(currency => !currency.IsBase).ToList();
		if (_result.MetadataInfo.Type == ReportType.Balance && _result.Tables.Count > 0 && _result.Rates.Count > 0 && foreign.Count > 0)
		{
			sections.Add(new()
			{
				Height = (2 + _result.Rates.Count) * _settings.RowHeight,
				Build = () => Rates(foreign)
			});
		}
		if (_result.Tables.Count == 0)
		{
			sections.Add(new()
			{
				Height = _settings.RowHeight,
				Build = () => Title("No matching data")
			});
		}
		for (int index = 0; index < sections.Count - 1; index++)
		{
			sections[index] = sections[index] with
			{
				Height = sections[index].Height + _settings.RowHeight
			};
		}
		ItemsRepeater repeater = new()
		{
			ItemsSource = sections,
			ItemTemplate = new ReportSectionFactory(),
			Layout = new StackLayout
			{
				Orientation = Orientation.Vertical,
				Spacing = 0
			},
			Width = _extent,
			HorizontalAlignment = HorizontalAlignment.Left
		};
		ScrollViewer content = new()
		{
			Content = repeater,
			Margin = new Thickness(8, 0, 0, 0),
			HorizontalScrollMode = ScrollMode.Enabled,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
			VerticalScrollMode = ScrollMode.Enabled,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		};
		content.ViewChanged += (_, _) => headerOffset.X = -content.HorizontalOffset;
		Grid.SetRow(content, 1);
		layout.Children.Add(content);
		Grid footer = new()
		{
			Background = fixedBackground,
			Padding = new Thickness(8)
		};
		footer.SizeChanged += (_, args) => footer.Clip = new RectangleGeometry { Rect = new Rect(0, 0, args.NewSize.Width, args.NewSize.Height) };
		footer.ColumnDefinitions.Add(new ColumnDefinition());
		footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		TextBlock messages = Text(string.Join(Environment.NewLine, _result.Warnings.Prepend(warning).Where(value => value.Length > 0)), false, false);
		messages.Foreground = Ui.ErrorForeground;
		messages.TextWrapping = TextWrapping.Wrap;
		messages.MaxLines = 2;
		ToolTipService.SetToolTip(messages, messages.Text);
		footer.Children.Add(messages);
		StackPanel buttons = new()
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom
		};
		Button close = Ui.DialogButton("Close", window.Close, messages);
		Button export = new()
		{
			Content = "Export"
		};
		bool exporting = false;
		window.CloseRequested = () =>
		{
			if (!exporting)
			{
				window.Finish(false);
			}
		};
		export.Click += async (_, _) =>
		{
			exporting = true;
			close.IsEnabled = export.IsEnabled = false;
			messages.Text = string.Join(Environment.NewLine, _result.Warnings.Prepend(warning).Where(value => value.Length > 0));
			ToolTipService.SetToolTip(messages, messages.Text);
			try
			{
				string timestamp = session.Host.SharedContext.DateTimeService.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
				FileSavePicker picker = new(window.AppWindow.Id)
				{
					SuggestedFileName = $"{_result.MetadataInfo.Type}_{_result.MetadataInfo.Grouping}_{_result.MetadataInfo.Period}_{timestamp}.csv",
					DefaultFileExtension = ".csv"
				};
				picker.FileTypeChoices.Add("CSV", new List<string> { ".csv" });
				PickFileResult? file = await picker.PickSaveFileAsync();
				if (file is null)
				{
					return;
				}
				await using Stream csv = await session.Host.CallAsync<IReportHandlingService, Stream>(service => service.SaveCsv(_result));
				await Task.Run(async () =>
				{
					string path = file.Path;
					FileStream? destination = null;
					try
					{
						for (int suffix = 0; destination is null; suffix++)
						{
							path = suffix == 0 ? file.Path : Path.Combine(Path.GetDirectoryName(file.Path)!, Path.GetFileNameWithoutExtension(file.Path) + "_" + suffix + Path.GetExtension(file.Path));
							try
							{
								destination = session.Host.SharedContext.FileService.Open(path, new FileStreamOptions
								{
									Mode = FileMode.CreateNew,
									Access = FileAccess.Write,
									Share = FileShare.None,
									Options = FileOptions.Asynchronous
								});
							}
							catch (IOException exception) when ((exception.HResult & 0xFFFF) is 80 or 183)
							{
							}
						}
						await using (destination)
						{
							await csv.CopyToAsync(destination);
							await destination.FlushAsync();
						}
					}
					catch (Exception exception)
					{
						throw new IOException($"Cannot export '{path}'. {exception.Message}", exception);
					}
				});
			}
			catch (Exception exception)
			{
				messages.Text = string.Join(Environment.NewLine, _result.Warnings.Prepend(warning).Append(exception.Message).Where(value => value.Length > 0));
				ToolTipService.SetToolTip(messages, messages.Text);
			}
			finally
			{
				exporting = false;
				close.IsEnabled = export.IsEnabled = true;
			}
		};
		buttons.Children.Add(close);
		buttons.Children.Add(export);
		Grid.SetColumn(buttons, 1);
		footer.Children.Add(buttons);
		Grid.SetRow(footer, 2);
		layout.Children.Add(footer);
		layout.KeyDown += (_, args) =>
		{
			if (args.Key == Windows.System.VirtualKey.Escape && !exporting)
			{
				window.Finish(false);
				args.Handled = true;
			}
		};
		window.Content = layout;
		await window.Show();
	}
}
