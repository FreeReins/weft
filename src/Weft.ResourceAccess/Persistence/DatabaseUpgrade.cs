using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;

namespace Weft.ResourceAccess.Persistence;

/// <summary>Brings the database up to date with the migrations in <c>Persistence/Migrations</c>.</summary>
internal static class DatabaseUpgrade
{
    public static async Task RunAsync(WeftDbContext context, ILogger logger, CancellationToken cancellationToken)
    {
        var database = context.Database;
        // EF reads the history table before creating it, and logs the failed read on a fresh database as an error.
        var history = database.GetService<IHistoryRepository>();
        await database.ExecuteSqlRawAsync(history.GetCreateIfNotExistsScript(), cancellationToken);
        var pending = (await database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count > 0)
        {
            logger.LogInformation("Applying {Count} database migrations.", pending.Count);
        }

        await database.MigrateAsync(cancellationToken);
    }
}
