namespace Dehb.WinUi.UiSettingsTypes;

/// <summary>
/// Holds the portable application's user-authored UI configuration.
/// The version identifies the supported JSON settings structure.
/// Main-window settings describe the sidebar and window limits.
/// Appearance settings provide shared fonts, row height, dialog button dimensions and colors.
/// Currency and rate settings hold their named column widths.
/// UiSettingsLoader handles deserialization and validation separately.
/// This model performs no file access, validation or automatic repair.
/// Business settings and saved window placement are separate models.
/// </summary>
public sealed class UiSettings
{
	public required int Version { get; init; }
	public required UiEditorPopupSettings SetupMasterList { get; init; }
	public required UiEditorPopupSettings SetupMasterCreate { get; init; }
	public required UiEditorPopupSettings ReportEditor { get; init; }
	public required UiEditorPopupSettings ReportRunner { get; init; }
	public required UiReportResultSettings ReportResult { get; init; }
	public required UiMainWindowSettings MainWindow { get; init; }
	public required UiAppearanceSettings Appearance { get; init; }
	public required UiGridSettings CatalogTreeGrid { get; init; }
	public required UiGridSettings AccountTreeGrid { get; init; }
	public required UiTransactionGridSettings TransactionGrid { get; init; }
	public required UiGridSettings CurrencyGrid { get; init; }
	public required UiGridSettings CurrencyRateGrid { get; init; }
	public required UiTransactionEditorSettings TransactionEditor { get; init; }
	public required UiTemplateEditorSettings TemplateEditor { get; init; }
	public required UiEditorPopupSettings HelpPopup { get; init; }
	public required UiEditorPopupSettings SynchronizationProgressPopup { get; init; }
	public required UiEditorPopupSettings SynchronizationResultPopup { get; init; }
	public required UiEditorPopupSettings AccountEditor { get; init; }
	public required UiEditorPopupSettings ElementEditor { get; init; }
	public required UiEditorPopupSettings ElementTreeGridPopup { get; init; }
	public required UiEditorPopupSettings GroupTreeGridPopup { get; init; }
	public required UiEditorPopupSettings GroupEditor { get; init; }
	public required UiEditorPopupSettings AddCurrencyEditor { get; init; }
	public required UiEditorPopupSettings EditCurrencyEditor { get; init; }
	public required UiEditorPopupSettings CurrencyRateEditor { get; init; }
	public required UiEditorPopupSettings DeleteCurrencyRateEditor { get; init; }
}
