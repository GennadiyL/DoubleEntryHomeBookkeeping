using Exchange.Models.Databases;

namespace Master.Impl.Utils;

internal static class MasterKeyHelper
{
	public static MasterOperationException Unavailable() =>
		new(MasterFailure.MasterUnavailable, "Master unavailable for this owner.");

	public static MasterOperationException Removed() =>
		new(MasterFailure.RegistrationRemoved, "This Local is no longer registered.");

	public static Guid Parse(string key) =>
		Guid.TryParseExact(key, "D", out Guid id) && id.ToString() == key ? id : throw Unavailable();
}
