using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace DataAccess.EntityFramework.Utils;

/// <summary>Removes confirmed deletions in dependency order and accepts standalone edits.</summary>
internal static class TrackingSql
{
	private const string PurgeSql = """
			DELETE FROM "Transaction" WHERE "DeleteRevision" <= {0};
			DELETE FROM "Template" WHERE "DeleteRevision" <= {0};
			DELETE FROM "Report" WHERE "DeleteRevision" <= {0};
			DELETE FROM "Account" WHERE "DeleteRevision" <= {0};
			DELETE FROM "CurrencyRate" WHERE "DeleteRevision" <= {0};
			DELETE FROM "Category" WHERE "DeleteRevision" <= {0};
			DELETE FROM "Correspondent" WHERE "DeleteRevision" <= {0};
			DELETE FROM "Project" WHERE "DeleteRevision" <= {0};
			DELETE FROM "AccountGroup" WHERE "DeleteRevision" <= {0};
			DELETE FROM "TemplateGroup" WHERE "DeleteRevision" <= {0};
			DELETE FROM "ReportGroup" WHERE "DeleteRevision" <= {0};
			DELETE FROM "CategoryGroup" WHERE "DeleteRevision" <= {0};
			DELETE FROM "CorrespondentGroup" WHERE "DeleteRevision" <= {0};
			DELETE FROM "ProjectGroup" WHERE "DeleteRevision" <= {0};
			DELETE FROM "Currency" WHERE "DeleteRevision" <= {0};
			""";

	private const string AcceptSql = """
			UPDATE "Transaction" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "Template" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "Report" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "Account" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "CurrencyRate" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "Category" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "Correspondent" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "Project" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "AccountGroup" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "TemplateGroup" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "ReportGroup" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "CategoryGroup" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "CorrespondentGroup" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "ProjectGroup" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			UPDATE "Currency" SET EditRevision = 0, ModificationType = 0 WHERE EditRevision IS NOT 0 OR ModificationType <> 0;
			""";

	internal static Task<int> Purge(
		DatabaseFacade database,
		long revision,
		CancellationToken token) =>
		database.ExecuteSqlRawAsync(
			PurgeSql,
			new object[] { revision },
			token);

	internal static async Task Accept(DatabaseFacade database, CancellationToken token)
	{
		await Purge(
			database,
			long.MaxValue,
			token);
		await database.ExecuteSqlRawAsync(AcceptSql, token);
	}
}
