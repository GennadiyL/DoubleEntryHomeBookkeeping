using Business.Contracts.Services.Trees;
using Dehb.WinUi.Catalogs;
using Dehb.WinUi.Common;
using Dehb.WinUi.Dialogs;
using Dehb.WinUi.Hosting;
using Dehb.WinUi.UiSettingsTypes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Reporting.Contracts.Services.Definition;
using Windows.Graphics;
using Windows.System;
using WinUi.Controls;
using WinUi.Controls.TreeGridControl;

namespace Dehb.WinUi.Reporting;

/// <summary>
/// Presents a read-only summary and a transactional selection popup.
/// Reuses the shared TreeGrid hierarchy, search and keyboard navigation.
/// Every group and element has an independent displayed checkbox.
/// All and Unassigned remain outside the tree hierarchy.
/// Ordinary row activation expands groups without accepting elements.
/// OK applies the edited selection while Cancel discards it.
/// The popup exposes no catalog mutation or favorite controls.
/// Definition persistence and cleanup remain owned by the report editor.
/// </summary>
internal sealed partial class ReportFilterField : Grid
{
	private readonly UiSession _session;
	private readonly Window _owner;
	private readonly string _catalog;
	private readonly TextBox _text = new() { IsReadOnly = true };
	public ReportSelectionInfo Selection { get; private set; }

	public ReportFilterField(UiSession session, Window owner, string catalog, ReportSelectionInfo selection, TextBlock error)
	{
		_session = session;
		_owner = owner;
		_catalog = catalog;
		Selection = selection;
		ColumnDefinitions.Add(new ColumnDefinition());
		ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		ColumnSpacing = 8;
		Children.Add(_text);
		Button open = Ui.AsyncButton("…", Open, error);
		Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(open, "Select " + catalog);
		open.Width = open.Height = 32;
		open.MinWidth = 0;
		open.Padding = new Thickness(0);
		Grid.SetColumn(open, 1);
		Children.Add(open);
		Refresh();
	}

	private void Refresh() => _text.Text = new ReportSelectionModel(CatalogSource.For(_session.Host, _catalog).Read(), Selection).Summary();

	private async Task Open()
	{
		TreeInfo data = CatalogSource.For(_session.Host, _catalog).Read();
		ReportSelectionModel model = new(data, Selection);
		UiEditorPopupSettings size = ((App)Application.Current).UiSettings.ElementTreeGridPopup;
		using EditorWindow window = new(_owner, _session.Coordinator, "ReportFilter." + _catalog, "Select " + _catalog, new SizeInt32(size.Width, size.Height));
		TreeGrid tree = new()
		{
			ShowCheckboxes = true,
			ShowStars = false,
			NameHeader = _catalog,
			FontSize = Ui.FontSize,
			RowHeight = Ui.RowHeight,
			AllowDragDrop = false,
			AllowMerge = false
		};
		tree.SetSearchIcons(new Uri("ms-appx:///Assets/Icons/previous-enabled.svg"), new Uri("ms-appx:///Assets/Icons/previous-disabled.svg"), new Uri("ms-appx:///Assets/Icons/next-enabled.svg"), new Uri("ms-appx:///Assets/Icons/next-disabled.svg"));
		tree.SetFixedColumnWidths([size.Width - 76, 1]);
		Dictionary<Guid, TreeGridNode> nodes = data.Groups.ToDictionary(group => group.Id, group => new TreeGridNode
		{
			Name = group.IsRoot ? _catalog : group.Name,
			IsGroup = true,
			Data = group.Id,
			IsExpanded = group.IsRoot,
			CanEditStar = false
		});
		foreach (GroupInfo group in data.Groups.Where(group => !group.IsRoot).OrderBy(group => group.Order))
		{
			nodes[group.ParentId].Children.Add(nodes[group.Id]);
		}
		foreach (ElementInfo element in data.Elements.OrderBy(element => element.Order))
		{
			TreeGridNode node = new()
			{
				Name = element.Name,
				Data = element.Id,
				CanEditStar = false
			};
			nodes.Add(element.Id, node);
			nodes[element.GroupId].Children.Add(node);
		}
		tree.ItemsSource.Add(nodes[model.RootId]);
		CheckBox all = new CompactCheckBox
		{
			Content = "All",
			MinHeight = 0,
			Height = Ui.RowHeight,
			IsThreeState = true
		};
		CheckBox unassigned = new CompactCheckBox
		{
			Content = "Unassigned",
			MinHeight = 0,
			Height = Ui.RowHeight
		};
		void Update()
		{
			foreach ((Guid id, TreeGridNode node) in nodes)
			{
				node.IsChecked = model.State(id);
			}
			all.IsChecked = model.AllState;
			unassigned.IsChecked = model.Selection.IncludeUnassigned;
		}
		all.Click += (_, _) =>
		{
			model.SetAll(model.AllState != true);
			Update();
		};
		unassigned.Click += (_, _) =>
		{
			model.SetUnassigned(unassigned.IsChecked == true);
			Update();
		};
		tree.CheckStateChanged += (_, node) =>
		{
			model.Set((Guid)node.Data!, node.IsChecked == true);
			Update();
		};
		tree.RowActivated += (_, node) =>
		{
			if (node.IsGroup)
			{
				node.IsExpanded = !node.IsExpanded;
			}
		};
		Grid layout = new()
		{
			RowSpacing = 8
		};
		layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		layout.RowDefinitions.Add(new RowDefinition());
		layout.Children.Add(all);
		Grid.SetRow(unassigned, 1);
		layout.Children.Add(unassigned);
		Grid.SetRow(tree, 2);
		layout.Children.Add(tree);
		window.SetFieldContent(layout);
		Button ok = Ui.DialogButton("OK", () =>
		{
			Selection = model.Export();
			window.Finish(true);
		}, window.Error);
		window.Commands.Children.Add(ok);
		window.Commands.Children.Add(Ui.DialogButton("Cancel", window.Close, window.Error));
		window.AddShortcut(ok, VirtualKey.Enter, VirtualKeyModifiers.None, "OK (Enter)", () =>
		{
			Selection = model.Export();
			window.Finish(true);
		});
		Update();
		if (await window.Show())
		{
			Refresh();
		}
	}
}
