using DataAccess.Contracts;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace UnitTests.EntityFramework.SqLite;

/// <summary>
/// Selects the Local identity seeded by 002-initial-data.sql.
/// SQLite fixtures create the Local and Candidate files in their own temporary directory.
/// The filenames follow the installation layout for this identity.
/// The settings substitute supplies the same selection to every scope of one fixture.
/// Repositories, connections and transactions use the real SQLite module.
/// Setup workflow tests exercise selection persistence separately.
/// </summary>
internal static class SeededLocal
{
	internal const string Key = "00000000-0000-0000-0000-000000000006";
	internal const string LocalFileName = $"local_{Key}.db";
	internal const string CandidateFileName = $"candidate_{Key}.db";

	internal static void SelectSeededLocal(this IServiceCollection services)
	{
		ILocalSettings settings = Substitute.For<ILocalSettings>();
		settings.GetCurrentKey().Returns(Key);
		services.AddSingleton(settings);
	}
}
