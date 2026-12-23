using Weft.ResourceAccess.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Weft.Core.Tests.Shared;

/// <summary>Checks the migrations against the model, without a database.</summary>
public class MigrationTests
{
    private static WeftDbContext Context() =>
        new(new DbContextOptionsBuilder<WeftDbContext>().UseNpgsql("Host=unused").Options);

    [Test]
    public async Task Every_model_change_has_a_migration()
    {
        using var db = Context();
        await Assert.That(db.Database.HasPendingModelChanges()).IsFalse()
            .Because("an entity changed without a migration: run in src/ `dotnet ef migrations add <Name> --project Weft.ResourceAccess "
                + "--output-dir Persistence/Migrations` (AGENTS.md)");
    }
}
