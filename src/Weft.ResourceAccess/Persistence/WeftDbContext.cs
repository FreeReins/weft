using Microsoft.EntityFrameworkCore;

namespace Weft.ResourceAccess.Persistence;

/// <summary>The PostgreSQL database: accounts and workspaces. M2 adds boards, lists and cards.</summary>
internal sealed class WeftDbContext(DbContextOptions<WeftDbContext> options) : DbContext(options)
{
    public DbSet<UserEntity> Users => Set<UserEntity>();

    public DbSet<WorkspaceEntity> Workspaces => Set<WorkspaceEntity>();

    public DbSet<WorkspaceMemberEntity> WorkspaceMembers => Set<WorkspaceMemberEntity>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(12, 3);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Table names are given explicitly so they don't follow the entity class names.
        modelBuilder.Entity<UserEntity>(user =>
        {
            user.ToTable("Users");
            user.HasIndex(u => u.Username).IsUnique();
            user.Property(u => u.Username).HasMaxLength(32);
            user.Property(u => u.DisplayName).HasMaxLength(100);
        });
        modelBuilder.Entity<WorkspaceEntity>(workspace =>
        {
            workspace.ToTable("Workspaces");
            workspace.Property(w => w.Name).HasMaxLength(100);
        });
        modelBuilder.Entity<WorkspaceMemberEntity>(member =>
        {
            member.ToTable("WorkspaceMembers");
            member.HasKey(m => new { m.WorkspaceId, m.UserId });
            // "Which workspaces is this person in" is asked on every page load.
            member.HasIndex(m => m.UserId);
            member.HasOne<WorkspaceEntity>().WithMany().HasForeignKey(m => m.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
            member.HasOne<UserEntity>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        StoreEnumsByName(modelBuilder);
        IdsComeFromCode(modelBuilder);
    }

    /// <summary>Stores every enum column by name, so the tables stay readable and survive reordering.</summary>
    private static void StoreEnumsByName(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
        {
            foreach (var property in entityType.GetProperties().ToList())
            {
                if ((Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType).IsEnum)
                {
                    modelBuilder.Entity(entityType.ClrType).Property(property.Name).HasConversion<string>().HasMaxLength(20);
                }
            }
        }
    }

    /// <summary>
    /// Ids are created in code (the data contracts' Id initializers). Telling EF so makes it insert a new row with
    /// that id instead of treating a set Guid key as an existing row.
    /// </summary>
    private static void IdsComeFromCode(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var key in entityType.GetKeys().Where(key => key.IsPrimaryKey()))
            {
                foreach (var property in key.Properties.Where(property => property.ClrType == typeof(Guid)))
                {
                    property.ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never;
                }
            }
        }
    }
}
