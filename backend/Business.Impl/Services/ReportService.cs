using Business.Contracts.Services;
using Business.Contracts.Services.Reports;
using Business.Contracts.Utils.Merging;
using Business.Contracts.Utils.Ordering;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using Shared.Contracts;

namespace Business.Impl.Services;

/// <summary>
/// Implements full report editing and shared catalog maintenance.
/// Stores supplied Json without interpreting report instructions.
/// Validates names and live group membership before mutations.
/// Duplicate report names are allowed within a group.
/// Creates reports with initial synchronization state and catalog order.
/// Moves, favorites and ordering preserve the complete Json value.
/// Soft deletion normalizes surviving sibling positions.
/// Each mutation commits its data and tracking in one save.
/// </summary>
internal sealed class ReportService : IReportService
{
	private readonly ISharedContext _sharedContext;
	private readonly IUnitOfWorkFactory _unitOfWorkFactory;

	public ReportService(ISharedContext sharedContext, IUnitOfWorkFactory unitOfWorkFactory)
	{
		_sharedContext = sharedContext;
		_unitOfWorkFactory = unitOfWorkFactory;
	}

	public async Task<Guid> Add(ReportParam param, CancellationToken cancellationToken = default)
	{
		if (param is null || string.IsNullOrWhiteSpace(param.Name) || param.GroupId == Guid.Empty || string.IsNullOrWhiteSpace(param.Json))
		{
			throw new InvalidElementException("An element name, group identifier and Json are required.");
		}

		ReportGroup? group = await _unitOfWorkFactory.CreateLocal().ReportGroupRepo.GetWithContentsById(param.GroupId, cancellationToken);
		if (group is null || group.IsDeleted())
		{
			throw new InvalidElementException("The group does not exist or is deleted.");
		}


		int maxOrder = group.Elements.Where(element => !element.IsDeleted()).Select(element => element.Order).DefaultIfEmpty(-1).Max();
		if (maxOrder == int.MaxValue)
		{
			throw new InvalidElementException("The group has no available element ordering position.");
		}

		Report element = new()
		{
			Id = Guid.NewGuid(),
			Name = param.Name.Trim(),
			Json = param.Json,
			Description = param.Description,
			IsFavorite = param.IsFavorite,
			GroupId = group.Id,
			Group = group,
			Order = maxOrder + 1,
			EditRevision = null,
			DeleteRevision = null,
			ModificationType = ModificationType.None,
		};
		_unitOfWorkFactory.CreateLocal().ReportRepo.Add(element);
		await _unitOfWorkFactory.CreateLocal().SaveChanges(cancellationToken);
		return element.Id;
	}

	public async Task Update(Guid entityId, ReportParam param, CancellationToken cancellationToken = default)
	{
		if (entityId == Guid.Empty || param is null ||
			string.IsNullOrWhiteSpace(param.Name) || param.GroupId == Guid.Empty || string.IsNullOrWhiteSpace(param.Json))
		{
			throw new InvalidElementException("An element identifier, name, group identifier and Json are required.");
		}

		Report element = await GetActiveElement(entityId, cancellationToken);
		if (param.GroupId != element.GroupId)
		{
			throw new InvalidElementException("Use MoveToAnotherGroup to change the group.");
		}

		ReportGroup? group = await _unitOfWorkFactory.CreateLocal().ReportGroupRepo.GetWithContentsById(element.GroupId, cancellationToken);
		if (group is null || group.IsDeleted())
		{
			throw new InvalidElementException("The group does not exist or is deleted.");
		}

		element.Name = param.Name.Trim();
		element.Json = param.Json;
		element.Description = param.Description;
		element.IsFavorite = param.IsFavorite;
		element.SetEditedContent();
		_unitOfWorkFactory.CreateLocal().ReportRepo.Update(element);
		await _unitOfWorkFactory.CreateLocal().SaveChanges(cancellationToken);
	}

	public async Task Delete(Guid entityId, CancellationToken cancellationToken = default)
	{
		Report element = await GetActiveElement(entityId, cancellationToken);
		ReportGroup group = await GetActiveGroup(element.GroupId, cancellationToken);
		element.SetDeleted();
		_unitOfWorkFactory.CreateLocal().ReportRepo.Update(element);
		NormalizeElements(group.Elements.Where(item => item.Id != element.Id && !item.IsDeleted()));
		await _unitOfWorkFactory.CreateLocal().SaveChanges(cancellationToken);
	}

