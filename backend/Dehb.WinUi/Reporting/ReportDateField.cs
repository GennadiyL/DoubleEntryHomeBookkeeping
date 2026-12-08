using Dehb.WinUi.Common;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Dehb.WinUi.Reporting;

/// <summary>
/// Combines the shared calendar interaction with explicit nullable dates.
/// The clear button restores automatic boundary resolution.
/// Dates are interpreted as local calendar dates without UTC conversion.
/// Change notifications invalidate any prepared run confirmation.
/// Disabling the field also disables its clear action.
/// Validation messages belong to the owning window footer.
/// The control neither resolves automatic dates nor queries report data.
/// A report run captures its values when the user requests preparation.
/// </summary>
internal sealed partial class ReportDateField : Grid
{
	private readonly CalendarDatePicker _picker = new()
	{
		HorizontalAlignment = HorizontalAlignment.Stretch,
		MinWidth = 0
	};
	public event Action? Changed;
	public bool IsEnabled
	{
		get => _picker.IsEnabled;
		set
		{
			foreach (Control control in Children.OfType<Control>())
			{
				control.IsEnabled = value;
			}
		}
	}
	public DateOnly? Value => _picker.Date is { } date ? DateOnly.FromDateTime(date.DateTime) : null;

	public ReportDateField(DateOnly? value, TextBlock error)
	{
		ColumnDefinitions.Add(new ColumnDefinition());
		ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		ColumnSpacing = 8;
		_picker.Date = value.HasValue ? new DateTimeOffset(value.Value.ToDateTime(TimeOnly.MinValue)) : null;
		_picker.DateChanged += (_, _) => Changed?.Invoke();
		Children.Add(_picker);
		Button clear = Ui.DialogButton("×", () => _picker.Date = null, error);
		clear.Width = clear.Height = 32;
		clear.MinWidth = 0;
		clear.Padding = new Thickness(0);
		Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(clear, "Clear date");
		Grid.SetColumn(clear, 1);
		Children.Add(clear);
	}
}
