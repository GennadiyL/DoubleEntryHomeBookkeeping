using Business.Models.Constants;
using Business.Contracts.Services.Configs;
using Business.Models.Entities.Config;
using Business.Models.Enums;
using DataAccess.Contracts;

namespace Business.Impl.Operations.Config;

/// <summary>
/// Loads and validates the current dataset configuration singletons.
/// Produces detached combined settings for the public configuration read.
/// Provides System or Local configuration for internal business consumers.
/// Rejects missing, duplicate or invalid singleton data without creating defaults.
/// Each read obtains current values without retaining a cached snapshot.
/// The balancing account uses its fixed identity and is not configurable.
/// Returned System values are copied without changing the stored configuration.
/// User-facing configuration editing remains owned by Setup.
/// </summary>
internal sealed class ConfigOperation : IConfigOperation
{
	private readonly IUnitOfWorkFactory _unitOfWorkFactory;

	public ConfigOperation(IUnitOfWorkFactory unitOfWorkFactory)
	{
		_unitOfWorkFactory = unitOfWorkFactory;
	}

	public async Task<ConfigurationInfo> GetConfiguration(CancellationToken cancellationToken = default)
	{
		SystemConfig system = await GetSystemConfig(cancellationToken);
		LocalConfig local = await GetLocalConfig(cancellationToken);
		return new ConfigurationInfo
		{
			BaseCurrencyId = system.BaseCurrencyId,
			AmountPrecision = system.AmountPrecision,
			RatePrecision = system.RatePrecision,
			AccountNameOrder = local.AccountNameOrder,
			AccountNameSeparator = local.AccountNameSeparator,
			AccountNameAddCurrency = local.AccountNameAddCurrency,
			ConflictPriority = local.ConflictPriority,
			SyncTrigger = local.SyncTrigger
		};
	}

	public async Task<SystemConfig> GetSystemConfig(CancellationToken cancellationToken = default)
	{
		ICollection<SystemConfig> configurations = await _unitOfWorkFactory.CreateLocal().SystemConfigRepo.GetAll(cancellationToken);
		if (configurations.Count != 1)
		{
			throw new InvalidOperationException("The System configuration singleton is missing or invalid.");
		}
		SystemConfig config = configurations.Single();
		if (config.AmountPrecision is < 0 or > AppValues.MaxPrecision || config.RatePrecision is < 0 or > AppValues.MaxPrecision ||
			config.BaseCurrencyId == Guid.Empty || config.CurrentRevision < 0)
		{
			throw new InvalidOperationException("The System configuration singleton is missing or invalid.");
		}
		return new SystemConfig
		{
			Id = config.Id,
			OwnerKey = config.OwnerKey,
			MasterDatasetKey = config.MasterDatasetKey,
			CurrentRevision = config.CurrentRevision,
			BaseCurrencyId = config.BaseCurrencyId,
			AmountPrecision = config.AmountPrecision,
			RatePrecision = config.RatePrecision,
		};
	}

	public async Task<LocalConfig> GetLocalConfig(CancellationToken cancellationToken = default)
	{
		ICollection<LocalConfig> configurations = await _unitOfWorkFactory.CreateLocal().LocalConfigRepo.GetAll(cancellationToken);
		if (configurations.Count != 1)
		{
			throw new InvalidOperationException("The Local configuration singleton is missing or invalid.");
		}
		LocalConfig config = configurations.Single();
		if (string.IsNullOrWhiteSpace(config.AccountNameSeparator) ||
			!Enum.IsDefined(config.AccountNameOrder) || config.AccountNameOrder == AccountNameOrder.Undefined ||
			!Enum.IsDefined(config.ConflictPriority) || config.ConflictPriority == ConflictPriority.Undefined ||
			!Enum.IsDefined(config.SyncTrigger))
		{
			throw new InvalidOperationException("The Local configuration settings are invalid.");
		}
		return config;
	}
}
