using Business.Contracts.Services.Trees;
using Dehb.WinUi.Reporting;
using NUnit.Framework;
using Reporting.Contracts.Services.Definition;

namespace UnitTests.WinUi;

/// <summary>
/// Verifies report filter interaction independently of native controls.
/// Covers All, Root and Unassigned as distinct selection operations.
/// Checks inherited intent after exclusions and subtree toggles.
/// Preserves explicitly selected empty groups for future members.
/// Exercises summaries and full-selection normalization.
/// Missing identities never become displayed selections.
/// Cancel is represented by discarding a copied editor model.
/// These tests require no database or application window.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportSelectionModelTests
{
	private readonly Guid _root = Guid.NewGuid();
	private readonly Guid _group = Guid.NewGuid();
	private readonly Guid _empty = Guid.NewGuid();
	private readonly Guid _one = Guid.NewGuid();
	private readonly Guid _two = Guid.NewGuid();
	private TreeInfo Tree()
	{
		TreeInfo tree = new();
		tree.Groups.AddRange(
		[
			new()
			{
				Id = _root,
				ParentId = _root,
				IsRoot = true
			},
			new()
			{
				Id = _group,
				ParentId = _root,
				Name = "Group"
			},
			new()
			{
				Id = _empty,
				ParentId = _root,
				Name = "Empty"
			}
		]);
		tree.Elements.AddRange(
		[
			new()
			{
				Id = _one,
				GroupId = _group,
				Name = "One"
			},
			new()
			{
				Id = _two,
				GroupId = _group,
				Name = "Two"
			}
		]);
		return tree;
	}

	[Test]
	public void RootDoesNotToggleUnassigned()
	{
		ReportSelectionModel model = new(Tree(), new());
		model.Set(_root, true);
		Assert.That(model.State(_root), Is.True);
		Assert.That(model.AllState, Is.Null);
		Assert.That(model.Selection.IncludeUnassigned, Is.False);
		Assert.That(model.Summary(), Is.EqualTo("Selected all"));
	}

	[Test]
	public void ExcludingOneAfterAllPreservesRootIntentAndUnassigned()
	{
		ReportSelectionModel model = new(Tree(), new());
		model.SetAll(true);
		model.Set(_one, false);
		Assert.That(model.State(_root), Is.Null);
		Assert.That(model.AllState, Is.Null);
		Assert.That(model.Selection.All, Is.False);
		Assert.That(model.Selection.IncludeUnassigned, Is.True);
		Assert.That(model.Selection.IncludedGroupIds, Is.EqualTo(new[] { _root }));
		Assert.That(model.Selection.ExcludedElementIds, Is.EqualTo(new[] { _one }));
	}

	[Test]
	public void GroupToggleClearsDescendantOverrides()
	{
		ReportSelectionModel model = new(Tree(), new());
		model.Set(_group, true);
		model.Set(_one, false);
		model.Set(_group, false);
		Assert.That(model.Selected(_one), Is.False);
		Assert.That(model.Selection.ExcludedElementIds, Is.Empty);
		model.Set(_group, true);
		Assert.That(model.Selected(_one), Is.True);
		Assert.That(model.Summary(), Is.EqualTo("Multiselection"));
	}

	[Test]
	public void ExplicitLeavesHaveNamesAndDoNotInferGroupIntent()
	{
		ReportSelectionModel model = new(Tree(), new());
		model.Set(_one, true);
		model.Set(_two, true);
		Assert.That(model.State(_group), Is.True);
		Assert.That(model.Selection.IncludedGroupIds, Is.Empty);
		Assert.That(model.Summary(), Is.EqualTo("Selected One, Two"));
	}

	[Test]
	public void EmptyGroupsRemainSelected()
	{
		ReportSelectionModel model = new(Tree(), new());
		model.Set(_empty, true);
		Assert.That(model.State(_empty), Is.True);
		Assert.That(model.Export().IncludedGroupIds, Does.Contain(_empty));
		Assert.That(model.Summary(), Is.EqualTo("Multiselection"));
	}

	[Test]
	public void FullSelectionNormalizesAndUnassignedCanBeRemovedIndependently()
	{
		ReportSelectionModel model = new(Tree(), new());
		model.Set(_root, true);
		model.SetUnassigned(true);
		Assert.That(model.Export().All, Is.True);
		model = new(Tree(), model.Export());
		model.SetUnassigned(false);
		Assert.That(model.State(_root), Is.True);
		Assert.That(model.Export().All, Is.False);
	}

	[Test]
	public void EditingCopyDoesNotMutateOriginalAndMissingIdsAreIgnored()
	{
		ReportSelectionInfo original = new();
		original.IncludedElementIds.Add(Guid.NewGuid());
		ReportSelectionModel model = new(Tree(), original);
		Assert.That(model.Summary(), Is.EqualTo("Selected none"));
		model.SetUnassigned(true);
		Assert.That(model.Summary(), Is.EqualTo("Unassigned"));
		model.SetAll(true);
		Assert.That(original.All, Is.False);
		Assert.That(original.IncludeUnassigned, Is.False);
		Assert.That(original.IncludedElementIds, Has.Count.EqualTo(1));
	}
}
