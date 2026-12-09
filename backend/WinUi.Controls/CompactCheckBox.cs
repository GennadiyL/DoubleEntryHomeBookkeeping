using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace WinUi.Controls;

/// <summary>
/// Displays the standard checkbox with a compact sixteen-pixel indicator.
/// Retains the platform template and its checked and indeterminate states.
/// Scales the complete indicator without shrinking its internal layout bounds.
/// Label text and the clickable control area are not scaled.
/// Theme colors, keyboard input and accessibility remain platform behavior.
/// Applies dimensions after the template creates its visual elements.
/// Reapplies them whenever the platform replaces the template.
/// Used by report selection controls and checkbox tree rows.
/// </summary>
public sealed partial class CompactCheckBox : CheckBox
{
	public CompactCheckBox()
	{
		DefaultStyleKey = typeof(CheckBox);
		VerticalContentAlignment = VerticalAlignment.Center;
		Padding = new Thickness(8, 0, 0, 0);
	}

	protected override void OnApplyTemplate()
	{
		base.OnApplyTemplate();
		if (GetTemplateChild("NormalRectangle") is FrameworkElement outline)
		{
			if (VisualTreeHelper.GetParent(outline) is FrameworkElement indicator)
			{
				indicator.RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5);
				indicator.RenderTransform = new CompositeTransform
				{
					ScaleX = 0.8,
					ScaleY = 0.8,
					TranslateY = -2
				};
			}
		}
	}
}
