using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Dehb.WinUi.Reporting;

/// <summary>
/// Materializes and recycles entire report sections for ItemsRepeater.
/// Reuses a lightweight container after releasing its old table controls.
/// Each realized table owns all its ordinary row and cell controls.
/// Section heights are supplied from actual calculated row counts.
/// No nested scrolling, row virtualization or image buffer is introduced.
/// Recycling releases references to controls outside the realization window.
/// Calculation data stays owned by the result view rather than containers.
/// The standard StackLayout controls viewport estimation and realization.
/// </summary>
internal sealed partial class ReportSectionFactory : IElementFactory
{
	private readonly Stack<Border> _pool = new();
	public UIElement GetElement(ElementFactoryGetArgs args)
	{
		ReportSectionInfo section = (ReportSectionInfo)args.Data;
		Border container = _pool.TryPop(out Border? recycled) ? recycled : new();
		container.Height = section.Height;
		container.VerticalAlignment = VerticalAlignment.Top;
		container.Child = section.Build();
		return container;
	}
	public void RecycleElement(ElementFactoryRecycleArgs args)
	{
		Border container = (Border)args.Element;
		container.Child = null;
		_pool.Push(container);
	}
}
