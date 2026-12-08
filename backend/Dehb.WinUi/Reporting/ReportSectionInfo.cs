using Microsoft.UI.Xaml;

namespace Dehb.WinUi.Reporting;

/// <summary>
/// Describes one materialized report section to the virtualizing repeater.
/// Height includes its own rows and any following inter-section gap.
/// Build creates ordinary controls only when the section is realized.
/// No table rows are created for unrealized sections.
/// Captured calculation data remains available independently for export.
/// Every section may have a different actual row count.
/// Metadata and Rates use the same section lifecycle as report tables.
/// The shared external scroll viewer owns all scrolling.
/// </summary>
internal sealed record ReportSectionInfo
{
	public required double Height { get; init; }
	public required Func<UIElement> Build { get; init; }
}
