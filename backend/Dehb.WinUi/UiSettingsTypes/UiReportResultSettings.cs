namespace Dehb.WinUi.UiSettingsTypes;

/// <summary>
/// Holds user-authored geometry and appearance for report results.
/// Dimensions initialize each new result window independently.
/// Header and footer retain fixed heights while content scrolls.
/// Row height includes padding and borders without automatic expansion.
/// Date and amount widths also apply to the reference rate table.
/// The metadata background colors both fixed regions.
/// Content and border colors apply to ordinary table controls.
/// Loading validates these values without rewriting the settings file.
/// </summary>
public sealed class UiReportResultSettings : UiEditorPopupSettings
{
	public required double HeaderHeight { get; init; }
	public required double FooterHeight { get; init; }
	public required double RowHeight { get; init; }
	public required double FontSize { get; init; }
	public required Dictionary<string, double> Columns { get; init; }
	public required string MetadataBackgroundColor { get; init; }
	public required string ContentBackgroundColor { get; init; }
	public required string BorderColor { get; init; }
}
