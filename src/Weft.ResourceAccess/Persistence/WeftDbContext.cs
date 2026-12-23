using Microsoft.EntityFrameworkCore;

namespace Weft.ResourceAccess.Persistence;

/// <summary>The PostgreSQL database. M1 adds accounts and workspaces, M2 boards, lists and cards.</summary>
internal sealed class WeftDbContext(DbContextOptions<WeftDbContext> options) : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(12, 3);
    }
}
