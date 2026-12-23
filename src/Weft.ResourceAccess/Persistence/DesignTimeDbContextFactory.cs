using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Weft.ResourceAccess.Persistence;

/// <summary>
/// Builds the context for <c>dotnet ef migrations add</c>, which needs the model but never a database. The
/// connection string is a placeholder: nothing connects to it.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<WeftDbContext>
{
    public WeftDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<WeftDbContext>().UseNpgsql("Host=localhost;Database=weft").Options);
}