	public async Task SetOrder(Guid entityId, int order, CancellationToken cancellationToken = default)
	{
		if (order < 0)
		{
			throw new InvalidElementException("A non-negative order is required.");
		}

		Report element = await GetActiveElement(entityId, cancellationToken);
		ReportGroup? group = await _unitOfWorkFactory.CreateLocal().ReportGroupRepo.GetWithContentsById(element.GroupId, cancellationToken);
		if (group is null || group.IsDeleted())
		{
			throw new GroupNotFoundException("The group does not exist or is deleted.");
		}

		List<Report> siblings = [.. group.Elements.Where(item => !item.IsDeleted())
			.OrderBy(item => item.Order).ThenBy(item => item.Id.ToString("D"), StringComparer.Ordinal)];
		Report? target = siblings.SingleOrDefault(item => item.Id == entityId);
		if (target is null)
		{
			throw new ElementNotFoundException("The element is no longer an active member of this group.");
		}
		if (order >= siblings.Count)
		{
			throw new InvalidElementException("The order exceeds the number of active elements in this group.");
		}

		Dictionary<Guid, int> originalOrders = siblings.ToDictionary(item => item.Id, item => item.Order);
		siblings.Reorder();
		siblings.SetOrder(target, order);
		List<Report> changed = [.. siblings.Where(item => item.Order != originalOrders[item.Id])];
		if (changed.Count == 0)
		{
			return;
		}

		foreach (Report sibling in changed)
		{
			sibling.SetEditedOrder();
			_unitOfWorkFactory.CreateLocal().ReportRepo.Update(sibling);
		}
		await _unitOfWorkFactory.CreateLocal().SaveChanges(cancellationToken);
	}

	public async Task SetFavoriteStatus(Guid entityId, bool isFavorite, CancellationToken cancellationToken = default)
	{
		Report element = await GetActiveElement(entityId, cancellationToken);
		if (element.IsFavorite == isFavorite)
		{
			return;
		}

		element.IsFavorite = isFavorite;
		element.SetEditedContent();
		_unitOfWorkFactory.CreateLocal().ReportRepo.Update(element);
		await _unitOfWorkFactory.CreateLocal().SaveChanges(cancellationToken);
	}

	public async Task MoveToAnotherGroup(Guid entityId, Guid toGroupId, CancellationToken cancellationToken = default)
	{
		if (entityId == Guid.Empty || toGroupId == Guid.Empty)
		{
			throw new InvalidElementException("An element identifier and destination group identifier are required.");
		}

		Report element = await GetActiveElement(entityId, cancellationToken);
		ReportGroup? destination = await _unitOfWorkFactory.CreateLocal().ReportGroupRepo.GetWithContentsById(toGroupId, cancellationToken);
		if (destination is null || destination.IsDeleted())
		{
			throw new InvalidElementException("The destination group does not exist or is deleted.");
		}
		if (element.GroupId == toGroupId)
		{
			return;
		}

		ReportGroup source = await GetActiveGroup(element.GroupId, cancellationToken);
		List<Report> destinationElements = [.. destination.Elements.Where(item => !item.IsDeleted())
			.OrderBy(item => item.Order).ThenBy(item => item.Id.ToString("D"), StringComparer.Ordinal)];
		NormalizeElements(source.Elements.Where(item => item.Id != element.Id && !item.IsDeleted()));
		NormalizeElements(destinationElements);
		element.GroupId = destination.Id;
		element.Group = destination;
		element.Order = destinationElements.Count;
		element.SetEditedContent();
		element.SetEditedOrder();
		_unitOfWorkFactory.CreateLocal().ReportRepo.Update(element);
		await _unitOfWorkFactory.CreateLocal().SaveChanges(cancellationToken);
	}

	public Task CombineElements(Guid toElementId, Guid fromElementId, CancellationToken cancellationToken = default) =>
		throw new NotSupportedException("Combining reports is not supported.");

	private async Task<ReportGroup> GetActiveGroup(Guid groupId, CancellationToken cancellationToken = default)
	{
		ReportGroup? group = await _unitOfWorkFactory.CreateLocal().ReportGroupRepo.GetWithContentsById(groupId, cancellationToken);
		if (group is null || group.IsDeleted())
		{
			throw new GroupNotFoundException("The group does not exist or is deleted.");
		}
		return group;
	}

	private void NormalizeElements(IEnumerable<Report> elements)
	{
		List<Report> ordered = [.. elements.OrderBy(item => item.Order)
			.ThenBy(item => item.Id.ToString("D"), StringComparer.Ordinal)];
		for (int index = 0; index < ordered.Count; index++)
		{
			Report item = ordered[index];
			if (item.Order == index)
			{
				continue;
			}
			item.Order = index;
			item.SetEditedOrder();
			_unitOfWorkFactory.CreateLocal().ReportRepo.Update(item);
		}
	}

	private async Task<Report> GetActiveElement(Guid entityId, CancellationToken cancellationToken = default)
	{
		if (entityId == Guid.Empty)
		{
			throw new InvalidElementException("An element identifier is required.");
		}

		Report? element = await _unitOfWorkFactory.CreateLocal().ReportRepo.GetById(entityId, cancellationToken);
		if (element is null || element.IsDeleted())
		{
			throw new ElementNotFoundException("The element does not exist or is deleted.");
		}
		return element;
	}

	public async Task<ReportInfo> GetById(Guid id, CancellationToken cancellationToken = default)
	{
		Report report = await GetActiveElement(id, cancellationToken);
		ReportGroup? group = await _unitOfWorkFactory.CreateLocal().ReportGroupRepo.GetById(report.GroupId, cancellationToken);
		if (group is null || group.IsDeleted())
		{
			throw new GroupNotFoundException("The report group does not exist or is deleted.");
		}
		return new ReportInfo
		{
			Id = report.Id, GroupId = report.GroupId, GroupName = group.Name,
			Name = report.Name, Description = report.Description, Order = report.Order,
			IsFavorite = report.IsFavorite, Json = report.Json
		};
	}
}
