using System.Net.Sockets;
using Weft.ResourceAccess.Contracts.Services;
using Weft.ResourceAccess.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Weft.ResourceAccess;

/// <summary>Wires up the resource accessors behind <see cref="Contracts.Services"/>: the PostgreSQL database and the backup folder.</summary>
public static class ResourceAccessRegistration
{
    /// <summary>How long startup waits for PostgreSQL to accept connections before giving up.</summary>
    private static readonly TimeSpan DatabaseStartupWait = TimeSpan.FromSeconds(60);

    public static IServiceCollection AddResourceAccess(this IServiceCollection services, ResourceAccessOptions options)
    {
        services.AddDbContext<WeftDbContext>(database => database.UseNpgsql(options.ConnectionString));
        services.AddScoped<IMessageAccess, MessageAccess>();
        services.AddScoped<IAccountAccess, AccountAccess>();
        services.AddScoped<IWorkspaceAccess, WorkspaceAccess>();
        return services;
    }

    /// <summary>
    /// Creates Weft's tables on first start and applies any newer migrations on later ones
    /// (<see cref="DatabaseUpgrade"/>). Waits for PostgreSQL to accept connections first, so Weft can start at the
    /// same time as its database. Other errors, such as a wrong password, fail straight away.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Weft.Database");
        var giveUpAt = DateTimeOffset.UtcNow + DatabaseStartupWait;

        while (true)
        {
            await using var scope = services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<WeftDbContext>();
            var database = context.Database;
            try
            {
                await DatabaseUpgrade.RunAsync(context, logger, cancellationToken);
                return;
            }
            catch (Exception exception) when (IsUnreachable(exception))
            {
                var server = DescribeServer(database.GetConnectionString());
                if (DateTimeOffset.UtcNow >= giveUpAt)
                {
                    throw new InvalidOperationException(
                        $"PostgreSQL at {server} didn't accept connections within {DatabaseStartupWait.TotalSeconds:0} seconds. " +
                        "Check that the database is running and that ConnectionStrings:Weft points at it.", exception);
                }

                logger.LogWarning("Waiting for PostgreSQL at {Server}: {Reason}", server, exception.GetBaseException().Message);
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
        }
    }

    /// <summary>True when the database can't be reached yet, as opposed to rejecting what was sent.</summary>
    private static bool IsUnreachable(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is SocketException or NpgsqlException { IsTransient: true })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Host and port from a connection string, for messages. Never includes the password.</summary>
    private static string DescribeServer(string? connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        return $"{builder.Host}:{builder.Port}";
    }
}
